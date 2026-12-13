using System.Text.Json;
using Hotel.Core.Entities;
using Microsoft.EntityFrameworkCore;
using MimeKit;
using Serilog;

namespace Hotel.Core.Data;

/// <summary>
/// Création de la ligne EmailSettings, avec reprise (une seule fois) de ce que les anciennes versions
/// gardaient sur le disque : smtp.json et les e-mails .eml non envoyés du dossier « mails ».
/// </summary>
public static class LocalDataImporter
{
    public static string LegacySmtpFile => Path.Combine(DbConfig.DefaultDataFolder, "smtp.json");
    public static string LegacyMailFolder => Path.Combine(DbConfig.DefaultDataFolder, "mails");

    public static async Task EnsureEmailSettingsAsync(HotelDbContext db)
    {
        if (await db.EmailSettings.AnyAsync()) return;
        var settings = new EmailSettings();
        var imported = 0;
        if (db.IsSqlServer)
        {
            ReadSmtpJson(settings);
            imported = AddLegacyMails(db);
        }
        db.EmailSettings.Add(settings);
        try
        {
            await db.SaveChangesAsync();
            if (db.IsSqlServer)
                Log.Information("Paramètres e-mail créés en base (serveur : {Host}) ; {Count} ancien(s) e-mail(s) .eml repris dans la boîte d'envoi",
                    string.IsNullOrEmpty(settings.Host) ? "aucun" : settings.Host, imported);
        }
        catch (DbUpdateException)
        {
            // Le site et le back-office ont démarré ensemble : l'autre a déjà créé la ligne.
            db.ChangeTracker.Clear();
        }
    }

    private static void ReadSmtpJson(EmailSettings s)
    {
        if (!File.Exists(LegacySmtpFile)) return;
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(LegacySmtpFile),
                new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            if (!doc.RootElement.TryGetProperty("Email", out var e)) return;
            string? Str(string name) => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
            s.Host = Str("Host");
            s.Username = Str("Username");
            s.Password = Str("Password");
            if (Str("FromName") is { Length: > 0 } fromName) s.FromName = fromName;
            if (Str("FromAddress") is { Length: > 0 } fromAddress) s.FromAddress = fromAddress;
            if (e.TryGetProperty("Port", out var port) && port.TryGetInt32(out var p)) s.Port = p;
            if (e.TryGetProperty("UseSsl", out var ssl) && ssl.ValueKind is JsonValueKind.True or JsonValueKind.False) s.UseSsl = ssl.GetBoolean();
        }
        catch (Exception ex) { Log.Warning(ex, "Lecture de l'ancien fichier {File} impossible", LegacySmtpFile); }
    }

    private static int AddLegacyMails(HotelDbContext db)
    {
        if (!Directory.Exists(LegacyMailFolder)) return 0;
        var count = 0;
        foreach (var file in Directory.EnumerateFiles(LegacyMailFolder, "*.eml"))
        {
            try
            {
                var mime = MimeMessage.Load(file);
                var to = mime.To.Mailboxes.FirstOrDefault();
                if (to == null) continue;
                var part = mime.Attachments.OfType<MimePart>().FirstOrDefault();
                byte[]? data = null;
                if (part?.Content != null)
                {
                    using var ms = new MemoryStream();
                    part.Content.DecodeTo(ms);
                    data = ms.ToArray();
                }
                db.OutboxEmails.Add(new OutboxEmail
                {
                    To = to.Address, ToName = to.Name ?? "", Subject = mime.Subject ?? "(sans objet)",
                    HtmlBody = mime.HtmlBody ?? System.Net.WebUtility.HtmlEncode(mime.TextBody ?? ""),
                    AttachmentName = part?.FileName, AttachmentType = part?.ContentType.MimeType, AttachmentData = data,
                    // Anciens e-mails : jamais renvoyés automatiquement, seulement à la demande depuis le back-office.
                    Status = EmailStatus.Echec, LastError = "Repris de l'ancien dossier « mails » (non envoyé à l'époque).",
                    CreatedAt = File.GetLastWriteTime(file), NextAttemptAt = DateTime.Now
                });
                count++;
            }
            catch (Exception ex) { Log.Warning(ex, "E-mail {File} non repris", file); }
        }
        return count;
    }
}
