// ============================================================================================
//  Fichier      : Hotel.Admin/Views/ClientsView.xaml.cs
//  Responsable  : Houssam
//  Rôle         : Clients : ajout, modification, suppression, import/export Excel et CSV.
//  À retenir    : Un client qui a des réservations ne peut pas être supprimé.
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

public partial class ClientsView : UserControl
{
    private readonly ClientsViewModel _vm = new();

    public ClientsView()
    {
        InitializeComponent();
        DataContext = _vm;
        GridHelper.EnableServerSort(Grid, _vm);
        Loaded += async (_, _) => await _vm.LoadAsync();
    }

    public static readonly FormField[] Fields =
    {
        new("Prénom *", "FirstName"), new("Nom *", "LastName"), new("E-mail *", "Email"),
        new("Téléphone", "Phone"), new("Adresse", "Address"), new("Ville", "City"),
        new("Nationalité", "Nationality"), new("CIN / Passeport", "IdDocument")
    };

    /// <summary>Création d'un client (réutilisée depuis l'écran de réservation).</summary>
    public static async Task<Client?> CreateClientAsync()
    {
        var client = new Client();
        if (new FormWindow("Nouveau client", client, Fields).ShowDialog() != true) return null;
        Client? created = null;
        await Dialogs.Run(async () =>
        {
            await using var db = AppServices.CreateDb();
            if (await db.Clients.AnyAsync(c => c.Email == client.Email))
                throw new BusinessException("Un client existe déjà avec cet e-mail.");
            db.Clients.Add(client);
            await db.SaveChangesAsync();
            Log.Information("Client {Email} créé par {User}", client.Email, AppServices.CurrentUser?.Username);
            created = client;
            Dialogs.Success($"Client {client.FullName} créé.");
        });
        return created;
    }

    private async void Add_Click(object sender, RoutedEventArgs e)
    {
        if (await CreateClientAsync() != null) await _vm.LoadAsync();
    }

    private async void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.Selected is not { } selected) return;
        await Dialogs.Run(async () =>
        {
            await using var db = AppServices.CreateDb();
            var client = await db.Clients.FindAsync(selected.Id) ?? throw new BusinessException("Client introuvable.");
            if (new FormWindow("Modifier le client", client, Fields).ShowDialog() != true) return;
            await db.SaveChangesAsync();
            Log.Information("Client {Email} modifié", client.Email);
            Dialogs.Success($"Client {client.FullName} enregistré.");
            await _vm.LoadAsync();
        });
    }

    private async void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.Selected is not { } selected) return;
        await Dialogs.Run(async () =>
        {
            await using var db = AppServices.CreateDb();
            if (await db.Reservations.AnyAsync(r => r.ClientId == selected.Id))
                throw new BusinessException("Ce client possède des réservations : suppression impossible.");
            if (!Dialogs.Confirm($"Supprimer le client {selected.FullName} ?")) return;
            await db.Clients.Where(c => c.Id == selected.Id).ExecuteDeleteAsync();
            Log.Information("Client {Email} supprimé", selected.Email);
            await _vm.LoadAsync();
        });
    }

    private void Book_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.Selected is not { } selected) { Dialogs.Info("Sélectionnez d'abord un client."); return; }
        new ReservationEditWindow(null, selected.Id) { Owner = Window.GetWindow(this) }.ShowDialog();
    }

    private async void Import_Click(object sender, RoutedEventArgs e)
    {
        var path = Dialogs.OpenFile(ExportHelper.ImportFilter);
        if (path == null) return;
        await Dialogs.Run(async () =>
        {
            await using var db = AppServices.CreateDb();
            var report = await DataExchangeService.ImportClientsAsync(db, path);
            Dialogs.Info(report.ToString(), "Import des clients");
            await _vm.LoadAsync();
        });
    }

    private async void Export_Click(object sender, RoutedEventArgs e) => await Dialogs.Run(async () =>
        ExportHelper.Export("Clients", await _vm.GetAllFilteredAsync(), new ExportColumn<Client>[]
        {
            new("Prénom", c => c.FirstName), new("Nom", c => c.LastName), new("Email", c => c.Email),
            new("Téléphone", c => c.Phone), new("Adresse", c => c.Address), new("Ville", c => c.City),
            new("Nationalité", c => c.Nationality), new("CIN/Passeport", c => c.IdDocument),
            new("Compte en ligne", c => c.HasOnlineAccount ? "Oui" : "Non"), new("Créé le", c => c.CreatedAt)
        }));
}
