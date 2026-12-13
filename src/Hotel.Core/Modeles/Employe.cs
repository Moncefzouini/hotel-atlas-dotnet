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

    public virtual bool PeutSupprimerPaiement
    {
        get { return false; }
    }

    public virtual bool PeutGererEmployes
    {
        get { return false; }
    }

    public override string Description()
    {
        return Role + " (" + Identifiant + ")";
    }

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
    public override string Role
    {
        get { return RoleReceptionniste; }
    }
}

public class Manager : Employe
{
    public override string Role
    {
        get { return RoleManager; }
    }

    public override bool PeutSupprimerPaiement
    {
        get { return true; }
    }
}

public sealed class Administrateur : Manager
{
    public override string Role
    {
        get { return RoleAdministrateur; }
    }

    public override bool PeutGererEmployes
    {
        get { return true; }
    }
}
