using System.Windows;
using System.Windows.Controls;
using Hotel.Admin.Fenetres;
using Hotel.Core.Donnees;
using Hotel.Core.Modeles;
using Hotel.Core.Services;

namespace Hotel.Admin.Pages;

public partial class ClientsPage : UserControl
{
    private readonly ClientDepot depot = new ClientDepot();

    public ClientsPage()
    {
        InitializeComponent();
        Charger();
    }

    private void Charger()
    {
        Outils.Executer(() => grille.ItemsSource = depot.Lister(txtRecherche.Text));
    }

    private Client? Selection()
    {
        Client? client = grille.SelectedItem as Client;
        if (client == null) Outils.Info("Sélectionnez d'abord un client dans la liste.");
        return client;
    }

    private void Recherche_TextChanged(object sender, TextChangedEventArgs e)
    {
        Charger();
    }

    private void Ajouter_Click(object sender, RoutedEventArgs e)
    {
        ClientWindow fenetre = new ClientWindow(new Client());
        fenetre.Owner = Window.GetWindow(this);
        if (fenetre.ShowDialog() == true) Charger();
    }

    private void Modifier_Click(object sender, RoutedEventArgs e)
    {
        Client? client = Selection();
        if (client == null) return;

        ClientWindow fenetre = new ClientWindow(client);
        fenetre.Owner = Window.GetWindow(this);
        fenetre.ShowDialog();
        Charger();
    }

    private void Supprimer_Click(object sender, RoutedEventArgs e)
    {
        Client? client = Selection();
        if (client == null) return;
        if (!Outils.Confirmer("Supprimer le client " + client.NomComplet + " ?")) return;

        Outils.Executer(() =>
        {
            depot.Supprimer(client.Id);
            Journal.Info("Client " + client.Email + " supprimé");
            Charger();
        });
    }

    private void Reserver_Click(object sender, RoutedEventArgs e)
    {
        Client? client = Selection();
        if (client == null) return;

        ReservationWindow fenetre = new ReservationWindow(client.Id);
        fenetre.Owner = Window.GetWindow(this);
        fenetre.ShowDialog();
    }

    private void Exporter_Click(object sender, RoutedEventArgs e)
    {
        Outils.Executer(() => Outils.Exporter("clients", depot.Lister(txtRecherche.Text)));
    }
}
