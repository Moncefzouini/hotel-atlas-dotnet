using System.Windows;
using System.Windows.Controls;
using Hotel.Core.Services;

namespace Hotel.Admin.Pages;

public partial class TableauBordPage : UserControl
{
    private readonly StatistiquesService stats = new StatistiquesService();

    public TableauBordPage()
    {
        InitializeComponent();
        Charger();
    }

    private void Charger()
    {
        Outils.Executer(() =>
        {
            int chambres = stats.NombreChambres();
            int occupees = stats.ChambresOccupees();
            int taux = chambres == 0 ? 0 : occupees * 100 / chambres;

            txtOccupation.Text = taux + " %  (" + occupees + "/" + chambres + ")";
            txtArrivees.Text = stats.ArriveesDuJour().ToString();
            txtDeparts.Text = stats.DepartsDuJour().ToString();
            txtAttente.Text = stats.ReservationsEnAttente().ToString();
            txtEncaisse.Text = stats.EncaisseCeMois().ToString("N0");
            txtClients.Text = stats.NombreClients().ToString();

            grilleStatuts.ItemsSource = stats.ReservationsParStatut().DefaultView;
            grilleJournal.ItemsSource = Journal.Derniers(20).DefaultView;
        });
    }

    private void Actualiser_Click(object sender, RoutedEventArgs e)
    {
        Charger();
    }
}
