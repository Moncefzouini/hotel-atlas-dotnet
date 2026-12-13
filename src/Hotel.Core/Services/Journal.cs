using System.Data;
using Hotel.Core.Donnees;
using Microsoft.Data.SqlClient;

namespace Hotel.Core.Services;

public static class Journal
{
    public static string Application { get; set; } = "Admin";

    public static void Info(string message)
    {
        Ecrire("Info", message);
    }

    public static void Erreur(string message, Exception exception)
    {
        Ecrire("Erreur", message + " : " + exception.Message);
    }

    private static void Ecrire(string niveau, string message)
    {
        try
        {
            using (SqlConnection connexion = BaseDeDonnees.OuvrirConnexion())
            {
                string sql = "INSERT INTO Journal (Niveau, Application, Message) VALUES (@Niveau, @Application, @Message)";
                SqlCommand commande = new SqlCommand(sql, connexion);
                commande.Parameters.AddWithValue("@Niveau", niveau);
                commande.Parameters.AddWithValue("@Application", Application);
                commande.Parameters.AddWithValue("@Message", message.Length > 1000 ? message.Substring(0, 1000) : message);
                commande.ExecuteNonQuery();
            }
        }
        catch (Exception)
        {
        }
    }

    public static DataTable Derniers(int nombre)
    {
        using (SqlConnection connexion = BaseDeDonnees.OuvrirConnexion())
        {
            SqlCommand commande = new SqlCommand("SELECT TOP (@Nombre) Date, Niveau, Application, Message FROM Journal ORDER BY Id DESC", connexion);
            commande.Parameters.AddWithValue("@Nombre", nombre);
            using (SqlDataReader lecteur = commande.ExecuteReader())
            {
                DataTable table = new DataTable();
                table.Load(lecteur);
                return table;
            }
        }
    }
}
