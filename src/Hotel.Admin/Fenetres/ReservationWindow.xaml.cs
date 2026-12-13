using System.Windows;
using System.Windows.Controls;
using Hotel.Core.Donnees;
using Hotel.Core.Modeles;
using Hotel.Core.Services;

namespace Hotel.Admin.Fenetres;

public partial class ReservationWindow : Window
{
    private readonly ReservationService service = new ReservationService();

    public ReservationWindow(int clientId)
    {
        InitializeComponent();
        ChargerClients(clientId);
        dpArrivee.SelectedDate = DateTime.Today;
        dpDepart.SelectedDate = DateTime.Today.AddDays(1);
    }

    private void ChargerClients(int clientId)
    {
        List<Client> clients = new ClientDepot().Lister("");
        cmbClient.ItemsSource = clients;
        foreach (Client client in clients)
        {
            if (client.Id == clientId) cmbClient.SelectedItem = client;
        }
    }

    private void NouveauClient_Click(object sender, RoutedEventArgs e)
    {
        ClientWindow fenetre = new ClientWindow(new Client());
        fenetre.Owner = this;
        if (fenetre.ShowDialog() == true) ChargerClients(fenetre.Client.Id);
    }

    private bool LireCriteres(out DateTime arrivee, out DateTime depart, out int personnes)
    {
        arrivee = dpArrivee.SelectedDate ?? DateTime.Today;
        depart = dpDepart.SelectedDate ?? DateTime.Today;
        if (!int.TryParse(txtPersonnes.Text, out personnes) || personnes < 1)
        {
            Outils.Info("Le nombre de personnes doit être un entier positif.");
            return false;
        }
        return true;
    }

    private void Chercher_Click(object sender, RoutedEventArgs e)
    {
        if (!LireCriteres(out DateTime arrivee, out DateTime depart, out int personnes)) return;

        Outils.Executer(() =>
        {
            List<Chambre> libres = service.ChambresLibres(arrivee, depart, personnes);
            lstChambres.ItemsSource = libres;
            txtInfo.Text = libres.Count + " chambre(s) libre(s) pour " + (depart - arrivee).Days + " nuit(s).";
            txtTotal.Text = "";
        });
    }

    private void Chambre_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        Chambre? chambre = lstChambres.SelectedItem as Chambre;
        if (chambre == null) return;
        if (!LireCriteres(out DateTime arrivee, out DateTime depart, out int personnes)) return;

        decimal total = ReservationService.CalculerMontant(chambre.PrixNuit, arrivee, depart);
        txtTotal.Text = "Total : " + total.ToString("N2") + " " + InfosHotel.Devise;
    }

    private void Enregistrer_Click(object sender, RoutedEventArgs e)
    {
        Client? client = cmbClient.SelectedItem as Client;
        Chambre? chambre = lstChambres.SelectedItem as Chambre;
        if (client == null)
        {
            Outils.Info("Choisissez un client.");
            return;
        }
        if (chambre == null)
        {
            Outils.Info("Cherchez puis choisissez une chambre libre.");
            return;
        }
        if (!LireCriteres(out DateTime arrivee, out DateTime depart, out int personnes)) return;

        Outils.Executer(() =>
        {
            Reservation reservation = service.Creer(client.Id, chambre.Id, arrivee, depart, personnes, Reservation.Guichet, txtNotes.Text);
            Journal.Info("Réservation " + reservation.Reference + " créée au guichet par " + Session.Employe!.Identifiant);
            string message = "Réservation " + reservation.Reference + " créée.";

            if (chkConfirmer.IsChecked == true)
            {
                reservation = service.ChangerStatut(reservation.Id, Reservation.Confirmee);
                message += "\n" + EmailService.EnvoyerConfirmation(reservation);
            }

            Outils.Info(message);
            DialogResult = true;
        });
    }
}
