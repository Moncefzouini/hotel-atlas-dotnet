using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Hotel.Admin.Fenetres;
using Hotel.Core.Donnees;
using Hotel.Core.Modeles;
using Hotel.Core.Services;
using Microsoft.Win32;

namespace Hotel.Admin.Pages;

public partial class ReservationsPage : UserControl
{
    private const string Tous = "Tous";
    private readonly ReservationDepot depot = new ReservationDepot();
    private readonly ReservationService service = new ReservationService();

    public ReservationsPage()
    {
        InitializeComponent();
        cmbStatut.Items.Add(Tous);
        foreach (string statut in Reservation.Statuts)
        {
            cmbStatut.Items.Add(statut);
        }
        cmbStatut.SelectedIndex = 0;
    }

    private void Page_Loaded(object sender, RoutedEventArgs e)
    {
        Charger();
    }

    private void Charger()
    {
        if (!IsLoaded) return;
        string statut = (string)cmbStatut.SelectedItem;
        if (statut == Tous) statut = "";
        Outils.Executer(() => grille.ItemsSource = depot.Lister(txtRecherche.Text, statut));
    }

    private Reservation? Selection()
    {
        Reservation? reservation = grille.SelectedItem as Reservation;
        if (reservation == null) Outils.Info("Sélectionnez d'abord une réservation.");
        return reservation;
    }

    private void Recherche_TextChanged(object sender, TextChangedEventArgs e)
    {
        Charger();
    }

    private void Statut_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        Charger();
    }

    private void Nouvelle_Click(object sender, RoutedEventArgs e)
    {
        ReservationWindow fenetre = new ReservationWindow(0);
        fenetre.Owner = Window.GetWindow(this);
        if (fenetre.ShowDialog() == true) Charger();
    }

    private void ChangerStatut(string nouveau, string question)
    {
        Reservation? reservation = Selection();
        if (reservation == null) return;
        if (!Outils.Confirmer(question + " (" + reservation.Reference + ")")) return;

        Outils.Executer(() =>
        {
            Reservation modifiee = service.ChangerStatut(reservation.Id, nouveau);
            Journal.Info("Réservation " + modifiee.Reference + " : " + nouveau + " (par " + Session.Employe!.Identifiant + ")");

            if (nouveau == Reservation.Confirmee) Outils.Info(EmailService.EnvoyerConfirmation(modifiee));
            if (nouveau == Reservation.Annulee) Outils.Info(EmailService.EnvoyerAnnulation(modifiee));
            Charger();
        });
    }

    private void Confirmer_Click(object sender, RoutedEventArgs e)
    {
        ChangerStatut(Reservation.Confirmee, "Confirmer la réservation et envoyer l'e-mail ?");
    }

    private void Arrivee_Click(object sender, RoutedEventArgs e)
    {
        ChangerStatut(Reservation.EnSejour, "Enregistrer l'arrivée du client ?");
    }

    private void Depart_Click(object sender, RoutedEventArgs e)
    {
        ChangerStatut(Reservation.Terminee, "Enregistrer le départ du client ?");
    }

    private void Annuler_Click(object sender, RoutedEventArgs e)
    {
        ChangerStatut(Reservation.Annulee, "Annuler la réservation ?");
    }

    private void Paiement_Click(object sender, RoutedEventArgs e)
    {
        Reservation? reservation = Selection();
        if (reservation == null) return;
        if (reservation.Reste <= 0)
        {
            Outils.Info("Cette réservation est déjà entièrement payée.");
            return;
        }

        PaiementWindow fenetre = new PaiementWindow(reservation);
        fenetre.Owner = Window.GetWindow(this);
        if (fenetre.ShowDialog() == true) Charger();
    }

    private void Pdf_Click(object sender, RoutedEventArgs e)
    {
        Reservation? reservation = Selection();
        if (reservation == null) return;

        SaveFileDialog dialogue = new SaveFileDialog();
        dialogue.FileName = "Bon-" + reservation.Reference + ".pdf";
        dialogue.Filter = "Document PDF (*.pdf)|*.pdf";
        if (dialogue.ShowDialog() != true) return;

        Outils.Executer(() =>
        {
            File.WriteAllBytes(dialogue.FileName, PdfService.BonDeReservation(reservation));
            Process.Start(new ProcessStartInfo(dialogue.FileName) { UseShellExecute = true });
        });
    }

    private void Email_Click(object sender, RoutedEventArgs e)
    {
        Reservation? reservation = Selection();
        if (reservation == null) return;
        if (reservation.Statut == Reservation.Annulee)
        {
            Outils.Info("Cette réservation est annulée.");
            return;
        }

        Outils.Info(EmailService.EnvoyerConfirmation(reservation));
    }

    private void Exporter_Click(object sender, RoutedEventArgs e)
    {
        Outils.Executer(() => Outils.Exporter("reservations", (List<Reservation>)grille.ItemsSource));
    }
}
