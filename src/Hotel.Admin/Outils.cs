using System.Windows;
using Hotel.Core.Modeles;
using Hotel.Core.Services;
using Microsoft.Data.SqlClient;
using Microsoft.Win32;

namespace Hotel.Admin;

public static class Session
{
    public static Employe? Employe { get; set; }
}

public static class Outils
{
    public static void Executer(Action action)
    {
        try
        {
            action();
        }
        catch (RegleMetierException ex)
        {
            MessageBox.Show(ex.Message, "Action impossible", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (SqlException ex)
        {
            Journal.Erreur("Erreur SQL", ex);
            MessageBox.Show("Erreur de base de données :\n" + ex.Message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        catch (Exception ex)
        {
            Journal.Erreur("Erreur inattendue", ex);
            MessageBox.Show(ex.Message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    public static void Info(string message)
    {
        MessageBox.Show(message, InfosHotel.Nom, MessageBoxButton.OK, MessageBoxImage.Information);
    }

    public static bool Confirmer(string question)
    {
        return MessageBox.Show(question, "Confirmation", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
    }

    public static bool Valider(IValidable objet)
    {
        string? erreur = objet.Valider();
        if (erreur == null) return true;
        MessageBox.Show(erreur, "Formulaire incomplet", MessageBoxButton.OK, MessageBoxImage.Warning);
        return false;
    }

    public static void Exporter(string nomFichier, IEnumerable<IExportable> elements)
    {
        SaveFileDialog dialogue = new SaveFileDialog();
        dialogue.FileName = nomFichier + "-" + DateTime.Today.ToString("yyyy-MM-dd") + ".csv";
        dialogue.Filter = "Fichier CSV (*.csv)|*.csv";
        if (dialogue.ShowDialog() != true) return;

        int nombre = ExportCsv.Exporter(dialogue.FileName, elements);
        Journal.Info(nombre + " ligne(s) exportée(s) dans " + dialogue.FileName);
        Info(nombre + " ligne(s) exportée(s).");
    }
}
