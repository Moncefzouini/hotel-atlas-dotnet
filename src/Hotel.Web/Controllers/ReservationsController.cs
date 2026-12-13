using System.Security.Claims;
using Hotel.Core.Donnees;
using Hotel.Core.Modeles;
using Hotel.Core.Services;
using Hotel.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hotel.Web.Controllers;

[Authorize]
public class ReservationsController : Controller
{
    private readonly ReservationDepot reservations = new ReservationDepot();
    private readonly ReservationService service = new ReservationService();

    private int ClientId
    {
        get { return int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!); }
    }

    public IActionResult Index()
    {
        return View(reservations.ListerPourClient(ClientId));
    }

    public IActionResult Reserver(int typeId, RechercheModel recherche)
    {
        TypeChambre? type = new TypeChambreDepot().Trouver(typeId);
        if (type == null) return NotFound();

        ViewBag.Type = type;
        try
        {
            Chambre? chambre = service.ChambreLibreDuType(typeId, recherche.DateArrivee, recherche.DateDepart, recherche.NbPersonnes);
            if (chambre == null) ViewBag.Erreur = "Plus de chambre « " + type.Nom + " » libre à ces dates.";
            else ViewBag.Total = ReservationService.CalculerMontant(type.PrixNuit, recherche.DateArrivee, recherche.DateDepart);
        }
        catch (RegleMetierException ex)
        {
            ViewBag.Erreur = ex.Message;
        }
        return View(recherche);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Reserver(int typeId, RechercheModel recherche, string? notes)
    {
        try
        {
            Chambre? chambre = service.ChambreLibreDuType(typeId, recherche.DateArrivee, recherche.DateDepart, recherche.NbPersonnes);
            if (chambre == null) throw new RegleMetierException("Plus de chambre libre de ce type à ces dates.");

            Reservation reservation = service.Creer(ClientId, chambre.Id, recherche.DateArrivee, recherche.DateDepart,
                recherche.NbPersonnes, Reservation.EnLigne, notes ?? "");
            Journal.Info("Réservation " + reservation.Reference + " créée en ligne par " + reservation.EmailClient);
            TempData["Message"] = "Demande " + reservation.Reference + " enregistrée. La réception va la confirmer par e-mail.";
        }
        catch (RegleMetierException ex)
        {
            TempData["Erreur"] = ex.Message;
        }
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Annuler(int id)
    {
        Reservation? reservation = reservations.Trouver(id);
        if (reservation == null || reservation.ClientId != ClientId) return NotFound();

        try
        {
            reservation = service.ChangerStatut(id, Reservation.Annulee);
            Journal.Info("Réservation " + reservation.Reference + " annulée en ligne par le client");
            TempData["Message"] = "Réservation " + reservation.Reference + " annulée. " + EmailService.EnvoyerAnnulation(reservation);
        }
        catch (RegleMetierException ex)
        {
            TempData["Erreur"] = ex.Message;
        }
        return RedirectToAction("Index");
    }

    public IActionResult Bon(int id)
    {
        Reservation? reservation = reservations.Trouver(id);
        if (reservation == null || reservation.ClientId != ClientId) return NotFound();

        return File(PdfService.BonDeReservation(reservation), "application/pdf", "Bon-" + reservation.Reference + ".pdf");
    }
}
