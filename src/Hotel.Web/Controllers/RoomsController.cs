// ============================================================================================
//  Fichier      : Hotel.Web/Controllers/RoomsController.cs
//  Responsable  : Othmane
//  Rôle         : Recherche de chambres libres, fiche d'un type et envoi des photos.
//  À retenir    : Index() = recherche ; Details() = fiche ; Image() = photo avec cache ETag.
// ============================================================================================
using Hotel.Core.Common;
using Hotel.Core.Data;
using Hotel.Core.Services;
using Hotel.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Web.Controllers;

public class RoomsController(HotelDbContext db, ReservationService reservations) : Controller
{
    private const int PageSize = 6;

    /// <summary>Recherche de chambres : filtre (texte, prix, capacité, disponibilité), tri et pagination.</summary>
    public async Task<IActionResult> Index(RoomSearchViewModel vm)
    {
        List<RoomTypeOffer> offers;
        if (vm.HasDates)
        {
            try
            {
                ReservationService.ValidateDates(vm.CheckIn!.Value, vm.CheckOut!.Value);
                offers = await reservations.GetOffersAsync(vm.CheckIn.Value, vm.CheckOut.Value, vm.Guests);
            }
            catch (BusinessException ex)
            {
                vm.Error = ex.Message;
                offers = new();
            }
        }
        else
        {
            var types = await db.RoomTypes.Include(t => t.SeasonalRates).Include(t => t.Rooms)
                .Where(t => t.Capacity >= vm.Guests).AsNoTracking().ToListAsync();
            offers = types.Select(t => new RoomTypeOffer(t, t.Rooms.Count(r => r.Status == Core.Entities.RoomStatus.Disponible),
                t.BasePrice, 1)).ToList();
        }

        if (!string.IsNullOrWhiteSpace(vm.Q))
            offers = offers.Where(o => o.RoomType.Name.Contains(vm.Q, StringComparison.OrdinalIgnoreCase)
                || (o.RoomType.Amenities ?? "").Contains(vm.Q, StringComparison.OrdinalIgnoreCase)
                || (o.RoomType.Description ?? "").Contains(vm.Q, StringComparison.OrdinalIgnoreCase)).ToList();
        if (vm.MaxPrice.HasValue)
            offers = offers.Where(o => o.TotalPrice / Math.Max(1, o.Nights) <= vm.MaxPrice.Value).ToList();

        offers = vm.Sort switch
        {
            "price_desc" => offers.OrderByDescending(o => o.TotalPrice).ToList(),
            "name" => offers.OrderBy(o => o.RoomType.Name).ToList(),
            "capacity" => offers.OrderByDescending(o => o.RoomType.Capacity).ToList(),
            _ => offers.OrderBy(o => o.TotalPrice).ToList()
        };

        var pages = Math.Max(1, (int)Math.Ceiling(offers.Count / (double)PageSize));
        vm.Page = Math.Clamp(vm.Page, 1, pages);
        vm.Results = new PagedResult<RoomTypeOffer>
        {
            Items = offers.Skip((vm.Page - 1) * PageSize).Take(PageSize).ToList(),
            Page = vm.Page, PageSize = PageSize, TotalCount = offers.Count
        };
        ViewBag.ImageIds = await db.RoomTypeImages.GroupBy(i => i.RoomTypeId)
            .Select(g => new { g.Key, Id = g.OrderByDescending(i => i.IsMain).Select(i => i.Id).First() })
            .ToDictionaryAsync(x => x.Key, x => x.Id);
        return View(vm);
    }

    public async Task<IActionResult> Details(int id, DateTime? checkIn, DateTime? checkOut, int guests = 2)
    {
        var type = await db.RoomTypes.Include(t => t.Images.OrderByDescending(i => i.IsMain))
            .Include(t => t.SeasonalRates).AsNoTracking().FirstOrDefaultAsync(t => t.Id == id);
        if (type == null) return NotFound();
        ViewBag.CheckIn = checkIn ?? DateTime.Today.AddDays(1);
        ViewBag.CheckOut = checkOut ?? DateTime.Today.AddDays(3);
        ViewBag.Guests = guests;
        return View(type);
    }

    /// <summary>
    /// Image d'un type de chambre. Le navigateur la garde en cache mais revérifie à chaque affichage
    /// (empreinte ETag) : une image remplacée dans le back-office apparaît tout de suite.
    /// </summary>
    public async Task<IActionResult> Image(int id)
    {
        var img = await db.RoomTypeImages.AsNoTracking().Where(i => i.Id == id)
            .Select(i => new { i.Data, i.ContentType }).FirstOrDefaultAsync();
        if (img == null) return NotFound();
        var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(img.Data))[..32];
        Response.Headers.CacheControl = "no-cache";
        return File(img.Data, img.ContentType, lastModified: null,
            entityTag: new Microsoft.Net.Http.Headers.EntityTagHeaderValue($"\"{hash}\""));
    }
}
