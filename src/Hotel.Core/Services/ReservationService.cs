using Hotel.Core.Donnees;
using Hotel.Core.Modeles;

namespace Hotel.Core.Services;

public class ReservationService
{
    private readonly ReservationDepot reservations = new ReservationDepot();
    private readonly ChambreDepot chambres = new ChambreDepot();
    private readonly PaiementDepot paiements = new PaiementDepot();

    public static decimal CalculerMontant(decimal prixNuit, DateTime arrivee, DateTime depart)
    {
        int nuits = (depart.Date - arrivee.Date).Days;
        if (nuits <= 0) throw new RegleMetierException("La date de départ doit être après la date d'arrivée.");
        return prixNuit * nuits;
    }

    public static void VerifierDates(DateTime arrivee, DateTime depart)
    {
        if (arrivee.Date < DateTime.Today) throw new RegleMetierException("La date d'arrivée est déjà passée.");
        if (depart.Date <= arrivee.Date) throw new RegleMetierException("La date de départ doit être après la date d'arrivée.");
        if ((depart.Date - arrivee.Date).Days > 30) throw new RegleMetierException("Un séjour ne peut pas dépasser 30 nuits.");
    }

    public static string NouvelleReference()
    {
        const string lettres = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        string code = "";
        for (int i = 0; i < 5; i++)
        {
            code += lettres[Random.Shared.Next(lettres.Length)];
        }
        return "RES-" + DateTime.Now.ToString("yyMMdd") + "-" + code;
    }

    public static bool TransitionAutorisee(string actuel, string nouveau)
    {
        if (actuel == Reservation.EnAttente) return nouveau == Reservation.Confirmee || nouveau == Reservation.Annulee;
        if (actuel == Reservation.Confirmee) return nouveau == Reservation.EnSejour || nouveau == Reservation.Annulee;
        if (actuel == Reservation.EnSejour) return nouveau == Reservation.Terminee;
        return false;
    }

    public List<Chambre> ChambresLibres(DateTime arrivee, DateTime depart, int nbPersonnes)
    {
        VerifierDates(arrivee, depart);
        return chambres.ListerLibres(arrivee, depart, nbPersonnes);
    }

    public Chambre? ChambreLibreDuType(int typeChambreId, DateTime arrivee, DateTime depart, int nbPersonnes)
    {
        foreach (Chambre chambre in ChambresLibres(arrivee, depart, nbPersonnes))
        {
            if (chambre.TypeChambreId == typeChambreId) return chambre;
        }
        return null;
    }

    public Reservation Creer(int clientId, int chambreId, DateTime arrivee, DateTime depart, int nbPersonnes, string origine, string notes)
    {
        VerifierDates(arrivee, depart);
        Chambre chambre = chambres.Trouver(chambreId) ?? throw new RegleMetierException("Chambre introuvable.");
        if (nbPersonnes < 1 || nbPersonnes > chambre.Capacite)
            throw new RegleMetierException("Cette chambre accueille au maximum " + chambre.Capacite + " personne(s).");

        bool libre = false;
        foreach (Chambre c in chambres.ListerLibres(arrivee, depart, nbPersonnes))
        {
            if (c.Id == chambreId) libre = true;
        }
        if (!libre) throw new RegleMetierException("La chambre " + chambre.Numero + " n'est pas libre à ces dates.");

        Reservation reservation = new Reservation();
        reservation.Reference = NouvelleReference();
        reservation.ClientId = clientId;
        reservation.ChambreId = chambreId;
        reservation.DateArrivee = arrivee.Date;
        reservation.DateDepart = depart.Date;
        reservation.NbPersonnes = nbPersonnes;
        reservation.Montant = CalculerMontant(chambre.PrixNuit, arrivee, depart);
        reservation.Statut = Reservation.EnAttente;
        reservation.Origine = origine;
        reservation.Notes = notes;
        reservations.Ajouter(reservation);
        return reservations.Trouver(reservation.Id)!;
    }

    public Reservation ChangerStatut(int reservationId, string nouveau)
    {
        Reservation reservation = reservations.Trouver(reservationId) ?? throw new RegleMetierException("Réservation introuvable.");
        if (!TransitionAutorisee(reservation.Statut, nouveau))
            throw new RegleMetierException("Impossible de passer de « " + reservation.Statut + " » à « " + nouveau + " ».");
        if (nouveau == Reservation.Terminee && reservation.Reste > 0)
            throw new RegleMetierException("Départ impossible : il reste " + reservation.Reste.ToString("N2") + " " + InfosHotel.Devise + " à payer.");

        reservation.Statut = nouveau;
        reservations.Modifier(reservation);
        return reservation;
    }

    public Paiement AjouterPaiement(int reservationId, decimal montant, string mode, string notes)
    {
        Reservation reservation = reservations.Trouver(reservationId) ?? throw new RegleMetierException("Réservation introuvable.");
        if (reservation.Statut == Reservation.Annulee) throw new RegleMetierException("Cette réservation est annulée.");
        if (montant <= 0) throw new RegleMetierException("Le montant doit être positif.");
        if (montant > reservation.Reste)
            throw new RegleMetierException("Le montant dépasse le reste à payer (" + reservation.Reste.ToString("N2") + ").");

        Paiement paiement = new Paiement();
        paiement.ReservationId = reservationId;
        paiement.Montant = montant;
        paiement.Mode = mode;
        paiement.Notes = notes;
        paiements.Ajouter(paiement);
        return paiement;
    }
}
