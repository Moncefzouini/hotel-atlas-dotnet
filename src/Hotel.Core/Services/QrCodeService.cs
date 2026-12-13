// ============================================================================================
//  Fichier      : Hotel.Core/Services/QrCodeService.cs
//  Responsable  : Reda
//  Rôle         : Génère le QR code (image PNG) d'une réservation avec QRCoder.
//  À retenir    : Le QR contient le résumé de la réservation et le lien /Reservations/Verify/{référence}.
// ============================================================================================
using System.Globalization;
using Hotel.Core.Entities;
using QRCoder;

namespace Hotel.Core.Services;

public static class QrCodeService
{
    /// <summary>Génère une image PNG du QR code pour un texte quelconque.</summary>
    public static byte[] GeneratePng(string content, int pixelsPerModule = 10)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(content, QRCodeGenerator.ECCLevel.Q);
        return new PngByteQRCode(data).GetGraphic(pixelsPerModule);
    }

    /// <summary>Contenu encodé dans le QR code d'une réservation (lisible par n'importe quel lecteur).</summary>
    public static string ReservationPayload(Reservation r, HotelInfo hotel)
    {
        var fr = CultureInfo.GetCultureInfo("fr-FR");
        return string.Join('\n',
            hotel.Name,
            $"Réservation : {r.Reference}",
            $"Client : {r.Client?.FullName}",
            $"Chambre : {r.Room?.Number} ({r.Room?.RoomType?.Name})",
            $"Du {r.CheckIn.ToString("d", fr)} au {r.CheckOut.ToString("d", fr)}",
            $"Montant : {r.TotalAmount.ToString("N2", fr)} {hotel.Currency}",
            $"Vérifier : {hotel.WebsiteUrl.TrimEnd('/')}/Reservations/Verify/{r.Reference}");
    }

    public static byte[] ForReservation(Reservation r, HotelInfo hotel) => GeneratePng(ReservationPayload(r, hotel));
}
