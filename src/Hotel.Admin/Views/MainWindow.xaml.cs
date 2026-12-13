// ============================================================================================
//  Fichier      : Hotel.Admin/Views/MainWindow.xaml.cs
//  Responsable  : Houssam
//  Rôle         : Fenêtre principale : menu latéral, changement d'écran, badge des alertes et bandeau SMTP.
//  À retenir    : Le menu affiche certains écrans seulement à l'administrateur.
// ============================================================================================
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Hotel.Admin.Helpers;
using Hotel.Core.Entities;
using Hotel.Core.Services;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace Hotel.Admin.Views;

public partial class MainWindow : Window
{
    private readonly DispatcherTimer _alertTimer = new() { Interval = TimeSpan.FromMinutes(5) };
    public bool LoggedOut { get; private set; }

    public MainWindow()
    {
        InitializeComponent();
        var user = AppServices.CurrentUser!;
        HotelName.Text = AppServices.Hotel.Name;
        UserName.Text = user.FullName;
        UserRole.Text = $"{user.Role.Label()} · {user.Username}";
        UsersNav.Visibility = AppServices.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
        EmailsNav.Visibility = UsersNav.Visibility;
        LogsNav.Visibility = UsersNav.Visibility;
        Title = $"{AppServices.Hotel.Name} — Back-office";
        // Le premier élément du menu est coché pendant InitializeComponent (Host pas encore créé).
        Host.Content = new DashboardView();

        _alertTimer.Tick += async (_, _) => await RefreshAlertsAsync();
        Loaded += async (_, _) =>
        {
            await RefreshAlertsAsync();
            _alertTimer.Start();
        };
        Closed += (_, _) => _alertTimer.Stop();
    }

    /// <summary>Génère les nouvelles alertes et met à jour le badge du menu.</summary>
    public async Task RefreshAlertsAsync()
    {
        try
        {
            await using var db = AppServices.CreateDb();
            var service = new AlertService(db);
            await service.GenerateAsync();
            var count = await service.UnreadCountAsync();
            AlertCount.Text = count.ToString();
            AlertBadge.Visibility = count > 0 ? Visibility.Visible : Visibility.Collapsed;
            await RefreshSmtpBannerAsync(db);
        }
        catch (Exception ex) { Log.Error(ex, "Rafraîchissement des alertes"); }
    }

    /// <summary>Bandeau visible tant que des e-mails attendent faute de paramètres SMTP complets.</summary>
    public async Task RefreshSmtpBannerAsync(Hotel.Core.Data.HotelDbContext? db = null)
    {
        try
        {
            var own = db == null;
            db ??= AppServices.CreateDb();
            try
            {
                var settings = await db.EmailSettings.AsNoTracking().FirstOrDefaultAsync() ?? new EmailSettings();
                var pending = await db.OutboxEmails.CountAsync(m => m.Status == EmailStatus.EnAttente);
                if (settings.IsComplete || pending == 0) { SmtpBanner.Visibility = Visibility.Collapsed; return; }
                var why = string.IsNullOrWhiteSpace(settings.Host) ? "aucun serveur SMTP n'est configuré"
                        : "le mot de passe d'application de " + settings.Username + " n'est pas renseigné";
                SmtpBannerText.Text = $"⚠ {pending} e-mail(s) client en attente : {why}. Ils partiront dès que l'envoi sera configuré.";
                SmtpBannerButton.Visibility = AppServices.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
                if (!AppServices.IsAdmin) SmtpBannerText.Text += " Prévenez un administrateur.";
                SmtpBanner.Visibility = Visibility.Visible;
            }
            finally { if (own) await db.DisposeAsync(); }
        }
        catch (Exception ex) { Log.Error(ex, "Vérification des paramètres SMTP"); }
    }

    private void SmtpBanner_Click(object sender, RoutedEventArgs e) => EmailsNav.IsChecked = true;

    /// <summary>Affiche un message de confirmation pendant 3 secondes (fondu).</summary>
    public void ShowToast(string message)
    {
        ToastText.Text = message;
        var anim = new System.Windows.Media.Animation.DoubleAnimationUsingKeyFrames();
        anim.KeyFrames.Add(new System.Windows.Media.Animation.LinearDoubleKeyFrame(1, TimeSpan.FromMilliseconds(200)));
        anim.KeyFrames.Add(new System.Windows.Media.Animation.LinearDoubleKeyFrame(1, TimeSpan.FromMilliseconds(3200)));
        anim.KeyFrames.Add(new System.Windows.Media.Animation.LinearDoubleKeyFrame(0, TimeSpan.FromMilliseconds(3700)));
        Toast.BeginAnimation(OpacityProperty, anim);
    }

    private void Nav_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is not RadioButton { Tag: string tag } || Host == null) return;
        Host.Content = tag switch
        {
            "dashboard" => new DashboardView(),
            "reservations" => new ReservationsView(),
            "rooms" => new RoomsView(),
            "types" => new RoomTypesView(),
            "clients" => new ClientsView(),
            "payments" => new PaymentsView(),
            "alerts" => new AlertsView(this),
            "users" => new UsersView(),
            "emails" => new EmailsView(),
            "logs" => new LogsView(),
            _ => null
        };
    }

    private void Logout_Click(object sender, RoutedEventArgs e)
    {
        if (!Dialogs.Confirm("Se déconnecter ?")) return;
        Log.Information("Déconnexion de {User}", AppServices.CurrentUser?.Username);
        AppServices.CurrentUser = null;
        LoggedOut = true;
        Close();
    }

    private async void ChangePassword_Click(object sender, RoutedEventArgs e)
    {
        var model = new PasswordChange();
        var form = new FormWindow("Changer mon mot de passe", model, new[]
        {
            new FormField("Mot de passe actuel", "Current", FieldKind.Password),
            new FormField("Nouveau mot de passe", "New", FieldKind.Password),
            new FormField("Confirmation", "Confirm", FieldKind.Password),
        });
        if (form.ShowDialog() != true) return;
        await Dialogs.Run(async () =>
        {
            var current = form.GetPassword("Current");
            var newPwd = form.GetPassword("New");
            if (newPwd.Length < 8) throw new BusinessException("Le nouveau mot de passe doit contenir au moins 8 caractères.");
            if (newPwd != form.GetPassword("Confirm")) throw new BusinessException("La confirmation ne correspond pas.");
            await using var db = AppServices.CreateDb();
            var user = await db.Users.FindAsync(AppServices.CurrentUser!.Id)
                       ?? throw new BusinessException("Utilisateur introuvable.");
            if (!PasswordHasher.Verify(current, user.PasswordHash))
                throw new BusinessException("Mot de passe actuel incorrect.");
            user.PasswordHash = PasswordHasher.Hash(newPwd);
            await db.SaveChangesAsync();
            Log.Information("Mot de passe modifié par {User}", user.Username);
            Dialogs.Success("Mot de passe modifié.");
        });
    }

    private class PasswordChange { public string Current { get; set; } = ""; public string New { get; set; } = ""; public string Confirm { get; set; } = ""; }
}
