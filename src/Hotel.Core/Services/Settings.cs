// ============================================================================================
//  Fichier      : Hotel.Core/Services/Settings.cs
//  Responsable  : Moncef Zouini
//  Rôle         : Informations de l'hôtel lues dans appsettings.json (nom, adresse, devise...).
//  À retenir    : Utilisées dans les e-mails, le PDF et l'en-tête du site.
// ============================================================================================
namespace Hotel.Core.Services;

/// <summary>Coordonnées de l'hôtel (en-tête des bons PDF et des e-mails).</summary>
public class HotelInfo
{
    public string Name { get; set; } = "Hôtel Atlas";
    public string Address { get; set; } = "12 Avenue Mohammed V, Casablanca";
    public string Phone { get; set; } = "+212 5 22 00 00 00";
    public string Email { get; set; } = "contact@hotel-atlas.ma";
    public string Currency { get; set; } = "MAD";
    /// <summary>URL publique du front-office (utilisée dans les e-mails et le QR code).</summary>
    public string WebsiteUrl { get; set; } = "http://localhost:5226";
}
