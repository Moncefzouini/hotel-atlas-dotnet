using Hotel.Core.Services;

namespace Hotel.Core.Modeles;

public class TypeChambre : IValidable
{
    public int Id { get; set; }
    public string Nom { get; set; } = "";
    public string Description { get; set; } = "";
    public int Capacite { get; set; } = 2;
    public int Superficie { get; set; } = 20;
    public decimal PrixNuit { get; set; }
    public string Equipements { get; set; } = "";
    public string Image { get; set; } = "";

    public string? Valider()
    {
        if (string.IsNullOrWhiteSpace(Nom)) return "Le nom du type est obligatoire.";
        if (Capacite < 1 || Capacite > 10) return "La capacité doit être entre 1 et 10 personnes.";
        if (PrixNuit <= 0) return "Le prix par nuit doit être positif.";
        return null;
    }

    public override string ToString()
    {
        return Nom;
    }
}

public class Chambre : IValidable, IExportable
{
    public const string Disponible = "Disponible";
    public const string Maintenance = "Maintenance";
    public const string HorsService = "Hors service";
    public static readonly string[] Statuts = { Disponible, Maintenance, HorsService };

    public int Id { get; set; }
    public string Numero { get; set; } = "";
    public int Etage { get; set; } = 1;
    public int TypeChambreId { get; set; }
    public string Statut { get; set; } = Disponible;
    public string Notes { get; set; } = "";

    public string NomType { get; set; } = "";
    public int Capacite { get; set; }
    public decimal PrixNuit { get; set; }

    public string? Valider()
    {
        if (string.IsNullOrWhiteSpace(Numero)) return "Le numéro de chambre est obligatoire.";
        if (Etage < 0 || Etage > 20) return "L'étage doit être entre 0 et 20.";
        if (TypeChambreId == 0) return "Choisissez un type de chambre.";
        return null;
    }

    public override string ToString()
    {
        return "Chambre " + Numero + " — " + NomType + " — " + PrixNuit.ToString("N0") + " " + InfosHotel.Devise + " / nuit";
    }

    public string EnTeteCsv
    {
        get { return "Numéro;Étage;Type;Capacité;Prix par nuit;Statut;Notes"; }
    }

    public string LigneCsv()
    {
        return ExportCsv.Ligne(Numero, Etage, NomType, Capacite, PrixNuit, Statut, Notes);
    }
}
