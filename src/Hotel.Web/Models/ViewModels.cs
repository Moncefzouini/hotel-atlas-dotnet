// ============================================================================================
//  Fichier      : Hotel.Web/Models/ViewModels.cs
//  Responsable  : Othmane
//  Rôle         : Les modèles des formulaires du site, avec leurs règles de validation.
//  À retenir    : [Required], [EmailAddress]... sont vérifiés côté client et côté serveur.
// ============================================================================================
using System.ComponentModel.DataAnnotations;
using Hotel.Core.Common;
using Hotel.Core.Entities;
using Hotel.Core.Services;

namespace Hotel.Web.Models;

public class RegisterViewModel
{
    [Required(ErrorMessage = "Le prénom est obligatoire"), MaxLength(60), Display(Name = "Prénom")]
    public string FirstName { get; set; } = "";
    [Required(ErrorMessage = "Le nom est obligatoire"), MaxLength(60), Display(Name = "Nom")]
    public string LastName { get; set; } = "";
    [Required(ErrorMessage = "L'e-mail est obligatoire"), EmailAddress(ErrorMessage = "E-mail invalide"), Display(Name = "E-mail")]
    public string Email { get; set; } = "";
    [Phone, Display(Name = "Téléphone")] public string? Phone { get; set; }
    [Display(Name = "Ville")] public string? City { get; set; }
    [Display(Name = "Nationalité")] public string? Nationality { get; set; }
    [Display(Name = "CIN / Passeport")] public string? IdDocument { get; set; }
    [Required(ErrorMessage = "Le mot de passe est obligatoire"), DataType(DataType.Password), Display(Name = "Mot de passe")]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).{8,}$",
        ErrorMessage = "8 caractères minimum avec une majuscule, une minuscule et un chiffre")]
    public string Password { get; set; } = "";
    [Required, DataType(DataType.Password), Compare(nameof(Password), ErrorMessage = "Les mots de passe ne correspondent pas"),
     Display(Name = "Confirmation")]
    public string ConfirmPassword { get; set; } = "";
}

public class LoginViewModel
{
    [Required(ErrorMessage = "L'e-mail est obligatoire"), EmailAddress, Display(Name = "E-mail")]
    public string Email { get; set; } = "";
    [Required(ErrorMessage = "Le mot de passe est obligatoire"), DataType(DataType.Password), Display(Name = "Mot de passe")]
    public string Password { get; set; } = "";
    [Display(Name = "Se souvenir de moi")] public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}

public class ProfileViewModel
{
    [Required, MaxLength(60), Display(Name = "Prénom")] public string FirstName { get; set; } = "";
    [Required, MaxLength(60), Display(Name = "Nom")] public string LastName { get; set; } = "";
    [Display(Name = "E-mail")] public string Email { get; set; } = "";
    [Phone, Display(Name = "Téléphone")] public string? Phone { get; set; }
    [Display(Name = "Adresse")] public string? Address { get; set; }
    [Display(Name = "Ville")] public string? City { get; set; }
    [Display(Name = "Nationalité")] public string? Nationality { get; set; }
    [Display(Name = "CIN / Passeport")] public string? IdDocument { get; set; }
}

public class RoomSearchViewModel
{
    [DataType(DataType.Date)] public DateTime? CheckIn { get; set; }
    [DataType(DataType.Date)] public DateTime? CheckOut { get; set; }
    [Range(1, 10)] public int Guests { get; set; } = 2;
    public string? Q { get; set; }
    public decimal? MaxPrice { get; set; }
    public string Sort { get; set; } = "price";
    public int Page { get; set; } = 1;
    public bool HasDates => CheckIn.HasValue && CheckOut.HasValue;
    public string? Error { get; set; }
    public PagedResult<RoomTypeOffer> Results { get; set; } = new();
}

public class BookViewModel
{
    public int RoomTypeId { get; set; }
    [Required, DataType(DataType.Date), Display(Name = "Arrivée")] public DateTime CheckIn { get; set; }
    [Required, DataType(DataType.Date), Display(Name = "Départ")] public DateTime CheckOut { get; set; }
    [Range(1, 10), Display(Name = "Adultes")] public int Adults { get; set; } = 2;
    [Range(0, 10), Display(Name = "Enfants")] public int Children { get; set; }
    [MaxLength(500), Display(Name = "Demandes particulières")] public string? Notes { get; set; }
    [Display(Name = "Payer un acompte de 30 % maintenant")] public bool PayDeposit { get; set; }

    public RoomType? RoomType { get; set; }
    public IReadOnlyList<NightPrice> Nights { get; set; } = Array.Empty<NightPrice>();
    public int AvailableRooms { get; set; }
    public decimal Total => Nights.Sum(n => n.Price);
}

public class MyReservationsViewModel
{
    public string? Q { get; set; }
    public ReservationStatus? Status { get; set; }
    public string Sort { get; set; } = "checkin_desc";
    public int Page { get; set; } = 1;
    public PagedResult<Reservation> Results { get; set; } = new();
}
