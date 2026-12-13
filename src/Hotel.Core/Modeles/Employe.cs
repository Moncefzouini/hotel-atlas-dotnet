namespace Hotel.Core.Modeles;

public abstract class Employe : Personne, IValidable
{
    public const string RoleReceptionniste = "Réceptionniste";
    public const string RoleManager = "Manager";
    public const string RoleAdministrateur = "Administrateur";
    public static readonly string[] Roles = { RoleReceptionniste, RoleManager, RoleAdministrateur };

    public string Identifiant { get; set; } = "";
    public string MotDePasseHash { get; set; } = "";
    public bool Actif { get; set; } = true;
    public DateTime? DerniereConnexion { get; set; }

    public abstract string Role { get; }

    public virtual bool PeutSupprimerPaiement => false;

    public virtual bool PeutGererEmployes => false;

    public override string Description() => Role + " (" + Identifiant + ")";

    public string? Valider()
    {
        if (string.IsNullOrWhiteSpace(Identifiant)) return "L'identifiant est obligatoire.";
        return ValiderIdentite();
    }

    public static Employe Creer(string role)
    {
        if (role == RoleAdministrateur) return new Administrateur();
        if (role == RoleManager) return new Manager();
        return new Receptionniste();
    }
}

public class Receptionniste : Employe
{
    public override string Role => RoleReceptionniste;
}

public class Manager : Employe
{
    public override string Role => RoleManager;

    public override bool PeutSupprimerPaiement => true;
}

public sealed class Administrateur : Manager
{
    public override string Role => RoleAdministrateur;

    public override bool PeutGererEmployes => true;
}
