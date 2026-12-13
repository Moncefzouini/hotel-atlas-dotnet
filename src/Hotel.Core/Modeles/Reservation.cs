using Hotel.Core.Services;

namespace Hotel.Core.Modeles;

public class Reservation : IExportable
{
    public const string EnAttente = "En attente";
    public const string Confirmee = "Confirmée";
    public const string EnSejour = "En séjour";
    public const string Terminee = "Terminée";
    public const string Annulee = "Annulée";
    public static readonly string[] Statuts = { EnAttente, Confirmee, EnSejour, Terminee, Annulee };

    public const string Guichet = "Guichet";
    public const string EnLigne = "En ligne";

    public int Id { get; set; }
    public string Reference { get; set; } = "";
    public int ClientId { get; set; }
    public int ChambreId { get; set; }
    public DateTime DateArrivee { get; set; } = DateTime.Today;
    public DateTime DateDepart { get; set; } = DateTime.Today.AddDays(1);
    public int NbPersonnes { get; set; } = 1;
    public decimal Montant { get; set; }
    public string Statut { get; set; } = EnAttente;
    public string Origine { get; set; } = Guichet;
    public string Notes { get; set; } = "";
    public DateTime DateCreation { get; set; } = DateTime.Now;

    public string NomClient { get; set; } = "";
    public string EmailClient { get; set; } = "";
    public string NumeroChambre { get; set; } = "";
    public string NomType { get; set; } = "";
    public decimal MontantPaye { get; set; }

    public int Nuits
    {
        get { return (DateDepart.Date - DateArrivee.Date).Days; }
    }

    public decimal Reste
    {
        get { return Montant - MontantPaye; }
    }

    public bool EstActive
    {
        get { return Statut != Annulee && Statut != Terminee; }
    }

    public override string ToString()
    {
        return Reference + " — " + NomClient + " — reste " + Reste.ToString("N2") + " " + InfosHotel.Devise;
    }

    public string EnTeteCsv
    {
        get { return "Référence;Client;Chambre;Type;Arrivée;Départ;Nuits;Personnes;Montant;Payé;Reste;Statut;Origine"; }
    }

    public string LigneCsv()
    {
        return ExportCsv.Ligne(Reference, NomClient, NumeroChambre, NomType, DateArrivee.ToString("dd/MM/yyyy"),
            DateDepart.ToString("dd/MM/yyyy"), Nuits, NbPersonnes, Montant, MontantPaye, Reste, Statut, Origine);
    }
}

public class Paiement : IExportable
{
    public static readonly string[] Modes = { "Espèces", "Carte bancaire", "Virement", "Chèque" };

    public int Id { get; set; }
    public int ReservationId { get; set; }
    public decimal Montant { get; set; }
    public string Mode { get; set; } = "Espèces";
    public DateTime DatePaiement { get; set; } = DateTime.Now;
    public string Notes { get; set; } = "";

    public string ReferenceReservation { get; set; } = "";
    public string NomClient { get; set; } = "";

    public string EnTeteCsv
    {
        get { return "Date;Réservation;Client;Montant;Mode;Notes"; }
    }

    public string LigneCsv()
    {
        return ExportCsv.Ligne(DatePaiement.ToString("dd/MM/yyyy HH:mm"), ReferenceReservation, NomClient, Montant, Mode, Notes);
    }
}
