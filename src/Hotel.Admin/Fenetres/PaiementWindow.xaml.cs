using System.Windows;
using System.Windows.Controls;
using Hotel.Core.Donnees;
using Hotel.Core.Modeles;
using Hotel.Core.Services;

namespace Hotel.Admin.Fenetres;

public partial class PaiementWindow : Window
{
    public PaiementWindow(Reservation? reservation)
    {
        InitializeComponent();
        cmbMode.ItemsSource = Paiement.Modes;
        cmbMode.SelectedIndex = 0;

        List<Reservation> aPayer = new List<Reservation>();
        if (reservation != null)
        {
            aPayer.Add(reservation);
        }
        else
        {
            foreach (Reservation r in new ReservationDepot().Lister(""))
            {
                if (r.Statut != Reservation.Annulee && r.Reste > 0) aPayer.Add(r);
            }
        }
        cmbReservation.ItemsSource = aPayer;
        cmbReservation.SelectedIndex = 0;
    }

    private void Reservation_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        Reservation? reservation = cmbReservation.SelectedItem as Reservation;
        if (reservation != null) txtMontant.Text = reservation.Reste.ToString("0.00");
    }

    private void Encaisser_Click(object sender, RoutedEventArgs e)
    {
        Reservation? reservation = cmbReservation.SelectedItem as Reservation;
        if (reservation == null)
        {
            Outils.Info("Aucune réservation à encaisser.");
            return;
        }
        if (!decimal.TryParse(txtMontant.Text, out decimal montant))
        {
            Outils.Info("Le montant n'est pas un nombre valide.");
            return;
        }

        Outils.Executer(() =>
        {
            new ReservationService().AjouterPaiement(reservation.Id, montant, (string)cmbMode.SelectedItem, txtNotes.Text);
            Journal.Info("Paiement de " + montant.ToString("N2") + " encaissé pour " + reservation.Reference + " par " + Session.Employe!.Identifiant);
            Outils.Info("Paiement de " + montant.ToString("N2") + " " + InfosHotel.Devise + " enregistré.");
            DialogResult = true;
        });
    }
}
