// ============================================================================================
//  Fichier      : Hotel.Core/Services/EmailService.cs
//  Responsable  : Reda
//  Rôle         : Envoi des e-mails : boîte d'envoi en base (pattern Outbox) + envoi MailKit en tâche de fond.
//  À retenir    : EnqueueAsync() enregistre l'e-mail ; RunAsync() l'envoie ; 3 essais puis statut « Échec ».
// ============================================================================================
using System.Globalization;
using System.Net.Sockets;
using Hotel.Core.Data;
using Hotel.Core.Entities;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.EntityFrameworkCore;
using MimeKit;
using Serilog;

namespace Hotel.Core.Services;

public record EmailAttachment(string FileName, byte[] Content, string MediaType = "application/pdf");

public record EmailMessage(string To, string ToName, string Subject, string HtmlBody,
    IReadOnlyList<EmailAttachment>? Attachments = null);

/// <summary>Envoi SMTP (MailKit) avec les paramètres enregistrés en base (table EmailSettings).</summary>
public static class EmailService
{
    public static MimeMessage Build(EmailSettings s, OutboxEmail m)
    {
        // Gmail, Outlook… n'acceptent comme expéditeur que le compte authentifié.
        var from = s.Username?.Contains('@') == true ? s.Username : s.FromAddress;
        var mime = new MimeMessage();
        mime.From.Add(new MailboxAddress(s.FromName, from));
        mime.To.Add(new MailboxAddress(m.ToName, m.To));
        mime.Subject = m.Subject;
        var builder = new BodyBuilder { HtmlBody = m.HtmlBody };
        if (m.AttachmentData is { Length: > 0 } data)
            builder.Attachments.Add(m.AttachmentName ?? "piece-jointe", data, ContentType.Parse(m.AttachmentType ?? "application/octet-stream"));
        mime.Body = builder.ToMessageBody();
        return mime;
    }

    public static async Task SendAsync(EmailSettings s, OutboxEmail m, CancellationToken ct = default)
    {
        if (!s.IsComplete)
            throw new InvalidOperationException("Paramètres SMTP incomplets : renseignez le serveur et le mot de passe dans le back-office (menu E-mails).");
        using var client = new SmtpClient();
        await client.ConnectAsync(s.Host!, s.Port, s.UseSsl ? SecureSocketOptions.StartTlsWhenAvailable : SecureSocketOptions.None, ct);
        if (!string.IsNullOrWhiteSpace(s.Username))
            await client.AuthenticateAsync(s.Username.Trim(), s.CleanPassword, ct);
        await client.SendAsync(Build(s, m), ct);
        await client.DisconnectAsync(true, ct);
    }

    /// <summary>Message d'erreur compréhensible pour l'écran du back-office.</summary>
    public static string Describe(Exception ex)
    {
        var text = ex.Message;
        if (ex is AuthenticationException || text.Contains("5.7.8") || text.Contains("Username and Password not accepted"))
            return "Identifiant ou mot de passe refusé par le serveur SMTP. Avec Gmail, il faut un mot de passe d'application (16 lettres), pas le mot de passe du compte.";
        if (ex is SocketException || ex.InnerException is SocketException)
            return $"Serveur SMTP injoignable : {text}";
        if (ex is SslHandshakeException)
            return "Échec de la connexion sécurisée (TLS) : vérifiez le port (587) et l'option SSL.";
        return text;
    }
}

/// <summary>
/// Boîte d'envoi stockée dans SQL Server (table OutboxEmails) : l'appelant ne fait qu'enregistrer
/// l'e-mail ; une tâche de fond l'envoie, réessaie 3 fois en cas d'échec et garde l'historique.
/// Le site et le back-office partagent la même boîte : chaque e-mail est verrouillé avant l'envoi.
/// </summary>
public class EmailQueue(Func<HotelDbContext> createDb)
{
    public const int MaxAttempts = 3;
    private static readonly ILogger Log = Serilog.Log.ForContext<EmailQueue>();
    private readonly SemaphoreSlim _signal = new(0, 1);
    private bool _warnedIncomplete;

    /// <summary>Étape 1 : on n'envoie pas tout de suite, on enregistre l'e-mail dans la table OutboxEmails.</summary>
    public async Task EnqueueAsync(EmailMessage message, CancellationToken ct = default)
    {
        try
        {
            await using var db = createDb();
            var a = message.Attachments?.FirstOrDefault();
            db.OutboxEmails.Add(new OutboxEmail
            {
                To = message.To, ToName = message.ToName, Subject = message.Subject, HtmlBody = message.HtmlBody,
                AttachmentName = a?.FileName, AttachmentType = a?.MediaType, AttachmentData = a?.Content
            });
            await db.SaveChangesAsync(ct);
            Signal();
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Impossible d'enregistrer l'e-mail « {Subject} » pour {To} dans la boîte d'envoi", message.Subject, message.To);
        }
    }

    /// <summary>Réveille la tâche d'envoi (nouvel e-mail, renvoi demandé, paramètres modifiés).</summary>
    public void Signal()
    {
        try { _signal.Release(); } catch (SemaphoreFullException) { }
    }

    /// <summary>Remet un e-mail en attente pour un nouvel essai.</summary>
    public async Task RetryAsync(int id)
    {
        await using var db = createDb();
        await db.OutboxEmails.Where(m => m.Id == id && m.Status != EmailStatus.Envoye)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.Status, EmailStatus.EnAttente)
                .SetProperty(m => m.Attempts, 0).SetProperty(m => m.NextAttemptAt, DateTime.Now).SetProperty(m => m.LastError, (string?)null));
        Signal();
    }

    /// <summary>Étape 2 : boucle de fond, lancée au démarrage du site et du back-office.</summary>
    public async Task RunAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try { await ProcessDueAsync(ct); }
            catch (OperationCanceledException) { return; }
            catch (Exception ex) { Log.Error(ex, "Boîte d'envoi : erreur pendant le traitement"); }
            // Réveil immédiat si un e-mail est ajouté ici, sinon toutes les 15 s (e-mails ajoutés par l'autre application).
            try { await _signal.WaitAsync(TimeSpan.FromSeconds(15), ct); }
            catch (OperationCanceledException) { return; }
        }
    }

    /// <summary>Envoie les e-mails en attente dont l'heure est venue ; renvoie le nombre d'e-mails envoyés.</summary>
    public async Task<int> ProcessDueAsync(CancellationToken ct = default)
    {
        await using var db = createDb();
        var now = DateTime.Now;
        // a) Les e-mails à envoyer maintenant (20 au maximum par passage).
        var due = await db.OutboxEmails.Where(m => m.Status == EmailStatus.EnAttente && m.NextAttemptAt <= now)
            .OrderBy(m => m.Id).Select(m => m.Id).Take(20).ToListAsync(ct);
        if (due.Count == 0) return 0;

        // b) Sans paramètres SMTP complets, on attend (les e-mails restent « En attente »).
        var settings = await db.EmailSettings.AsNoTracking().FirstOrDefaultAsync(ct) ?? new EmailSettings();
        if (!settings.IsComplete)
        {
            if (!_warnedIncomplete)
                Log.Warning("{Count} e-mail(s) en attente : paramètres SMTP incomplets (back-office, menu E-mails)", due.Count);
            _warnedIncomplete = true;
            return 0;
        }
        _warnedIncomplete = false;

        // c) Pour chaque e-mail : verrouiller, envoyer, puis noter le résultat.
        var sent = 0;
        foreach (var id in due)
        {
            // Verrou de 2 minutes : le site et le back-office n'envoient jamais le même e-mail.
            var lease = DateTime.Now.AddMinutes(2);
            var claimed = await db.OutboxEmails
                .Where(m => m.Id == id && m.Status == EmailStatus.EnAttente && m.NextAttemptAt <= now)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.NextAttemptAt, lease), ct);
            if (claimed == 0) continue;

            var msg = await db.OutboxEmails.FirstAsync(m => m.Id == id, ct);
            msg.Attempts++;
            try
            {
                await EmailService.SendAsync(settings, msg, ct);
                msg.Status = EmailStatus.Envoye;
                msg.SentAt = DateTime.Now;
                msg.LastError = null;
                sent++;
                Log.Information("E-mail « {Subject} » envoyé à {To}", msg.Subject, msg.To);
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                var error = EmailService.Describe(ex);
                msg.LastError = error.Length > 1000 ? error[..1000] : error;
                if (msg.Attempts >= MaxAttempts)
                {
                    msg.Status = EmailStatus.Echec;
                    Log.Error(ex, "E-mail « {Subject} » pour {To} non envoyé après {Attempts} tentatives", msg.Subject, msg.To, msg.Attempts);
                }
                else
                {
                    msg.NextAttemptAt = DateTime.Now.AddSeconds(30 * msg.Attempts);
                    Log.Warning(ex, "Échec d'envoi de l'e-mail « {Subject} » à {To} (tentative {Attempt}/{Max})", msg.Subject, msg.To, msg.Attempts, MaxAttempts);
                }
            }
            await db.SaveChangesAsync(CancellationToken.None);
        }
        return sent;
    }
}

/// <summary>Modèles HTML des e-mails envoyés aux clients.</summary>
public static class EmailTemplates
{
    private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");

    private static string Layout(HotelInfo h, string title, string content) => $"""
        <div style="font-family:Segoe UI,Arial,sans-serif;max-width:600px;margin:auto;border:1px solid #e5e7eb;border-radius:8px;overflow:hidden">
          <div style="background:#1F3A5F;color:#fff;padding:18px 24px"><h2 style="margin:0">{h.Name}</h2></div>
          <div style="padding:24px;color:#1f2937">
            <h3 style="margin-top:0">{title}</h3>
            {content}
          </div>
          <div style="background:#f3f4f6;padding:12px 24px;font-size:12px;color:#6b7280">
            {h.Address} · {h.Phone} · {h.Email}
          </div>
        </div>
        """;

    public static EmailMessage ReservationConfirmation(Reservation r, HotelInfo h, byte[] voucherPdf)
    {
        var body = Layout(h, "Confirmation de votre réservation", $"""
            <p>Bonjour {r.Client!.FirstName},</p>
            <p>Nous avons le plaisir de confirmer votre réservation <b>{r.Reference}</b>.</p>
            <table style="border-collapse:collapse;width:100%">
              <tr><td style="padding:4px 0;color:#6b7280">Chambre</td><td><b>{r.Room?.RoomType?.Name}</b> (n° {r.Room?.Number})</td></tr>
              <tr><td style="padding:4px 0;color:#6b7280">Arrivée</td><td>{r.CheckIn.ToString("dddd d MMMM yyyy", Fr)}</td></tr>
              <tr><td style="padding:4px 0;color:#6b7280">Départ</td><td>{r.CheckOut.ToString("dddd d MMMM yyyy", Fr)}</td></tr>
              <tr><td style="padding:4px 0;color:#6b7280">Nuits</td><td>{r.Nights}</td></tr>
              <tr><td style="padding:4px 0;color:#6b7280">Montant total</td><td><b>{r.TotalAmount.ToString("N2", Fr)} {h.Currency}</b></td></tr>
            </table>
            <p>Votre bon de réservation (avec QR code) est joint à cet e-mail. Présentez-le à la réception le jour de votre arrivée.</p>
            <p>À très bientôt,<br/>L'équipe {h.Name}</p>
            """);
        return new EmailMessage(r.Client.Email, r.Client.FullName, $"Confirmation de réservation {r.Reference}", body,
            new[] { new EmailAttachment($"Bon-{r.Reference}.pdf", voucherPdf) });
    }

    public static EmailMessage ReservationCancelled(Reservation r, HotelInfo h) =>
        new(r.Client!.Email, r.Client.FullName, $"Annulation de la réservation {r.Reference}",
            Layout(h, "Réservation annulée", $"""
                <p>Bonjour {r.Client.FirstName},</p>
                <p>Votre réservation <b>{r.Reference}</b> du {r.CheckIn.ToString("d", Fr)} au {r.CheckOut.ToString("d", Fr)} a été annulée.</p>
                <p>Pour toute question, contactez-nous au {h.Phone}.</p>
                """));

    public static EmailMessage PaymentReceived(Reservation r, Payment p, HotelInfo h) =>
        new(r.Client!.Email, r.Client.FullName, $"Paiement reçu – {r.Reference}",
            Layout(h, "Paiement reçu", $"""
                <p>Bonjour {r.Client.FirstName},</p>
                <p>Nous avons bien reçu votre paiement de <b>{p.Amount.ToString("N2", Fr)} {h.Currency}</b> ({p.Method.Label()})
                pour la réservation <b>{r.Reference}</b>.</p>
                <p>Reste à payer : <b>{r.Balance.ToString("N2", Fr)} {h.Currency}</b></p>
                """));

    public static EmailMessage Welcome(Client c, HotelInfo h) =>
        new(c.Email, c.FullName, $"Bienvenue chez {h.Name}",
            Layout(h, "Votre compte a été créé", $"""
                <p>Bonjour {c.FirstName},</p>
                <p>Votre compte client est actif. Vous pouvez dès maintenant réserver vos séjours en ligne :
                <a href="{h.WebsiteUrl}">{h.WebsiteUrl}</a></p>
                """));

    public static EmailMessage NewEmployeeAccount(User u, string tempPassword, HotelInfo h) =>
        new(u.Email, u.FullName, $"Votre accès au back-office {h.Name}",
            Layout(h, "Accès back-office", $"""
                <p>Bonjour {u.FullName},</p>
                <p>Un compte <b>{u.Role.Label()}</b> a été créé pour vous.</p>
                <p>Identifiant : <b>{u.Username}</b><br/>Mot de passe provisoire : <b>{tempPassword}</b></p>
                <p>Merci de le modifier dès votre première connexion.</p>
                """));
}
