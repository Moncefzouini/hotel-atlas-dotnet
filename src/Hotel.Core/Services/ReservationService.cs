// ============================================================================================
//  Fichier      : Hotel.Core/Services/ReservationService.cs
//  Responsable  : Moncef Zouini
//  Rôle         : Toutes les règles de réservation : disponibilité, création, modification, statuts, paiements.
//  À retenir    : Une règle non respectée lève BusinessException avec un message affiché tel quel.
// ============================================================================================
using System.Security.Cryptography;
using Hotel.Core.Data;
using Hotel.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace Hotel.Core.Services;

/// <summary>Erreur métier affichable directement à l'utilisateur.</summary>
public class BusinessException(string message) : Exception(message);

public record RoomTypeOffer(RoomType RoomType, int AvailableRooms, decimal TotalPrice, int Nights);

public class ReservationService(HotelDbContext db)
{
    private static readonly ILogger Log = Serilog.Log.ForContext<ReservationService>();

    /// <summary>Statuts qui bloquent une chambre sur la période réservée.</summary>
    public static readonly ReservationStatus[] BlockingStatuses =
        { ReservationStatus.EnAttente, ReservationStatus.Confirmee, ReservationStatus.Arrivee };

    public static void ValidateDates(DateTime checkIn, DateTime checkOut, bool allowPast = false)
    {
        if (checkOut.Date <= checkIn.Date)
            throw new BusinessException("La date de départ doit être postérieure à la date d'arrivée.");
        if (!allowPast && checkIn.Date < DateTime.Today)
            throw new BusinessException("La date d'arrivée ne peut pas être dans le passé.");
        if ((checkOut.Date - checkIn.Date).TotalDays > 60)
            throw new BusinessException("Un séjour ne peut pas dépasser 60 nuits.");
    }

    /// <summary>Vrai si la chambre est libre sur la période (on peut ignorer une réservation, celle qu'on modifie).</summary>
    public Task<bool> IsRoomAvailableAsync(int roomId, DateTime checkIn, DateTime checkOut, int? excludeReservationId = null) =>
        AvailableRoomsQuery(checkIn, checkOut, excludeReservationId: excludeReservationId).AnyAsync(r => r.Id == roomId);

    /// <summary>
    /// Requête des chambres libres. Une chambre est libre si :
    ///   1) son statut est « Disponible » (pas en maintenance),
    ///   2) son type accepte assez de personnes,
    ///   3) aucune réservation active ne la chevauche.
    /// Deux séjours se chevauchent si : arrivée existante &lt; départ demandé ET arrivée demandée &lt; départ existant.
    /// (Un départ le jour même d'une arrivée ne compte donc pas comme un chevauchement.)
    /// </summary>
    public IQueryable<Room> AvailableRoomsQuery(DateTime checkIn, DateTime checkOut, int guests = 1,
        int? roomTypeId = null, int? excludeReservationId = null)
    {
        var inD = checkIn.Date; var outD = checkOut.Date;
        var q = db.Rooms.Include(r => r.RoomType).Where(r => r.Status == RoomStatus.Disponible
            && r.RoomType!.Capacity >= guests
            && !r.Reservations.Any(x => x.Id != excludeReservationId && BlockingStatuses.Contains(x.Status)
                                        && x.CheckIn < outD && inD < x.CheckOut));
        if (roomTypeId.HasValue) q = q.Where(r => r.RoomTypeId == roomTypeId.Value);
        return q.OrderBy(r => r.Number);
    }

    public Task<List<Room>> GetAvailableRoomsAsync(DateTime checkIn, DateTime checkOut, int guests = 1,
        int? roomTypeId = null, int? excludeReservationId = null) =>
        AvailableRoomsQuery(checkIn, checkOut, guests, roomTypeId, excludeReservationId).ToListAsync();

    /// <summary>Offres par type de chambre (front-office) : nombre de chambres libres et prix total du séjour.</summary>
    public async Task<List<RoomTypeOffer>> GetOffersAsync(DateTime checkIn, DateTime checkOut, int guests)
    {
        var free = await AvailableRoomsQuery(checkIn, checkOut, guests)
            .GroupBy(r => r.RoomTypeId).Select(g => new { g.Key, Count = g.Count() }).ToListAsync();
        var ids = free.Select(f => f.Key).ToList();
        var types = await db.RoomTypes.Include(t => t.SeasonalRates)
            .Where(t => ids.Contains(t.Id)).AsNoTracking().ToListAsync();
        var nights = (checkOut.Date - checkIn.Date).Days;
        return types.Select(t => new RoomTypeOffer(t, free.First(f => f.Key == t.Id).Count,
                PricingService.Total(t, checkIn, checkOut), nights))
            .OrderBy(o => o.TotalPrice).ToList();
    }

    public static string NewReference()
    {
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        var suffix = new string(Enumerable.Range(0, 5).Select(_ => chars[RandomNumberGenerator.GetInt32(chars.Length)]).ToArray());
        return $"RES-{DateTime.Now:yyMMdd}-{suffix}";
    }

    public async Task<Reservation> CreateAsync(int clientId, int roomId, DateTime checkIn, DateTime checkOut,
        int adults, int children, ReservationSource source, int? userId = null, string? notes = null,
        bool allowPastDates = false)
    {
        ValidateDates(checkIn, checkOut, allowPastDates);
        if (adults < 1) throw new BusinessException("Au moins un adulte est requis.");

        var room = await db.Rooms.Include(r => r.RoomType).ThenInclude(t => t!.SeasonalRates)
                       .FirstOrDefaultAsync(r => r.Id == roomId)
                   ?? throw new BusinessException("Chambre introuvable.");
        if (adults + children > room.RoomType!.Capacity)
            throw new BusinessException($"La chambre {room.Number} accepte au maximum {room.RoomType.Capacity} personnes.");
        if (!await db.Clients.AnyAsync(c => c.Id == clientId))
            throw new BusinessException("Client introuvable.");
        if (!await IsRoomAvailableAsync(roomId, checkIn, checkOut))
            throw new BusinessException($"La chambre {room.Number} n'est pas disponible sur cette période.");

        var reservation = new Reservation
        {
            Reference = NewReference(),
            ClientId = clientId,
            RoomId = roomId,
            CheckIn = checkIn.Date,
            CheckOut = checkOut.Date,
            Adults = adults,
            Children = children,
            TotalAmount = PricingService.Total(room.RoomType, checkIn, checkOut),
            Source = source,
            Status = source == ReservationSource.EnLigne ? ReservationStatus.Confirmee : ReservationStatus.EnAttente,
            CreatedByUserId = userId,
            Notes = notes
        };
        db.Reservations.Add(reservation);
        await db.SaveChangesAsync();
        Log.Information("Réservation {Reference} créée ({Source}) pour client {ClientId}, chambre {Room}, {In:d} → {Out:d}, {Total}",
            reservation.Reference, source, clientId, room.Number, checkIn, checkOut, reservation.TotalAmount);
        return reservation;
    }

    /// <summary>Modification des dates / chambre / occupants d'une réservation existante.</summary>
    public async Task<Reservation> UpdateAsync(int id, int roomId, DateTime checkIn, DateTime checkOut,
        int adults, int children, string? notes)
    {
        var res = await db.Reservations.FirstOrDefaultAsync(r => r.Id == id)
                  ?? throw new BusinessException("Réservation introuvable.");
        if (res.Status is ReservationStatus.Annulee or ReservationStatus.Partie)
            throw new BusinessException("Une réservation annulée ou terminée ne peut plus être modifiée.");
        ValidateDates(checkIn, checkOut, allowPast: true);
        var room = await db.Rooms.Include(r => r.RoomType).ThenInclude(t => t!.SeasonalRates)
                       .FirstAsync(r => r.Id == roomId);
        if (adults + children > room.RoomType!.Capacity)
            throw new BusinessException($"La chambre {room.Number} accepte au maximum {room.RoomType.Capacity} personnes.");
        if (!await IsRoomAvailableAsync(roomId, checkIn, checkOut, id))
            throw new BusinessException($"La chambre {room.Number} n'est pas disponible sur cette période.");

        res.RoomId = roomId;
        res.CheckIn = checkIn.Date;
        res.CheckOut = checkOut.Date;
        res.Adults = adults;
        res.Children = children;
        res.Notes = notes;
        res.TotalAmount = PricingService.Total(room.RoomType, checkIn, checkOut);
        await db.SaveChangesAsync();
        Log.Information("Réservation {Reference} modifiée", res.Reference);
        return res;
    }

    public static bool CanTransition(ReservationStatus from, ReservationStatus to) => (from, to) switch
    {
        (ReservationStatus.EnAttente, ReservationStatus.Confirmee) => true,
        (ReservationStatus.EnAttente, ReservationStatus.Annulee) => true,
        (ReservationStatus.Confirmee, ReservationStatus.Arrivee) => true,
        (ReservationStatus.Confirmee, ReservationStatus.Annulee) => true,
        (ReservationStatus.Arrivee, ReservationStatus.Partie) => true,
        _ => false
    };

    public async Task<Reservation> ChangeStatusAsync(int id, ReservationStatus newStatus)
    {
        var res = await db.Reservations.FirstOrDefaultAsync(r => r.Id == id)
                  ?? throw new BusinessException("Réservation introuvable.");
        if (!CanTransition(res.Status, newStatus))
            throw new BusinessException($"Passage du statut « {res.Status} » à « {newStatus} » impossible.");
        if (newStatus == ReservationStatus.Arrivee && res.CheckIn.Date > DateTime.Today)
            throw new BusinessException("Le check-in n'est possible qu'à partir de la date d'arrivée.");
        var old = res.Status;
        res.Status = newStatus;
        await db.SaveChangesAsync();
        Log.Information("Réservation {Reference} : {Old} → {New}", res.Reference, old, newStatus);
        return res;
    }

    public Task<Reservation?> GetFullAsync(int id) =>
        db.Reservations.Include(r => r.Client).Include(r => r.Room).ThenInclude(r => r!.RoomType)
            .ThenInclude(t => t!.SeasonalRates)
            .Include(r => r.Payments).AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);

    public async Task<Payment> AddPaymentAsync(int reservationId, decimal amount, PaymentMethod method,
        string? transactionRef = null, string? notes = null, DateTime? paidAt = null)
    {
        if (amount == 0) throw new BusinessException("Le montant doit être différent de zéro.");
        var res = await db.Reservations.Include(r => r.Payments).FirstOrDefaultAsync(r => r.Id == reservationId)
                  ?? throw new BusinessException("Réservation introuvable.");
        if (res.Status == ReservationStatus.Annulee && amount > 0)
            throw new BusinessException("Impossible d'encaisser un paiement sur une réservation annulée.");
        if (amount > res.Balance + 0.001m)
            throw new BusinessException($"Le montant dépasse le reste à payer ({res.Balance:N2}).");
        var p = new Payment
        {
            ReservationId = reservationId, Amount = amount, Method = method,
            TransactionRef = transactionRef, Notes = notes, PaidAt = paidAt ?? DateTime.Now
        };
        db.Payments.Add(p);
        await db.SaveChangesAsync();
        Log.Information("Paiement de {Amount} ({Method}) enregistré pour {Reference}", amount, method, res.Reference);
        return p;
    }
}
