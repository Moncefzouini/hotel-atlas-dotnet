using Hotel.Core.Modeles;
using Microsoft.Data.SqlClient;

namespace Hotel.Core.Donnees;

public class TypeChambreDepot : DepotBase<TypeChambre>
{
    protected override string NomTable
    {
        get { return "TypeChambre"; }
    }

    protected override TypeChambre Convertir(SqlDataReader lecteur)
    {
        TypeChambre type = new TypeChambre();
        type.Id = (int)lecteur["Id"];
        type.Nom = (string)lecteur["Nom"];
        type.Description = (string)lecteur["Description"];
        type.Capacite = (int)lecteur["Capacite"];
        type.Superficie = (int)lecteur["Superficie"];
        type.PrixNuit = (decimal)lecteur["PrixNuit"];
        type.Equipements = (string)lecteur["Equipements"];
        type.Image = (string)lecteur["Image"];
        return type;
    }

    public override List<TypeChambre> Lister(string recherche)
    {
        using (SqlConnection connexion = BaseDeDonnees.OuvrirConnexion())
        {
            SqlCommand commande = new SqlCommand("SELECT * FROM TypeChambre WHERE Nom LIKE @R ORDER BY PrixNuit", connexion);
            commande.Parameters.AddWithValue("@R", Motif(recherche));
            return LireListe(commande);
        }
    }

    public override TypeChambre? Trouver(int id)
    {
        using (SqlConnection connexion = BaseDeDonnees.OuvrirConnexion())
        {
            SqlCommand commande = new SqlCommand("SELECT * FROM TypeChambre WHERE Id = @Id", connexion);
            commande.Parameters.AddWithValue("@Id", id);
            return LireUn(commande);
        }
    }

    public override void Ajouter(TypeChambre type)
    {
        string sql = "INSERT INTO TypeChambre (Nom, Description, Capacite, Superficie, PrixNuit, Equipements, Image) " +
                     "OUTPUT INSERTED.Id VALUES (@Nom, @Description, @Capacite, @Superficie, @Prix, @Equipements, @Image)";
        using (SqlConnection connexion = BaseDeDonnees.OuvrirConnexion())
        {
            SqlCommand commande = new SqlCommand(sql, connexion);
            RemplirParametres(commande, type);
            type.Id = (int)commande.ExecuteScalar();
        }
    }

    public override void Modifier(TypeChambre type)
    {
        string sql = "UPDATE TypeChambre SET Nom = @Nom, Description = @Description, Capacite = @Capacite, " +
                     "Superficie = @Superficie, PrixNuit = @Prix, Equipements = @Equipements, Image = @Image WHERE Id = @Id";
        using (SqlConnection connexion = BaseDeDonnees.OuvrirConnexion())
        {
            SqlCommand commande = new SqlCommand(sql, connexion);
            RemplirParametres(commande, type);
            commande.Parameters.AddWithValue("@Id", type.Id);
            commande.ExecuteNonQuery();
        }
    }

    public override void Supprimer(int id)
    {
        using (SqlConnection connexion = BaseDeDonnees.OuvrirConnexion())
        {
            SqlCommand compter = new SqlCommand("SELECT COUNT(*) FROM Chambre WHERE TypeChambreId = @Id", connexion);
            compter.Parameters.AddWithValue("@Id", id);
            if ((int)compter.ExecuteScalar() > 0)
                throw new RegleMetierException("Des chambres utilisent ce type : suppression impossible.");
        }
        base.Supprimer(id);
    }

    private static void RemplirParametres(SqlCommand commande, TypeChambre type)
    {
        commande.Parameters.AddWithValue("@Nom", type.Nom.Trim());
        commande.Parameters.AddWithValue("@Description", type.Description);
        commande.Parameters.AddWithValue("@Capacite", type.Capacite);
        commande.Parameters.AddWithValue("@Superficie", type.Superficie);
        commande.Parameters.AddWithValue("@Prix", type.PrixNuit);
        commande.Parameters.AddWithValue("@Equipements", type.Equipements);
        commande.Parameters.AddWithValue("@Image", type.Image);
    }
}

public class ChambreDepot : DepotBase<Chambre>
{
    private const string Select =
        "SELECT c.*, t.Nom AS NomType, t.Capacite, t.PrixNuit FROM Chambre c JOIN TypeChambre t ON t.Id = c.TypeChambreId ";

    protected override string NomTable
    {
        get { return "Chambre"; }
    }

    protected override Chambre Convertir(SqlDataReader lecteur)
    {
        Chambre chambre = new Chambre();
        chambre.Id = (int)lecteur["Id"];
        chambre.Numero = (string)lecteur["Numero"];
        chambre.Etage = (int)lecteur["Etage"];
        chambre.TypeChambreId = (int)lecteur["TypeChambreId"];
        chambre.Statut = (string)lecteur["Statut"];
        chambre.Notes = (string)lecteur["Notes"];
        chambre.NomType = (string)lecteur["NomType"];
        chambre.Capacite = (int)lecteur["Capacite"];
        chambre.PrixNuit = (decimal)lecteur["PrixNuit"];
        return chambre;
    }

    public override List<Chambre> Lister(string recherche)
    {
        using (SqlConnection connexion = BaseDeDonnees.OuvrirConnexion())
        {
            SqlCommand commande = new SqlCommand(Select + "WHERE c.Numero LIKE @R OR t.Nom LIKE @R OR c.Statut LIKE @R ORDER BY c.Numero", connexion);
            commande.Parameters.AddWithValue("@R", Motif(recherche));
            return LireListe(commande);
        }
    }

    public override Chambre? Trouver(int id)
    {
        using (SqlConnection connexion = BaseDeDonnees.OuvrirConnexion())
        {
            SqlCommand commande = new SqlCommand(Select + "WHERE c.Id = @Id", connexion);
            commande.Parameters.AddWithValue("@Id", id);
            return LireUn(commande);
        }
    }

    public List<Chambre> ListerLibres(DateTime arrivee, DateTime depart, int nbPersonnes)
    {
        string sql = Select +
            "WHERE c.Statut = 'Disponible' AND t.Capacite >= @Nb AND NOT EXISTS (" +
            "  SELECT 1 FROM Reservation r WHERE r.ChambreId = c.Id AND r.Statut NOT IN (N'Annulée', N'Terminée')" +
            "  AND r.DateArrivee < @Depart AND r.DateDepart > @Arrivee) " +
            "ORDER BY t.PrixNuit, c.Numero";
        using (SqlConnection connexion = BaseDeDonnees.OuvrirConnexion())
        {
            SqlCommand commande = new SqlCommand(sql, connexion);
            commande.Parameters.AddWithValue("@Nb", nbPersonnes);
            commande.Parameters.AddWithValue("@Arrivee", arrivee.Date);
            commande.Parameters.AddWithValue("@Depart", depart.Date);
            return LireListe(commande);
        }
    }

    public override void Ajouter(Chambre chambre)
    {
        string sql = "INSERT INTO Chambre (Numero, Etage, TypeChambreId, Statut, Notes) OUTPUT INSERTED.Id " +
                     "VALUES (@Numero, @Etage, @TypeId, @Statut, @Notes)";
        using (SqlConnection connexion = BaseDeDonnees.OuvrirConnexion())
        {
            SqlCommand commande = new SqlCommand(sql, connexion);
            RemplirParametres(commande, chambre);
            chambre.Id = (int)commande.ExecuteScalar();
        }
    }

    public override void Modifier(Chambre chambre)
    {
        string sql = "UPDATE Chambre SET Numero = @Numero, Etage = @Etage, TypeChambreId = @TypeId, Statut = @Statut, Notes = @Notes WHERE Id = @Id";
        using (SqlConnection connexion = BaseDeDonnees.OuvrirConnexion())
        {
            SqlCommand commande = new SqlCommand(sql, connexion);
            RemplirParametres(commande, chambre);
            commande.Parameters.AddWithValue("@Id", chambre.Id);
            commande.ExecuteNonQuery();
        }
    }

    public override void Supprimer(int id)
    {
        using (SqlConnection connexion = BaseDeDonnees.OuvrirConnexion())
        {
            SqlCommand compter = new SqlCommand("SELECT COUNT(*) FROM Reservation WHERE ChambreId = @Id", connexion);
            compter.Parameters.AddWithValue("@Id", id);
            if ((int)compter.ExecuteScalar() > 0)
                throw new RegleMetierException("Cette chambre a des réservations : mettez-la plutôt « Hors service ».");
        }
        base.Supprimer(id);
    }

    private static void RemplirParametres(SqlCommand commande, Chambre chambre)
    {
        commande.Parameters.AddWithValue("@Numero", chambre.Numero.Trim());
        commande.Parameters.AddWithValue("@Etage", chambre.Etage);
        commande.Parameters.AddWithValue("@TypeId", chambre.TypeChambreId);
        commande.Parameters.AddWithValue("@Statut", chambre.Statut);
        commande.Parameters.AddWithValue("@Notes", chambre.Notes);
    }
}
