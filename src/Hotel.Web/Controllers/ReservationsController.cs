// ============================================================================================
//  Fichier      : Hotel.Web/Controllers/ReservationsController.cs
//  Responsable  : Othmane
//  Rôle         : Espace client : réserver, voir ses réservations, PDF, QR, annuler, vérifier un bon.
//  À retenir    : [Authorize] : il faut être connecté ; chaque requête est filtrée par le ClientId connecté.
// ============================================================================================
using Hotel.Core.Common;
using Hotel.Core.Data;
using Hotel.Core.Entities;
using Hotel.Core.Services;
using Hotel.Web.Infrastructure;
using Hotel.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Web.Controllers;

[Authorize]
public class ReservationsController(HotelDbContext db, ReservationService service, EmailQueue emails,
    HotelInfo hotel, ILogger<ReservationsController> log) : Controller
{
    private const int PageSize = 8;

    /// <summary>Mes réservations : recherche par référence/chambre, filtre par statut, tri et pagination.</summary>
    public async Task<IActionResult> Index(MyReservationsViewModel vm)
    {
        var q = db.Reservations.Include(r => r.Room).ThenInclude(r => r!.RoomType).Include(r => r.Payments)
            .Where(r => r.ClientId == User.ClientId()).AsNoTracking();
        if (!string.IsNullOrWhiteSpace(vm.Q))
            q = q.Where(r => r.Reference.Contains(vm.Q) || r.Room!.RoomType!.Name.Contains(vm.Q));
        if (vm.Status.HasValue) q = q.Where(r => r.Status == vm.Status);
        q = vm.Sort switch
        {
            "checkin" => q.OrderBy(r => r.CheckIn),
            "amount" => q.OrderByDescending(r => r.TotalAmount),
            "created" => q.OrderByDescending(r => r.CreatedAt),
            _ => q.OrderByDescending(r => r.CheckIn)
        };
        vm.Results = await q.ToPagedAsync(vm.Page, PageSize);
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Book(int roomTypeId, DateTime? checkIn, DateTime? checkOut, int guests = 2)
    {
        var vm = new BookViewModel
        {
            RoomTypeId = roomTypeId,
            CheckIn = checkIn ?? DateTime.Today.AddDays(1),
            CheckOut = checkOut ?? DateTime.Today.AddDays(3),
            Adults = Math.Max(1, guests)
        };
        return await FillBookView(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Book(BookViewModel vm, string? cmd)
    {
        if (cmd == "recalc" || !ModelState.IsValid) { ModelState.Clear(); return await FillBookView(vm); }
        try
        {
            ReservationService.ValidateDates(vm.CheckIn, vm.CheckOut);
            var rooms = await service.GetAvailableRoomsAsync(vm.CheckIn, vm.CheckOut, vm.Adults + vm.Children, vm.RoomTypeId);
            if (rooms.Count == 0)
                throw new BusinessException("Désolé, plus aucune chambre de ce type n'est disponible sur ces dates.");

            var reservation = await service.CreateAsync(User.ClientId(), rooms[0].Id, vm.CheckIn, vm.CheckOut,
                vm.Adults, vm.Children, ReservationSource.EnLigne, notes: vm.Notes);

            if (vm.PayDeposit)
            {
                // Simulation d'un paiement en ligne (aucune passerelle réelle n'est appelée).
                var deposit = Math.Round(reservation.TotalAmount * 0.3m, 2);
                await service.AddPaymentAsync(reservation.Id, deposit, PaymentMethod.EnLigne,
                    $"WEB-{Guid.NewGuid().ToString("N")[..8].ToUpper()}", "Acompte en ligne (simulation)");
            }

            var full = (await service.GetFullAsync(reservation.Id))!;
            var pdf = PdfService.GenerateVoucher(full, hotel);
            await emails.EnqueueAsync(EmailTemplates.ReservationConfirmation(full, hotel, pdf));
            TempData["Success"] = $"Réservation {full.Reference} confirmée ! Le bon de réservation est disponible ci-dessous et un e-mail de confirmation va vous être envoyé.";
            return RedirectToAction(nameof(Details), new { id = reservation.Id });
        }
        catch (BusinessException ex)
        {
            ModelState.AddModelError("", ex.Message);
            return await FillBookView(vm);
        }
    }

    private async Task<IActionResult> FillBookView(BookViewModel vm)
    {
        vm.RoomType = await db.RoomTypes.Include(t => t.SeasonalRates).Include(t => t.Images)
            .AsNoTracking().FirstOrDefaultAsync(t => t.Id == vm.RoomTypeId);
        if (vm.RoomType == null) return NotFound();
        if (vm.CheckOut > vm.CheckIn)
        {
            vm.Nights = PricingService.Breakdown(vm.RoomType, vm.CheckIn, vm.CheckOut);
            vm.AvailableRooms = (await service.GetAvailableRoomsAsync(vm.CheckIn, vm.CheckOut,
                vm.Adults + vm.Children, vm.RoomTypeId)).Count;
        }
        return View("Book", vm);
    }

    public async Task<IActionResult> Details(int id)
    {
        var r = await service.GetFullAsync(id);
        if (r == null || r.ClientId != User.ClientId()) return NotFound();
        return View(r);
    }

    public async Task<IActionResult> Pdf(int id)
    {
        var r = await service.GetFullAsync(id);
        if (r == null || r.ClientId != User.ClientId()) return NotFound();
        log.LogInformation("Téléchargement du bon PDF {Reference}", r.Reference);
        return File(PdfService.GenerateVoucher(r, hotel), "application/pdf", $"Bon-{r.Reference}.pdf");
    }

    public async Task<IActionResult> Qr(int id)
    {
        var r = await service.GetFullAsync(id);
        if (r == null || r.ClientId != User.ClientId()) return NotFound();
        return File(QrCodeService.ForReservation(r, hotel), "image/png");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var r = await service.GetFullAsync(id);
        if (r == null || r.ClientId != User.ClientId()) return NotFound();
        if (r.CheckIn.Date <= DateTime.Today.AddDays(2))
        {
            TempData["Error"] = "L'annulation en ligne n'est possible que jusqu'à 48 h avant l'arrivée. Contactez la réception.";
            return RedirectToAction(nameof(Details), new { id });
        }
        try
        {
            await service.ChangeStatusAsync(id, ReservationStatus.Annulee);
            await emails.EnqueueAsync(EmailTemplates.ReservationCancelled(r, hotel));
            TempData["Success"] = $"La réservation {r.Reference} a été annulée.";
        }
        catch (BusinessException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>Page publique ouverte depuis le QR code : vérifie l'authenticité d'un bon.</summary>
    [AllowAnonymous]
    public async Task<IActionResult> Verify(string id)
    {
        var r = await db.Reservations.Include(x => x.Client).Include(x => x.Room).ThenInclude(x => x!.RoomType)
            .AsNoTracking().FirstOrDefaultAsync(x => x.Reference == id);
        return View(r);
    }
}
