// ============================================================================================
//  Fichier      : Hotel.Core/Services/PricingService.cs
//  Responsable  : Moncef Zouini
//  Rôle         : Calcule le prix d'un séjour nuit par nuit.
//  À retenir    : Pour chaque nuit : tarif saisonnier le plus précis, sinon prix de base du type.
// ============================================================================================
using Hotel.Core.Entities;

namespace Hotel.Core.Services;

public record NightPrice(DateTime Date, decimal Price, string RateName);

/// <summary>Calcul du prix d'un séjour nuit par nuit (tarif saisonnier prioritaire sur le prix de base).</summary>
public static class PricingService
{
    public static IReadOnlyList<NightPrice> Breakdown(RoomType type, DateTime checkIn, DateTime checkOut)
    {
        var result = new List<NightPrice>();
        for (var d = checkIn.Date; d < checkOut.Date; d = d.AddDays(1))
        {
            var rate = type.SeasonalRates
                .Where(s => s.StartDate.Date <= d && d <= s.EndDate.Date)
                .OrderBy(s => (s.EndDate - s.StartDate).TotalDays) // la période la plus précise l'emporte
                .FirstOrDefault();
            result.Add(rate != null
                ? new NightPrice(d, rate.PricePerNight, rate.Name)
                : new NightPrice(d, type.BasePrice, "Tarif standard"));
        }
        return result;
    }

    public static decimal Total(RoomType type, DateTime checkIn, DateTime checkOut) =>
        Breakdown(type, checkIn, checkOut).Sum(n => n.Price);
}
