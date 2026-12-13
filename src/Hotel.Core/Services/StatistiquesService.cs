using System.Data;
using Hotel.Core.Donnees;
using Microsoft.Data.SqlClient;

namespace Hotel.Core.Services;

public class StatistiquesService
{
    public int NombreChambres()
    {
        return Compter("SELECT COUNT(*) FROM Chambre WHERE Statut = 'Disponible'");
    }

    public int ChambresOccupees()
    {
        return Compter("SELECT COUNT(*) FROM Reservation WHERE Statut = N'En séjour'");
    }

    public int ArriveesDuJour()
    {
        return Compter("SELECT COUNT(*) FROM Reservation WHERE DateArrivee = CAST(GETDATE() AS DATE) AND Statut IN (N'En attente', N'Confirmée')");
    }

    public int DepartsDuJour()
    {
        return Compter("SELECT COUNT(*) FROM Reservation WHERE DateDepart = CAST(GETDATE() AS DATE) AND Statut = N'En séjour'");
    }

    public int ReservationsEnAttente()
    {
        return Compter("SELECT COUNT(*) FROM Reservation WHERE Statut = N'En attente'");
    }

    public int NombreClients()
    {
        return Compter("SELECT COUNT(*) FROM Client");
    }

    public decimal EncaisseCeMois()
    {
        string sql = "SELECT ISNULL(SUM(Montant), 0) FROM Paiement " +
                     "WHERE MONTH(DatePaiement) = MONTH(GETDATE()) AND YEAR(DatePaiement) = YEAR(GETDATE())";
        using (SqlConnection connexion = BaseDeDonnees.OuvrirConnexion())
        {
            SqlCommand commande = new SqlCommand(sql, connexion);
            return (decimal)commande.ExecuteScalar();
        }
    }

    public DataTable ReservationsParStatut()
    {
        string sql = "SELECT Statut, COUNT(*) AS Nombre, SUM(Montant) AS Montant FROM Reservation GROUP BY Statut ORDER BY Nombre DESC";
        using (SqlConnection connexion = BaseDeDonnees.OuvrirConnexion())
        {
            SqlDataAdapter adaptateur = new SqlDataAdapter(sql, connexion);
            DataTable table = new DataTable();
            adaptateur.Fill(table);
            return table;
        }
    }

    private static int Compter(string sql)
    {
        using (SqlConnection connexion = BaseDeDonnees.OuvrirConnexion())
        {
            SqlCommand commande = new SqlCommand(sql, connexion);
            return (int)commande.ExecuteScalar();
        }
    }
}
