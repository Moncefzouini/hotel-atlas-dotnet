namespace Hotel.Core.Modeles;

public abstract class Personne
{
    public int Id { get; set; }
    public string Prenom { get; set; } = "";
    public string Nom { get; set; } = "";
    public string Email { get; set; } = "";
    public string Telephone { get; set; } = "";

    protected Personne()
    {
    }

    protected Personne(string prenom, string nom, string email)
    {
        Prenom = prenom;
        Nom = nom;
        Email = email;
    }

    public string NomComplet
    {
        get { return Prenom + " " + Nom; }
    }

    public abstract string Description();

    public override string ToString()
    {
        return NomComplet;
    }

    protected string? ValiderIdentite()
    {
        if (string.IsNullOrWhiteSpace(Prenom)) return "Le prénom est obligatoire.";
        if (string.IsNullOrWhiteSpace(Nom)) return "Le nom est obligatoire.";
        if (string.IsNullOrWhiteSpace(Email) || !Email.Contains('@')) return "L'adresse e-mail n'est pas valide.";
        return null;
    }
}
