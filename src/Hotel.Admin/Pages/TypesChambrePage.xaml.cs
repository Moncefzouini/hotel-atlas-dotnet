using System.Windows;
using System.Windows.Controls;
using Hotel.Admin.Fenetres;
using Hotel.Core.Donnees;
using Hotel.Core.Modeles;
using Hotel.Core.Services;

namespace Hotel.Admin.Pages;

public partial class TypesChambrePage : UserControl
{
    private readonly TypeChambreDepot depot = new TypeChambreDepot();

    public TypesChambrePage()
    {
        InitializeComponent();
        Charger();
    }

    private void Charger()
    {
        Outils.Executer(() => grille.ItemsSource = depot.Lister(""));
    }

    private void Ajouter_Click(object sender, RoutedEventArgs e)
    {
        TypeChambreWindow fenetre = new TypeChambreWindow(new TypeChambre());
        fenetre.Owner = Window.GetWindow(this);
        if (fenetre.ShowDialog() == true) Charger();
    }

    private void Modifier_Click(object sender, RoutedEventArgs e)
    {
        TypeChambre? type = grille.SelectedItem as TypeChambre;
        if (type == null)
        {
            Outils.Info("Sélectionnez d'abord un type de chambre.");
            return;
        }

        TypeChambreWindow fenetre = new TypeChambreWindow(type);
        fenetre.Owner = Window.GetWindow(this);
        fenetre.ShowDialog();
        Charger();
    }

    private void Supprimer_Click(object sender, RoutedEventArgs e)
    {
        TypeChambre? type = grille.SelectedItem as TypeChambre;
        if (type == null) return;
        if (!Outils.Confirmer("Supprimer le type « " + type.Nom + " » ?")) return;

        Outils.Executer(() =>
        {
            depot.Supprimer(type.Id);
            Journal.Info("Type de chambre « " + type.Nom + " » supprimé");
            Charger();
        });
    }
}
