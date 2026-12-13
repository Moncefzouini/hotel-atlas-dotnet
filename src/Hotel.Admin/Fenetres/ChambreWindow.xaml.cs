using System.Windows;
using Hotel.Core.Donnees;
using Hotel.Core.Modeles;
using Hotel.Core.Services;

namespace Hotel.Admin.Fenetres;

public partial class ChambreWindow : Window
{
    private readonly Chambre chambre;

    public ChambreWindow(Chambre chambre)
    {
        InitializeComponent();
        this.chambre = chambre;
        cmbType.ItemsSource = new TypeChambreDepot().Lister("");
        cmbStatut.ItemsSource = Chambre.Statuts;
        DataContext = chambre;
        Title = chambre.Id == 0 ? "Nouvelle chambre" : "Modifier la chambre " + chambre.Numero;
    }

    private void Enregistrer_Click(object sender, RoutedEventArgs e)
    {
        if (!Outils.Valider(chambre)) return;

        Outils.Executer(() =>
        {
            ChambreDepot depot = new ChambreDepot();
            if (chambre.Id == 0) depot.Ajouter(chambre);
            else depot.Modifier(chambre);
            Journal.Info("Chambre " + chambre.Numero + " enregistrée");
            DialogResult = true;
        });
    }
}
