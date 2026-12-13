using System.Windows;
using Hotel.Admin.Pages;
using Hotel.Core.Services;

namespace Hotel.Admin.Fenetres;

public partial class MainWindow : Window
{
    public bool Deconnecte { get; private set; }

    public MainWindow()
    {
        InitializeComponent();
        txtEmploye.Text = Session.Employe!.NomComplet + "\n" + Session.Employe.Role;

        if (!Session.Employe.PeutGererEmployes)
            btnEmployes.Visibility = Visibility.Collapsed;

        zoneContenu.Content = new TableauBordPage();
    }

    private void TableauBord_Click(object sender, RoutedEventArgs e)
    {
        zoneContenu.Content = new TableauBordPage();
    }

    private void Reservations_Click(object sender, RoutedEventArgs e)
    {
        zoneContenu.Content = new ReservationsPage();
    }

    private void Chambres_Click(object sender, RoutedEventArgs e)
    {
        zoneContenu.Content = new ChambresPage();
    }

    private void Types_Click(object sender, RoutedEventArgs e)
    {
        zoneContenu.Content = new TypesChambrePage();
    }

    private void Clients_Click(object sender, RoutedEventArgs e)
    {
        zoneContenu.Content = new ClientsPage();
    }

    private void Paiements_Click(object sender, RoutedEventArgs e)
    {
        zoneContenu.Content = new PaiementsPage();
    }

    private void Employes_Click(object sender, RoutedEventArgs e)
    {
        zoneContenu.Content = new EmployesPage();
    }

    private void Deconnexion_Click(object sender, RoutedEventArgs e)
    {
        if (!Outils.Confirmer("Voulez-vous vous déconnecter ?")) return;
        Journal.Info(Session.Employe!.Description() + " déconnecté");
        Session.Employe = null;
        Deconnecte = true;
        Close();
    }
}
