using System.Windows;
using Hotel.Core.Donnees;
using Hotel.Core.Modeles;
using Hotel.Core.Services;

namespace Hotel.Admin.Fenetres;

public partial class TypeChambreWindow : Window
{
    private readonly TypeChambre type;

    public TypeChambreWindow(TypeChambre type)
    {
        InitializeComponent();
        this.type = type;
        DataContext = type;
        Title = type.Id == 0 ? "Nouveau type de chambre" : "Modifier le type de chambre";
    }

    private void Enregistrer_Click(object sender, RoutedEventArgs e)
    {
        if (!Outils.Valider(type)) return;

        Outils.Executer(() =>
        {
            TypeChambreDepot depot = new TypeChambreDepot();
            if (type.Id == 0) depot.Ajouter(type);
            else depot.Modifier(type);
            Journal.Info("Type de chambre « " + type.Nom + " » enregistré");
            DialogResult = true;
        });
    }
}
