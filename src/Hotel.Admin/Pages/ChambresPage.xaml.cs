using System.Windows;
using System.Windows.Controls;
using Hotel.Admin.Fenetres;
using Hotel.Core.Donnees;
using Hotel.Core.Modeles;
using Hotel.Core.Services;

namespace Hotel.Admin.Pages;

public partial class ChambresPage : UserControl
{
    private readonly ChambreDepot depot = new ChambreDepot();

    public ChambresPage()
    {
        InitializeComponent();
        Charger();
    }

    private void Charger()
    {
        Outils.Executer(() => grille.ItemsSource = depot.Lister(txtRecherche.Text));
    }

    private void Recherche_TextChanged(object sender, TextChangedEventArgs e)
    {
        Charger();
    }

    private void Ajouter_Click(object sender, RoutedEventArgs e)
    {
        ChambreWindow fenetre = new ChambreWindow(new Chambre());
        fenetre.Owner = Window.GetWindow(this);
        if (fenetre.ShowDialog() == true) Charger();
    }

    private void Modifier_Click(object sender, RoutedEventArgs e)
    {
        Chambre? chambre = grille.SelectedItem as Chambre;
        if (chambre == null)
        {
            Outils.Info("Sélectionnez d'abord une chambre.");
            return;
        }

        ChambreWindow fenetre = new ChambreWindow(chambre);
        fenetre.Owner = Window.GetWindow(this);
        fenetre.ShowDialog();
        Charger();
    }

    private void Supprimer_Click(object sender, RoutedEventArgs e)
    {
        Chambre? chambre = grille.SelectedItem as Chambre;
        if (chambre == null) return;
        if (!Outils.Confirmer("Supprimer la chambre " + chambre.Numero + " ?")) return;

        Outils.Executer(() =>
        {
            depot.Supprimer(chambre.Id);
            Journal.Info("Chambre " + chambre.Numero + " supprimée");
            Charger();
        });
    }

    private void Exporter_Click(object sender, RoutedEventArgs e)
    {
        Outils.Executer(() => Outils.Exporter("chambres", depot.Lister(txtRecherche.Text)));
    }
}
