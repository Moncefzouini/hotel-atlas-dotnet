using Hotel.Core.Modeles;
using Microsoft.Data.SqlClient;

namespace Hotel.Core.Donnees;

public class ClientDepot : DepotBase<Client>
{
    protected override string NomTable
    {
        get { return "Client"; }
    }

    protected override Client Convertir(SqlDataReader lecteur)
    {
        Client client = new Client();
        client.Id = (int)lecteur["Id"];
        client.Prenom = (string)lecteur["Prenom"];
        client.Nom = (string)lecteur["Nom"];
        client.Email = (string)lecteur["Email"];
        client.Telephone = (string)lecteur["Telephone"];
        client.Ville = (string)lecteur["Ville"];
        client.Nationalite = (string)lecteur["Nationalite"];
        client.PieceIdentite = (string)lecteur["PieceIdentite"];
        client.MotDePasseHash = lecteur["MotDePasseHash"] as string;
        client.DateCreation = (DateTime)lecteur["DateCreation"];
        return client;
    }

    public override List<Client> Lister(string recherche)
    {
        using (SqlConnection connexion = BaseDeDonnees.OuvrirConnexion())
        {
            string sql = "SELECT * FROM Client WHERE Nom LIKE @R OR Prenom LIKE @R OR Email LIKE @R OR Ville LIKE @R ORDER BY Nom, Prenom";
            SqlCommand commande = new SqlCommand(sql, connexion);
            commande.Parameters.AddWithValue("@R", Motif(recherche));
            return LireListe(commande);
        }
    }

    public override Client? Trouver(int id)
    {
        using (SqlConnection connexion = BaseDeDonnees.OuvrirConnexion())
        {
            SqlCommand commande = new SqlCommand("SELECT * FROM Client WHERE Id = @Id", connexion);
            commande.Parameters.AddWithValue("@Id", id);
            return LireUn(commande);
        }
    }

    public Client? TrouverParEmail(string email)
    {
        using (SqlConnection connexion = BaseDeDonnees.OuvrirConnexion())
        {
            SqlCommand commande = new SqlCommand("SELECT * FROM Client WHERE Email = @Email", connexion);
            commande.Parameters.AddWithValue("@Email", email.Trim());
            return LireUn(commande);
        }
    }

    public void VerifierEmailLibre(Client client)
    {
        Client? existant = TrouverParEmail(client.Email);
        if (existant != null && existant.Id != client.Id)
            throw new RegleMetierException("Un client existe déjà avec l'e-mail " + client.Email + ".");
    }

    public override void Ajouter(Client client)
    {
        VerifierEmailLibre(client);
        string sql = "INSERT INTO Client (Prenom, Nom, Email, Telephone, Ville, Nationalite, PieceIdentite, MotDePasseHash) " +
                     "OUTPUT INSERTED.Id VALUES (@Prenom, @Nom, @Email, @Telephone, @Ville, @Nationalite, @Piece, @Hash)";
        using (SqlConnection connexion = BaseDeDonnees.OuvrirConnexion())
        {
            SqlCommand commande = new SqlCommand(sql, connexion);
            RemplirParametres(commande, client);
            client.Id = (int)commande.ExecuteScalar();
        }
    }

    public override void Modifier(Client client)
    {
        VerifierEmailLibre(client);
        string sql = "UPDATE Client SET Prenom = @Prenom, Nom = @Nom, Email = @Email, Telephone = @Telephone, Ville = @Ville, " +
                     "Nationalite = @Nationalite, PieceIdentite = @Piece, MotDePasseHash = @Hash WHERE Id = @Id";
        using (SqlConnection connexion = BaseDeDonnees.OuvrirConnexion())
        {
            SqlCommand commande = new SqlCommand(sql, connexion);
            RemplirParametres(commande, client);
            commande.Parameters.AddWithValue("@Id", client.Id);
            commande.ExecuteNonQuery();
        }
    }

    public override void Supprimer(int id)
    {
        if (new ReservationDepot().CompterPourClient(id) > 0)
            throw new RegleMetierException("Ce client a des réservations : suppression impossible.");
        base.Supprimer(id);
    }

    private static void RemplirParametres(SqlCommand commande, Client client)
    {
        commande.Parameters.AddWithValue("@Prenom", client.Prenom.Trim());
        commande.Parameters.AddWithValue("@Nom", client.Nom.Trim());
        commande.Parameters.AddWithValue("@Email", client.Email.Trim());
        commande.Parameters.AddWithValue("@Telephone", client.Telephone);
        commande.Parameters.AddWithValue("@Ville", client.Ville);
        commande.Parameters.AddWithValue("@Nationalite", client.Nationalite);
        commande.Parameters.AddWithValue("@Piece", client.PieceIdentite);
        commande.Parameters.AddWithValue("@Hash", (object?)client.MotDePasseHash ?? DBNull.Value);
    }
}
