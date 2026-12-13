// ============================================================================================
//  Fichier      : Hotel.Admin/Views/EmailsView.xaml.cs
//  Responsable  : Houssam
//  Rôle         : Boîte d'envoi : suivi des e-mails, renvoi, paramètres SMTP et e-mail de test.
//  À retenir    : Le mot de passe d'application Gmail est saisi ici et stocké en base.
// ============================================================================================
using System.Windows;
using System.Windows.Controls;
using Hotel.Admin.Helpers;
using Hotel.Admin.ViewModels;
using Hotel.Core.Entities;
using Hotel.Core.Services;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace Hotel.Admin.Views;

/// <summary>Paramètres SMTP (en base) et boîte d'envoi partagée avec le site.</summary>
public partial class EmailsView : UserControl
{
    private readonly OutboxViewModel _vm = new();

    public EmailsView()
    {
        InitializeComponent();
        DataContext = _vm;
        GridHelper.EnableServerSort(Grid, _vm);
        Loaded += async (_, _) => await _vm.LoadAsync();
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e) => await _vm.LoadAsync();

    private async void Settings_Click(object sender, RoutedEventArgs e)
    {
        EmailSettings model;
        await using (var db = AppServices.CreateDb())
            model = await db.EmailSettings.AsNoTracking().FirstOrDefaultAsync() ?? new EmailSettings();
        var form = new FormWindow("Paramètres SMTP", model, new[]
        {
            new FormField("Serveur SMTP", nameof(EmailSettings.Host)),
            new FormField("Port", nameof(EmailSettings.Port), FieldKind.Int),
            new FormField("Connexion sécurisée (TLS)", nameof(EmailSettings.UseSsl), FieldKind.Check),
            new FormField("Adresse Gmail", nameof(EmailSettings.Username)),
            new FormField(string.IsNullOrEmpty(model.Password) ? "Mot de passe appli" : "Nouveau mot de passe",
                nameof(EmailSettings.Password), FieldKind.Password),
            new FormField("Nom de l'expéditeur", nameof(EmailSettings.FromName)),
            new FormField("Adresse d'envoi", nameof(EmailSettings.FromAddress)),
        });
        if (form.ShowDialog() != true) return;
        await Dialogs.Run(async () =>
        {
            var password = form.GetPassword(nameof(EmailSettings.Password));
            await using var db = AppServices.CreateDb();
            var row = await db.EmailSettings.FirstOrDefaultAsync();
            if (row == null) { row = new EmailSettings(); db.EmailSettings.Add(row); }
            row.Host = model.Host?.Trim();
            row.Port = model.Port;
            row.UseSsl = model.UseSsl;
            row.Username = model.Username?.Trim();
            if (password.Length > 0) row.Password = password.Replace(" ", "");
            row.FromName = model.FromName;
            row.FromAddress = model.FromAddress;
            await db.SaveChangesAsync();
            Log.Information("Paramètres SMTP modifiés par {User} (serveur {Host}, compte {Username})",
                AppServices.CurrentUser?.Username, row.Host, row.Username);
            AppServices.Emails.Signal();
            await _vm.LoadAsync();
            if (Window.GetWindow(this) is MainWindow main) await main.RefreshSmtpBannerAsync();
            Dialogs.Success(row.IsComplete ? "Paramètres enregistrés. Les e-mails en attente vont partir."
                : "Paramètres enregistrés, mais incomplets : il manque encore le mot de passe d'application.");
        });
    }

    private async void Test_Click(object sender, RoutedEventArgs e)
    {
        var to = AppServices.CurrentUser?.Email;
        await using var db = AppServices.CreateDb();
        var s = await db.EmailSettings.AsNoTracking().FirstOrDefaultAsync() ?? new EmailSettings();
        if (s.Username?.Contains('@') == true) to = s.Username;
        if (string.IsNullOrWhiteSpace(to)) { Dialogs.Error("Aucune adresse pour le test."); return; }
        Mouse(true);
        try
        {
            await EmailService.SendAsync(s, new OutboxEmail
            {
                To = to, ToName = "Test", Subject = $"Test d'envoi – {AppServices.Hotel.Name}",
                HtmlBody = $"<p>Cet e-mail de test confirme que les paramètres SMTP du back-office {AppServices.Hotel.Name} fonctionnent.</p>"
            });
            Log.Information("E-mail de test envoyé à {To}", to);
            Dialogs.Success($"E-mail de test envoyé à {to}.");
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Échec de l'e-mail de test");
            Dialogs.Error($"Échec de l'envoi :\n{EmailService.Describe(ex)}");
        }
        finally { Mouse(false); }
    }

    private static void Mouse(bool busy) =>
        System.Windows.Input.Mouse.OverrideCursor = busy ? System.Windows.Input.Cursors.Wait : null;

    private async void Retry_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.Selected is not { } m) return;
        if (m.Status == EmailStatus.Envoye && !Dialogs.Confirm("Cet e-mail a déjà été envoyé. Le renvoyer ?")) return;
        await Dialogs.Run(async () =>
        {
            if (m.Status == EmailStatus.Envoye)
            {
                await using var db = AppServices.CreateDb();
                await db.OutboxEmails.Where(x => x.Id == m.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, EmailStatus.Echec));
            }
            await AppServices.Emails.RetryAsync(m.Id);
            await _vm.LoadAsync();
        });
    }

    private async void RetryAll_Click(object sender, RoutedEventArgs e) => await Dialogs.Run(async () =>
    {
        await using var db = AppServices.CreateDb();
        var ids = await db.OutboxEmails.Where(x => x.Status == EmailStatus.Echec).Select(x => x.Id).ToListAsync();
        if (ids.Count == 0) { Dialogs.Info("Aucun e-mail en échec."); return; }
        if (!Dialogs.Confirm($"Renvoyer les {ids.Count} e-mail(s) en échec ?")) return;
        foreach (var id in ids) await AppServices.Emails.RetryAsync(id);
        await _vm.LoadAsync();
    });

    private void Error_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.Selected is not { } m) return;
        Dialogs.Info($"À : {m.ToName} <{m.To}>\nObjet : {m.Subject}\nStatut : {m.Status.Label()} ({m.Attempts} essai(s))\n\n" +
                     (m.LastError ?? "Aucune erreur."), "E-mail");
    }
}
