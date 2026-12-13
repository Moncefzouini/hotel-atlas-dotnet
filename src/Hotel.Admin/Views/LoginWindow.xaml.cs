// ============================================================================================
//  Fichier      : Hotel.Admin/Views/LoginWindow.xaml.cs
//  Responsable  : Houssam
//  Rôle         : Fenêtre de connexion des employés.
//  À retenir    : Vérifie le mot de passe avec PasswordHasher.Verify et refuse les comptes désactivés.
// ============================================================================================
using System.Windows;
using Hotel.Core.Services;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace Hotel.Admin.Views;

public partial class LoginWindow : Window
{
    private int _failures;

    public LoginWindow()
    {
        InitializeComponent();
        HotelName.Text = AppServices.Hotel.Name;
        Loaded += (_, _) => UsernameBox.Focus();
    }

    private async void Login_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = "";
        var username = UsernameBox.Text.Trim();
        if (username == "" || PasswordBox.Password == "")
        {
            ErrorText.Text = "Saisissez votre identifiant et votre mot de passe.";
            return;
        }
        LoginButton.IsEnabled = false;
        try
        {
            await using var db = AppServices.CreateDb();
            var user = await db.Users.FirstOrDefaultAsync(u => u.Username == username);
            var password = PasswordBox.Password;
            var ok = user != null && await Task.Run(() => PasswordHasher.Verify(password, user.PasswordHash));
            if (!ok)
            {
                _failures++;
                Log.Warning("Échec de connexion au back-office pour {User} ({Count})", username, _failures);
                ErrorText.Text = "Identifiant ou mot de passe incorrect.";
                if (_failures >= 3) await Task.Delay(1500 * (_failures - 2)); // ralentit le brute-force
                return;
            }
            if (!user!.IsActive)
            {
                ErrorText.Text = "Ce compte est désactivé. Contactez un administrateur.";
                return;
            }
            user.LastLoginAt = DateTime.Now;
            await db.SaveChangesAsync();
            AppServices.CurrentUser = user;
            Log.Information("Connexion de {User} ({Role})", user.Username, user.Role);
            DialogResult = true;
        }
        finally { LoginButton.IsEnabled = true; }
    }
}
