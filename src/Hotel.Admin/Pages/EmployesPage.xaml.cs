using System.Windows;
using System.Windows.Controls;
using Hotel.Admin.Fenetres;
using Hotel.Core.Donnees;
using Hotel.Core.Modeles;
using Hotel.Core.Services;

namespace Hotel.Admin.Pages;

public partial class EmployesPage : UserControl
{
    private readonly EmployeDepot depot = new EmployeDepot();

    public EmployesPage()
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
        EmployeWindow fenetre = new EmployeWindow(new Receptionniste());
        fenetre.Owner = Window.GetWindow(this);
        if (fenetre.ShowDialog() == true) Charger();
    }

    private void Modifier_Click(object sender, RoutedEventArgs e)
    {
        Employe? employe = grille.SelectedItem as Employe;
        if (employe == null)
        {
            Outils.Info("Sélectionnez d'abord un employé.");
            return;
        }

        EmployeWindow fenetre = new EmployeWindow(employe);
        fenetre.Owner = Window.GetWindow(this);
        fenetre.ShowDialog();
        Charger();
    }

    private void Supprimer_Click(object sender, RoutedEventArgs e)
    {
        Employe? employe = grille.SelectedItem as Employe;
        if (employe == null) return;
        if (employe.Id == Session.Employe!.Id)
        {
            Outils.Info("Vous ne pouvez pas supprimer votre propre compte.");
            return;
        }
        if (!Outils.Confirmer("Supprimer l'employé " + employe.NomComplet + " ?\n(Conseil : désactivez plutôt le compte.)")) return;

        Outils.Executer(() =>
        {
            depot.Supprimer(employe.Id);
            Journal.Info("Employé " + employe.Identifiant + " supprimé par " + Session.Employe.Identifiant);
            Charger();
        });
    }
}
