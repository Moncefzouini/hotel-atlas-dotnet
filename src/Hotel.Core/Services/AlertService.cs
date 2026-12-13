// ============================================================================================
//  Fichier      : Hotel.Core/Services/AlertService.cs
//  Responsable  : Moncef Zouini
//  Rôle         : Génère les alertes du back-office (arrivées, départs, impayés, chambres en maintenance...).
//  À retenir    : Chaque alerte a une clé unique : relancer la génération ne crée pas de doublon.
// ============================================================================================
using Hotel.Core.Data;
using Hotel.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace Hotel.Core.Services;

/// <summary>
/// Génère les alertes opérationnelles (arrivées/départs du jour, départs en retard, soldes impayés,
/// réservations en attente, chambres en maintenance). Chaque alerte a une clé unique : pas de doublon.
/// </summary>
public class AlertService(HotelDbContext db)
{
    private static readonly ILogger Log = Serilog.Log.ForContext<AlertService>();

    public async Task<int> GenerateAsync()
    {
        var today = DateTime.Today;
        var candidates = new List<Alert>();

        var arrivals = await db.Reservations.Include(r => r.Client).Include(r => r.Room)
            .Where(r => r.CheckIn == today && r.Status == ReservationStatus.Confirmee).ToListAsync();
        candidates.AddRange(arrivals.Select(r => new Alert
        {
            Key = $"arrival-{r.Id}-{today:yyyyMMdd}", Category = "Arrivée", Severity = AlertSeverity.Info, ReservationId = r.Id,
            Message = $"Arrivée prévue aujourd'hui : {r.Client!.FullName}, chambre {r.Room!.Number} ({r.Reference})."
        }));

        var departures = await db.Reservations.Include(r => r.Client).Include(r => r.Room)
            .Where(r => r.CheckOut == today && r.Status == ReservationStatus.Arrivee).ToListAsync();
        candidates.AddRange(departures.Select(r => new Alert
        {
            Key = $"departure-{r.Id}-{today:yyyyMMdd}", Category = "Départ", Severity = AlertSeverity.Info, ReservationId = r.Id,
            Message = $"Départ prévu aujourd'hui : {r.Client!.FullName}, chambre {r.Room!.Number} ({r.Reference})."
        }));

        var overdue = await db.Reservations.Include(r => r.Client).Include(r => r.Room)
            .Where(r => r.CheckOut < today && r.Status == ReservationStatus.Arrivee).ToListAsync();
        candidates.AddRange(overdue.Select(r => new Alert
        {
            Key = $"overdue-{r.Id}", Category = "Départ en retard", Severity = AlertSeverity.Critique, ReservationId = r.Id,
            Message = $"Check-out non effectué : {r.Client!.FullName}, chambre {r.Room!.Number}, départ prévu le {r.CheckOut:dd/MM/yyyy}."
        }));

        var noShow = await db.Reservations.Include(r => r.Client)
            .Where(r => r.CheckIn < today && r.Status == ReservationStatus.Confirmee).ToListAsync();
        candidates.AddRange(noShow.Select(r => new Alert
        {
            Key = $"noshow-{r.Id}", Category = "Non présenté", Severity = AlertSeverity.Attention, ReservationId = r.Id,
            Message = $"Client non présenté : {r.Client!.FullName} ({r.Reference}) attendu le {r.CheckIn:dd/MM/yyyy}."
        }));

        var soon = today.AddDays(2);
        var unpaid = await db.Reservations.Include(r => r.Client).Include(r => r.Payments)
            .Where(r => r.CheckIn >= today && r.CheckIn <= soon &&
                        (r.Status == ReservationStatus.Confirmee || r.Status == ReservationStatus.EnAttente))
            .ToListAsync();
        candidates.AddRange(unpaid.Where(r => r.PaidAmount == 0).Select(r => new Alert
        {
            Key = $"unpaid-{r.Id}", Category = "Paiement", Severity = AlertSeverity.Attention, ReservationId = r.Id,
            Message = $"Aucun acompte reçu pour {r.Reference} ({r.Client!.FullName}), arrivée le {r.CheckIn:dd/MM/yyyy}."
        }));

        var pending = await db.Reservations.Include(r => r.Client)
            .Where(r => r.Status == ReservationStatus.EnAttente && r.CheckIn >= today).ToListAsync();
        candidates.AddRange(pending.Select(r => new Alert
        {
            Key = $"pending-{r.Id}", Category = "À confirmer", Severity = AlertSeverity.Attention, ReservationId = r.Id,
            Message = $"Réservation {r.Reference} ({r.Client!.FullName}) en attente de confirmation."
        }));

        var maintenance = await db.Rooms.Where(r => r.Status != RoomStatus.Disponible).ToListAsync();
        candidates.AddRange(maintenance.Select(r => new Alert
        {
            Key = $"room-{r.Id}-{r.Status}-{today:yyyyMMdd}", Category = "Chambre", Severity = AlertSeverity.Info,
            Message = $"Chambre {r.Number} indisponible ({r.Status}){(string.IsNullOrEmpty(r.Notes) ? "" : " : " + r.Notes)}."
        }));

        var keys = candidates.Select(c => c.Key).ToList();
        var existing = (await db.Alerts.Where(a => keys.Contains(a.Key)).Select(a => a.Key).ToListAsync()).ToHashSet();
        var fresh = candidates.Where(c => !existing.Contains(c.Key)).ToList();
        db.Alerts.AddRange(fresh);
        await db.SaveChangesAsync();
        if (fresh.Count > 0) Log.Information("{Count} nouvelle(s) alerte(s) générée(s)", fresh.Count);
        return fresh.Count;
    }

    public Task<int> UnreadCountAsync() => db.Alerts.CountAsync(a => !a.IsRead);
}
