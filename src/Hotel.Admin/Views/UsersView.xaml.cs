// ============================================================================================
//  Fichier      : Hotel.Admin/Views/UsersView.xaml.cs
//  Responsable  : Houssam
//  Rôle         : Comptes des employés (réservé à l'administrateur).
//  À retenir    : Rôles : Admin, Manager, Réceptionniste.
// ============================================================================================
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using Hotel.Admin.Helpers;
using Hotel.Admin.ViewModels;
using Hotel.Core.Entities;
using Hotel.Core.Services;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace Hotel.Admin.Views;

public partial class UsersView : UserControl
{
    private readonly UsersViewModel _vm = new();

    public UsersView()
    {
        InitializeComponent();
        DataContext = _vm;
        GridHelper.EnableServerSort(Grid, _vm);
        Loaded += async (_, _) => await _vm.LoadAsync();
    }

    private static FormField[] Fields(bool isNew) =>
    [
        new("Identifiant *", "Username"),
        new("Nom complet *", "FullName"),
        new("E-mail *", "Email"),
        new("Téléphone", "Phone"),
        new("Rôle", "Role", FieldKind.Combo, Enum.GetValues<UserRole>()),
        new("Compte actif", "IsActive", FieldKind.Check),
        .. isNew ? new[] { new FormField("Mot de passe", "Password", FieldKind.Password) } : Array.Empty<FormField>()
    ];

    private async void Add_Click(object sender, RoutedEventArgs e)
    {
        var user = new User { PasswordHash = "-" };
        var form = new FormWindow("Nouvel employé", user, Fields(true));
        if (form.ShowDialog() != true) return;
        await Dialogs.Run(async () =>
        {
            var password = form.GetPassword("Password");
            var generated = string.IsNullOrEmpty(password);
            if (generated) password = GeneratePassword();
            else if (password.Length < 8) throw new BusinessException("Le mot de passe doit contenir au moins 8 caractères.");
            user.PasswordHash = PasswordHasher.Hash(password);
            await using var db = AppServices.CreateDb();
            db.Users.Add(user);
            await db.SaveChangesAsync();
            Log.Information("Employé {User} créé par {Admin}", user.Username, AppServices.CurrentUser?.Username);
            await AppServices.Emails.EnqueueAsync(EmailTemplates.NewEmployeeAccount(user, password, AppServices.Hotel));
            Dialogs.Info(generated
                ? $"Employé créé. Mot de passe provisoire : {password}\n(également envoyé par e-mail à {user.Email})"
                : $"Employé créé. Ses identifiants ont été envoyés à {user.Email}.");
            await _vm.LoadAsync();
        });
    }

    private async void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.Selected is not { } selected) return;
        await Dialogs.Run(async () =>
        {
            await using var db = AppServices.CreateDb();
            var user = await db.Users.FindAsync(selected.Id) ?? throw new BusinessException("Employé introuvable.");
            var form = new FormWindow("Modifier l'employé", user, Fields(false), extraValidation: () =>
                user.Id == AppServices.CurrentUser!.Id && (!user.IsActive || user.Role != UserRole.Admin)
                    ? "Vous ne pouvez pas désactiver votre propre compte ni retirer votre rôle Admin." : null);
            if (form.ShowDialog() != true) return;
            await db.SaveChangesAsync();
            Log.Information("Employé {User} modifié", user.Username);
            await _vm.LoadAsync();
        });
    }

    private async void ResetPassword_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.Selected is not { } selected) return;
        if (!Dialogs.Confirm($"Générer un nouveau mot de passe pour {selected.FullName} ?")) return;
        await Dialogs.Run(async () =>
        {
            await using var db = AppServices.CreateDb();
            var user = await db.Users.FindAsync(selected.Id) ?? throw new BusinessException("Employé introuvable.");
            var password = GeneratePassword();
            user.PasswordHash = PasswordHasher.Hash(password);
            await db.SaveChangesAsync();
            await AppServices.Emails.EnqueueAsync(EmailTemplates.NewEmployeeAccount(user, password, AppServices.Hotel));
            Log.Information("Mot de passe de {User} réinitialisé par {Admin}", user.Username, AppServices.CurrentUser?.Username);
            Dialogs.Info($"Nouveau mot de passe : {password}\n(envoyé par e-mail à {user.Email})");
        });
    }

    private async void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.Selected is not { } selected) return;
        if (selected.Id == AppServices.CurrentUser!.Id) { Dialogs.Error("Vous ne pouvez pas supprimer votre propre compte."); return; }
        if (!Dialogs.Confirm($"Supprimer l'employé {selected.FullName} ?\n(Conseil : désactivez plutôt le compte pour garder l'historique.)")) return;
        await Dialogs.Run(async () =>
        {
            await using var db = AppServices.CreateDb();
            await db.Users.Where(u => u.Id == selected.Id).ExecuteDeleteAsync();
            Log.Information("Employé {User} supprimé", selected.Username);
            await _vm.LoadAsync();
        });
    }

    private async void Export_Click(object sender, RoutedEventArgs e) => await Dialogs.Run(async () =>
        ExportHelper.Export("Employes", await _vm.GetAllFilteredAsync(), new ExportColumn<User>[]
        {
            new("Identifiant", u => u.Username), new("Nom", u => u.FullName), new("Email", u => u.Email),
            new("Téléphone", u => u.Phone), new("Rôle", u => u.Role.ToString()), new("Actif", u => u.IsActive ? "Oui" : "Non"),
            new("Créé le", u => u.CreatedAt), new("Dernière connexion", u => u.LastLoginAt)
        }));

    private static string GeneratePassword()
    {
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789";
        return new string(Enumerable.Range(0, 8).Select(_ => chars[RandomNumberGenerator.GetInt32(chars.Length)]).ToArray()) + "@1";
    }
}
