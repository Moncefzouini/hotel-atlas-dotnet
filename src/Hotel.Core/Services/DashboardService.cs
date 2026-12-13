// ============================================================================================
//  Fichier      : Hotel.Core/Services/DashboardService.cs
//  Responsable  : Moncef Zouini
//  Rôle         : Calcule les chiffres du tableau de bord (occupation, chiffre d'affaires, graphiques).
//  À retenir    : Tout est calculé en base avec des requêtes LINQ.
// ============================================================================================
using Hotel.Core.Data;
using Hotel.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Core.Services;

public record ChartPoint(string Label, double Value);

public class DashboardStats
{
    public int TotalRooms { get; set; }
    public int OccupiedRooms { get; set; }
    public double OccupancyRate => TotalRooms == 0 ? 0 : OccupiedRooms * 100.0 / TotalRooms;
    public int ArrivalsToday { get; set; }
    public int DeparturesToday { get; set; }
    public int PendingReservations { get; set; }
    public int UnreadAlerts { get; set; }
    public int TotalClients { get; set; }
    public decimal RevenueThisMonth { get; set; }
    public decimal OutstandingBalance { get; set; }
    public List<ChartPoint> RevenueByMonth { get; set; } = new();
    public List<ChartPoint> ReservationsByStatus { get; set; } = new();
    public List<ChartPoint> OccupancyNext14Days { get; set; } = new();
    public List<ChartPoint> RevenueByRoomType { get; set; } = new();
}

public class DashboardService(HotelDbContext db)
{
    public async Task<DashboardStats> GetAsync()
    {
        var today = DateTime.Today;
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var s = new DashboardStats
        {
            TotalRooms = await db.Rooms.CountAsync(),
            OccupiedRooms = await db.Reservations.Where(r => r.Status == ReservationStatus.Arrivee
                || (r.Status == ReservationStatus.Confirmee && r.CheckIn <= today && r.CheckOut > today))
                .Select(r => r.RoomId).Distinct().CountAsync(),
            ArrivalsToday = await db.Reservations.CountAsync(r => r.CheckIn == today &&
                (r.Status == ReservationStatus.Confirmee || r.Status == ReservationStatus.EnAttente)),
            DeparturesToday = await db.Reservations.CountAsync(r => r.CheckOut == today && r.Status == ReservationStatus.Arrivee),
            PendingReservations = await db.Reservations.CountAsync(r => r.Status == ReservationStatus.EnAttente),
            UnreadAlerts = await db.Alerts.CountAsync(a => !a.IsRead),
            TotalClients = await db.Clients.CountAsync(),
            RevenueThisMonth = await db.Payments.Where(p => p.PaidAt >= monthStart).SumAsync(p => p.Amount)
        };

        var active = await db.Reservations
            .Where(r => r.Status != ReservationStatus.Annulee)
            .Select(r => new { r.TotalAmount, Paid = r.Payments.Sum(p => p.Amount) }).ToListAsync();
        s.OutstandingBalance = active.Sum(a => Math.Max(0, a.TotalAmount - a.Paid));

        var from = monthStart.AddMonths(-11);
        var payments = await db.Payments.Where(p => p.PaidAt >= from).Select(p => new { p.PaidAt, p.Amount }).ToListAsync();
        for (var m = from; m <= monthStart; m = m.AddMonths(1))
        {
            var total = payments.Where(p => p.PaidAt.Year == m.Year && p.PaidAt.Month == m.Month).Sum(p => p.Amount);
            s.RevenueByMonth.Add(new ChartPoint(m.ToString("MMM yy", System.Globalization.CultureInfo.GetCultureInfo("fr-FR")), (double)total));
        }

        var byStatus = await db.Reservations.GroupBy(r => r.Status).Select(g => new { g.Key, Count = g.Count() }).ToListAsync();
        s.ReservationsByStatus = Enum.GetValues<ReservationStatus>()
            .Select(st => new ChartPoint(st.Label(), byStatus.FirstOrDefault(b => b.Key == st)?.Count ?? 0)).ToList();

        var horizon = today.AddDays(14);
        var upcoming = await db.Reservations.Where(r => ReservationService.BlockingStatuses.Contains(r.Status)
                && r.CheckIn < horizon && r.CheckOut > today)
            .Select(r => new { r.CheckIn, r.CheckOut }).ToListAsync();
        for (var d = today; d < horizon; d = d.AddDays(1))
        {
            var occ = upcoming.Count(r => r.CheckIn <= d && r.CheckOut > d);
            s.OccupancyNext14Days.Add(new ChartPoint(d.ToString("dd/MM"), s.TotalRooms == 0 ? 0 : occ * 100.0 / s.TotalRooms));
        }

        var byType = await db.Reservations.Where(r => r.Status != ReservationStatus.Annulee)
            .GroupBy(r => r.Room!.RoomType!.Name)
            .Select(g => new { g.Key, Total = g.Sum(r => r.TotalAmount) }).ToListAsync();
        s.RevenueByRoomType = byType.OrderByDescending(b => b.Total).Select(b => new ChartPoint(b.Key, (double)b.Total)).ToList();
        return s;
    }
}
