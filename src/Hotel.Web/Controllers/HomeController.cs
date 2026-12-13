// ============================================================================================
//  Fichier      : Hotel.Web/Controllers/HomeController.cs
//  Responsable  : Othmane
//  Rôle         : Page d'accueil (types de chambres) et page d'erreur.
//  À retenir    : Index() charge les types avec leur photo principale.
// ============================================================================================
using System.Diagnostics;
using Hotel.Core.Data;
using Hotel.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Web.Controllers;

public class HomeController(HotelDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var types = await db.RoomTypes.AsNoTracking().OrderBy(t => t.BasePrice)
            .Select(t => new HomeRoomTypeViewModel(t.Id, t.Name, t.Description, t.Capacity, t.BasePrice,
                t.Images.Where(i => i.IsMain).Select(i => (int?)i.Id).FirstOrDefault()
                ?? t.Images.Select(i => (int?)i.Id).FirstOrDefault()))
            .ToListAsync();
        return View(types);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}

public record HomeRoomTypeViewModel(int Id, string Name, string? Description, int Capacity, decimal BasePrice, int? ImageId);
