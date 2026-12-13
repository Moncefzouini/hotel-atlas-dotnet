using Hotel.Core.Services;

namespace Hotel.Core.Modeles;

public class Client : Personne, IValidable, IExportable
{
    public string Ville { get; set; } = "";
    public string Nationalite { get; set; } = "";
    public string PieceIdentite { get; set; } = "";
    public string? MotDePasseHash { get; set; }
    public DateTime DateCreation { get; set; } = DateTime.Now;

    public Client()
    {
    }

    public Client(string prenom, string nom, string email, string ville) : base(prenom, nom, email)
    {
        Ville = ville;
    }

    public bool ACompteEnLigne
    {
        get { return MotDePasseHash != null; }
    }

    public override string Description()
    {
        return "Client de " + (Ville == "" ? "ville inconnue" : Ville);
    }

    public string? Valider()
    {
        return ValiderIdentite();
    }

    public string EnTeteCsv
    {
        get { return "Prénom;Nom;E-mail;Téléphone;Ville;Nationalité;Pièce d'identité;Compte en ligne"; }
    }

    public string LigneCsv()
    {
        return ExportCsv.Ligne(Prenom, Nom, Email, Telephone, Ville, Nationalite, PieceIdentite, ACompteEnLigne ? "Oui" : "Non");
    }
}
