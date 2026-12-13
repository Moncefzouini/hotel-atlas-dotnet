using System.ComponentModel.DataAnnotations;

namespace Hotel.Web.Models;

public class RechercheModel
{
    [DataType(DataType.Date)]
    public DateTime DateArrivee { get; set; } = DateTime.Today.AddDays(1);

    [DataType(DataType.Date)]
    public DateTime DateDepart { get; set; } = DateTime.Today.AddDays(3);

    [Range(1, 10)]
    public int NbPersonnes { get; set; } = 2;
}

public class ConnexionModel
{
    [Required(ErrorMessage = "L'e-mail est obligatoire.")]
    [EmailAddress(ErrorMessage = "Adresse e-mail invalide.")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Le mot de passe est obligatoire.")]
    [DataType(DataType.Password)]
    public string MotDePasse { get; set; } = "";
}

public class InscriptionModel
{
    [Required(ErrorMessage = "Le prénom est obligatoire.")]
    public string Prenom { get; set; } = "";

    [Required(ErrorMessage = "Le nom est obligatoire.")]
    public string Nom { get; set; } = "";

    [Required(ErrorMessage = "L'e-mail est obligatoire.")]
    [EmailAddress(ErrorMessage = "Adresse e-mail invalide.")]
    public string Email { get; set; } = "";

    public string? Telephone { get; set; }
    public string? Ville { get; set; }

    [Required(ErrorMessage = "Le mot de passe est obligatoire.")]
    [MinLength(8, ErrorMessage = "Au moins 8 caractères.")]
    [DataType(DataType.Password)]
    public string MotDePasse { get; set; } = "";

    [Compare("MotDePasse", ErrorMessage = "Les deux mots de passe sont différents.")]
    [DataType(DataType.Password)]
    public string Confirmation { get; set; } = "";
}
