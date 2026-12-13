using Microsoft.Data.SqlClient;

namespace Hotel.Core.Donnees;

public static class BaseDeDonnees
{
    public static string ChaineConnexion { get; set; } =
        "Server=.\\SQLEXPRESS;Database=HotelAtlasDb;Trusted_Connection=True;TrustServerCertificate=True;";

    public static SqlConnection OuvrirConnexion()
    {
        SqlConnection connexion = new SqlConnection(ChaineConnexion);
        connexion.Open();
        return connexion;
    }

    public static void Initialiser()
    {
        SqlConnectionStringBuilder constructeur = new SqlConnectionStringBuilder(ChaineConnexion);
        string nomBase = constructeur.InitialCatalog;
        constructeur.InitialCatalog = "master";

        using (SqlConnection connexion = new SqlConnection(constructeur.ConnectionString))
        {
            connexion.Open();
            SqlCommand commande = new SqlCommand("IF DB_ID(@Nom) IS NULL EXEC('CREATE DATABASE [" + nomBase + "]')", connexion);
            commande.Parameters.AddWithValue("@Nom", nomBase);
            commande.ExecuteNonQuery();
        }

        using (SqlConnection connexion = OuvrirConnexion())
        {
            SqlCommand commande = new SqlCommand(ScriptBase.CreationTables, connexion);
            commande.ExecuteNonQuery();

            SqlCommand compter = new SqlCommand("SELECT COUNT(*) FROM Employe", connexion);
            int nombre = (int)compter.ExecuteScalar();
            if (nombre > 0) return;
        }

        DonneesDemo.Inserer();
    }
}
