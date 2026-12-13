using Hotel.Core.Modeles;
using Microsoft.Data.SqlClient;

namespace Hotel.Core.Donnees;

public class ReservationDepot : DepotBase<Reservation>
{
    private const string Select =
        "SELECT r.*, cl.Prenom + ' ' + cl.Nom AS NomClient, cl.Email AS EmailClient, ch.Numero AS NumeroChambre, t.Nom AS NomType, " +
        "(SELECT ISNULL(SUM(p.Montant), 0) FROM Paiement p WHERE p.ReservationId = r.Id) AS MontantPaye " +
        "FROM Reservation r JOIN Client cl ON cl.Id = r.ClientId JOIN Chambre ch ON ch.Id = r.ChambreId " +
        "JOIN TypeChambre t ON t.Id = ch.TypeChambreId ";

    protected override string NomTable
    {
        get { return "Reservation"; }
    }

    protected override Reservation Convertir(SqlDataReader lecteur)
    {
        Reservation reservation = new Reservation();
        reservation.Id = (int)lecteur["Id"];
        reservation.Reference = (string)lecteur["Reference"];
        reservation.ClientId = (int)lecteur["ClientId"];
        reservation.ChambreId = (int)lecteur["ChambreId"];
        reservation.DateArrivee = (DateTime)lecteur["DateArrivee"];
        reservation.DateDepart = (DateTime)lecteur["DateDepart"];
        reservation.NbPersonnes = (int)lecteur["NbPersonnes"];
        reservation.Montant = (decimal)lecteur["Montant"];
        reservation.Statut = (string)lecteur["Statut"];
        reservation.Origine = (string)lecteur["Origine"];
        reservation.Notes = (string)lecteur["Notes"];
        reservation.DateCreation = (DateTime)lecteur["DateCreation"];
        reservation.NomClient = (string)lecteur["NomClient"];
        reservation.EmailClient = (string)lecteur["EmailClient"];
        reservation.NumeroChambre = (string)lecteur["NumeroChambre"];
        reservation.NomType = (string)lecteur["NomType"];
        reservation.MontantPaye = (decimal)lecteur["MontantPaye"];
        return reservation;
    }

    public override List<Reservation> Lister(string recherche)
    {
        return Lister(recherche, "");
    }

    public List<Reservation> Lister(string recherche, string statut)
    {
        string sql = Select + "WHERE (r.Reference LIKE @R OR cl.Nom LIKE @R OR cl.Prenom LIKE @R OR ch.Numero LIKE @R) " +
                     "AND (@Statut = '' OR r.Statut = @Statut) ORDER BY r.DateArrivee DESC";
        using (SqlConnection connexion = BaseDeDonnees.OuvrirConnexion())
        {
            SqlCommand commande = new SqlCommand(sql, connexion);
            commande.Parameters.AddWithValue("@R", Motif(recherche));
            commande.Parameters.AddWithValue("@Statut", statut);
            return LireListe(commande);
        }
    }

    public List<Reservation> ListerPourClient(int clientId)
    {
        using (SqlConnection connexion = BaseDeDonnees.OuvrirConnexion())
        {
            SqlCommand commande = new SqlCommand(Select + "WHERE r.ClientId = @ClientId ORDER BY r.DateArrivee DESC", connexion);
            commande.Parameters.AddWithValue("@ClientId", clientId);
            return LireListe(commande);
        }
    }

    public override Reservation? Trouver(int id)
    {
        using (SqlConnection connexion = BaseDeDonnees.OuvrirConnexion())
        {
            SqlCommand commande = new SqlCommand(Select + "WHERE r.Id = @Id", connexion);
            commande.Parameters.AddWithValue("@Id", id);
            return LireUn(commande);
        }
    }

    public int CompterPourClient(int clientId)
    {
        using (SqlConnection connexion = BaseDeDonnees.OuvrirConnexion())
        {
            SqlCommand commande = new SqlCommand("SELECT COUNT(*) FROM Reservation WHERE ClientId = @ClientId", connexion);
            commande.Parameters.AddWithValue("@ClientId", clientId);
            return (int)commande.ExecuteScalar();
        }
    }

    public override void Ajouter(Reservation reservation)
    {
        string sql = "INSERT INTO Reservation (Reference, ClientId, ChambreId, DateArrivee, DateDepart, NbPersonnes, Montant, Statut, Origine, Notes, DateCreation) " +
                     "OUTPUT INSERTED.Id VALUES (@Reference, @ClientId, @ChambreId, @Arrivee, @Depart, @Nb, @Montant, @Statut, @Origine, @Notes, @Creation)";
        using (SqlConnection connexion = BaseDeDonnees.OuvrirConnexion())
        {
            SqlCommand commande = new SqlCommand(sql, connexion);
            commande.Parameters.AddWithValue("@Reference", reservation.Reference);
            commande.Parameters.AddWithValue("@ClientId", reservation.ClientId);
            commande.Parameters.AddWithValue("@ChambreId", reservation.ChambreId);
            commande.Parameters.AddWithValue("@Arrivee", reservation.DateArrivee.Date);
            commande.Parameters.AddWithValue("@Depart", reservation.DateDepart.Date);
            commande.Parameters.AddWithValue("@Nb", reservation.NbPersonnes);
            commande.Parameters.AddWithValue("@Montant", reservation.Montant);
            commande.Parameters.AddWithValue("@Statut", reservation.Statut);
            commande.Parameters.AddWithValue("@Origine", reservation.Origine);
            commande.Parameters.AddWithValue("@Notes", reservation.Notes);
            commande.Parameters.AddWithValue("@Creation", reservation.DateCreation);
            reservation.Id = (int)commande.ExecuteScalar();
        }
    }

    public override void Modifier(Reservation reservation)
    {
        using (SqlConnection connexion = BaseDeDonnees.OuvrirConnexion())
        {
            SqlCommand commande = new SqlCommand("UPDATE Reservation SET Statut = @Statut, Notes = @Notes WHERE Id = @Id", connexion);
            commande.Parameters.AddWithValue("@Statut", reservation.Statut);
            commande.Parameters.AddWithValue("@Notes", reservation.Notes);
            commande.Parameters.AddWithValue("@Id", reservation.Id);
            commande.ExecuteNonQuery();
        }
    }
}

public class PaiementDepot : DepotBase<Paiement>
{
    private const string Select =
        "SELECT p.*, r.Reference AS ReferenceReservation, cl.Prenom + ' ' + cl.Nom AS NomClient " +
        "FROM Paiement p JOIN Reservation r ON r.Id = p.ReservationId JOIN Client cl ON cl.Id = r.ClientId ";

    protected override string NomTable
    {
        get { return "Paiement"; }
    }

    protected override Paiement Convertir(SqlDataReader lecteur)
    {
        Paiement paiement = new Paiement();
        paiement.Id = (int)lecteur["Id"];
        paiement.ReservationId = (int)lecteur["ReservationId"];
        paiement.Montant = (decimal)lecteur["Montant"];
        paiement.Mode = (string)lecteur["Mode"];
        paiement.DatePaiement = (DateTime)lecteur["DatePaiement"];
        paiement.Notes = (string)lecteur["Notes"];
        paiement.ReferenceReservation = (string)lecteur["ReferenceReservation"];
        paiement.NomClient = (string)lecteur["NomClient"];
        return paiement;
    }

    public override List<Paiement> Lister(string recherche)
    {
        using (SqlConnection connexion = BaseDeDonnees.OuvrirConnexion())
        {
            SqlCommand commande = new SqlCommand(Select + "WHERE r.Reference LIKE @R OR cl.Nom LIKE @R OR p.Mode LIKE @R ORDER BY p.DatePaiement DESC", connexion);
            commande.Parameters.AddWithValue("@R", Motif(recherche));
            return LireListe(commande);
        }
    }

    public override Paiement? Trouver(int id)
    {
        using (SqlConnection connexion = BaseDeDonnees.OuvrirConnexion())
        {
            SqlCommand commande = new SqlCommand(Select + "WHERE p.Id = @Id", connexion);
            commande.Parameters.AddWithValue("@Id", id);
            return LireUn(commande);
        }
    }

    public override void Ajouter(Paiement paiement)
    {
        string sql = "INSERT INTO Paiement (ReservationId, Montant, Mode, DatePaiement, Notes) OUTPUT INSERTED.Id " +
                     "VALUES (@ReservationId, @Montant, @Mode, @Date, @Notes)";
        using (SqlConnection connexion = BaseDeDonnees.OuvrirConnexion())
        {
            SqlCommand commande = new SqlCommand(sql, connexion);
            commande.Parameters.AddWithValue("@ReservationId", paiement.ReservationId);
            commande.Parameters.AddWithValue("@Montant", paiement.Montant);
            commande.Parameters.AddWithValue("@Mode", paiement.Mode);
            commande.Parameters.AddWithValue("@Date", paiement.DatePaiement);
            commande.Parameters.AddWithValue("@Notes", paiement.Notes);
            paiement.Id = (int)commande.ExecuteScalar();
        }
    }

    public override void Modifier(Paiement paiement)
    {
        throw new RegleMetierException("Un paiement ne se modifie pas : supprimez-le puis encaissez à nouveau.");
    }
}
