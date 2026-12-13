using System.Windows;
using System.Windows.Controls;
using Hotel.Admin.Fenetres;
using Hotel.Core.Donnees;
using Hotel.Core.Modeles;
using Hotel.Core.Services;

namespace Hotel.Admin.Pages;

public partial class PaiementsPage : UserControl
{
    private readonly PaiementDepot depot = new PaiementDepot();

    public PaiementsPage()
    {
        InitializeComponent();
        if (!Session.Employe!.PeutSupprimerPaiement)
            btnSupprimer.Visibility = Visibility.Collapsed;
        Charger();
    }

    private void Charger()
    {
        Outils.Executer(() =>
        {
            List<Paiement> paiements = depot.Lister(txtRecherche.Text);
            grille.ItemsSource = paiements;

            decimal total = 0;
            foreach (Paiement paiement in paiements)
            {
                total += paiement.Montant;
            }
            txtTotal.Text = paiements.Count + " paiement(s) — total : " + total.ToString("N2") + " " + InfosHotel.Devise;
        });
    }

    private void Recherche_TextChanged(object sender, TextChangedEventArgs e)
    {
        Charger();
    }

    private void Encaisser_Click(object sender, RoutedEventArgs e)
    {
        PaiementWindow fenetre = new PaiementWindow(null);
        fenetre.Owner = Window.GetWindow(this);
        if (fenetre.ShowDialog() == true) Charger();
    }

    private void Supprimer_Click(object sender, RoutedEventArgs e)
    {
        Paiement? paiement = grille.SelectedItem as Paiement;
        if (paiement == null) return;
        if (!Outils.Confirmer("Supprimer le paiement de " + paiement.Montant.ToString("N2") + " (" + paiement.ReferenceReservation + ") ?")) return;

        Outils.Executer(() =>
        {
            depot.Supprimer(paiement.Id);
            Journal.Info("Paiement " + paiement.Id + " de " + paiement.Montant.ToString("N2") + " supprimé par " + Session.Employe!.Identifiant);
            Charger();
        });
    }

    private void Exporter_Click(object sender, RoutedEventArgs e)
    {
        Outils.Executer(() => Outils.Exporter("paiements", depot.Lister(txtRecherche.Text)));
    }
}
