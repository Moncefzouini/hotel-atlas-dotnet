using Hotel.Core.Modeles;
using Microsoft.Data.SqlClient;

namespace Hotel.Core.Donnees;

public class EmployeDepot : DepotBase<Employe>
{
    protected override string NomTable
    {
        get { return "Employe"; }
    }

    protected override Employe Convertir(SqlDataReader lecteur)
    {
        Employe employe = Employe.Creer((string)lecteur["Role"]);
        employe.Id = (int)lecteur["Id"];
        employe.Prenom = (string)lecteur["Prenom"];
        employe.Nom = (string)lecteur["Nom"];
        employe.Email = (string)lecteur["Email"];
        employe.Telephone = (string)lecteur["Telephone"];
        employe.Identifiant = (string)lecteur["Identifiant"];
        employe.MotDePasseHash = (string)lecteur["MotDePasseHash"];
        employe.Actif = (bool)lecteur["Actif"];
        if (lecteur["DerniereConnexion"] != DBNull.Value)
            employe.DerniereConnexion = (DateTime)lecteur["DerniereConnexion"];
        return employe;
    }

    public override List<Employe> Lister(string recherche)
    {
        using (SqlConnection connexion = BaseDeDonnees.OuvrirConnexion())
        {
            string sql = "SELECT * FROM Employe WHERE Nom LIKE @R OR Prenom LIKE @R OR Identifiant LIKE @R ORDER BY Nom";
            SqlCommand commande = new SqlCommand(sql, connexion);
            commande.Parameters.AddWithValue("@R", Motif(recherche));
            return LireListe(commande);
        }
    }

    public override Employe? Trouver(int id)
    {
        using (SqlConnection connexion = BaseDeDonnees.OuvrirConnexion())
        {
            SqlCommand commande = new SqlCommand("SELECT * FROM Employe WHERE Id = @Id", connexion);
            commande.Parameters.AddWithValue("@Id", id);
            return LireUn(commande);
        }
    }

    public Employe? TrouverParIdentifiant(string identifiant)
    {
        using (SqlConnection connexion = BaseDeDonnees.OuvrirConnexion())
        {
            SqlCommand commande = new SqlCommand("SELECT * FROM Employe WHERE Identifiant = @Identifiant", connexion);
            commande.Parameters.AddWithValue("@Identifiant", identifiant.Trim());
            return LireUn(commande);
        }
    }

    public override void Ajouter(Employe employe)
    {
        string sql = "INSERT INTO Employe (Prenom, Nom, Email, Telephone, Identifiant, MotDePasseHash, Role, Actif) " +
                     "OUTPUT INSERTED.Id VALUES (@Prenom, @Nom, @Email, @Telephone, @Identifiant, @Hash, @Role, @Actif)";
        using (SqlConnection connexion = BaseDeDonnees.OuvrirConnexion())
        {
            SqlCommand commande = new SqlCommand(sql, connexion);
            RemplirParametres(commande, employe);
            employe.Id = (int)commande.ExecuteScalar();
        }
    }

    public override void Modifier(Employe employe)
    {
        string sql = "UPDATE Employe SET Prenom = @Prenom, Nom = @Nom, Email = @Email, Telephone = @Telephone, " +
                     "Identifiant = @Identifiant, MotDePasseHash = @Hash, Role = @Role, Actif = @Actif WHERE Id = @Id";
        using (SqlConnection connexion = BaseDeDonnees.OuvrirConnexion())
        {
            SqlCommand commande = new SqlCommand(sql, connexion);
            RemplirParametres(commande, employe);
            commande.Parameters.AddWithValue("@Id", employe.Id);
            commande.ExecuteNonQuery();
        }
    }

    public void EnregistrerConnexion(int id)
    {
        using (SqlConnection connexion = BaseDeDonnees.OuvrirConnexion())
        {
            SqlCommand commande = new SqlCommand("UPDATE Employe SET DerniereConnexion = GETDATE() WHERE Id = @Id", connexion);
            commande.Parameters.AddWithValue("@Id", id);
            commande.ExecuteNonQuery();
        }
    }

    private static void RemplirParametres(SqlCommand commande, Employe employe)
    {
        commande.Parameters.AddWithValue("@Prenom", employe.Prenom.Trim());
        commande.Parameters.AddWithValue("@Nom", employe.Nom.Trim());
        commande.Parameters.AddWithValue("@Email", employe.Email.Trim());
        commande.Parameters.AddWithValue("@Telephone", employe.Telephone);
        commande.Parameters.AddWithValue("@Identifiant", employe.Identifiant.Trim());
        commande.Parameters.AddWithValue("@Hash", employe.MotDePasseHash);
        commande.Parameters.AddWithValue("@Role", employe.Role);
        commande.Parameters.AddWithValue("@Actif", employe.Actif);
    }
}
