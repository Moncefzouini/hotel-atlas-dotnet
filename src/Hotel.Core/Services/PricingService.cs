using Hotel.Core.Entities;

namespace Hotel.Core.Services;

public record NightPrice(DateTime Date, decimal Price, string RateName);

public static class PricingService
{
    public static IReadOnlyList<NightPrice> Breakdown(RoomType type, DateTime checkIn, DateTime checkOut)
    {
        var result = new List<NightPrice>();
        for (var d = checkIn.Date; d < checkOut.Date; d = d.AddDays(1))
        {
            var rate = type.SeasonalRates
                .Where(s => s.StartDate.Date <= d && d <= s.EndDate.Date)
                .OrderBy(s => (s.EndDate - s.StartDate).TotalDays)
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
