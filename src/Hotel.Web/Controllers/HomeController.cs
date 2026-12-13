using Hotel.Core.Donnees;
using Hotel.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace Hotel.Web.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        ViewBag.Recherche = new RechercheModel();
        return View(new TypeChambreDepot().Lister(""));
    }

    public IActionResult Erreur()
    {
        return View();
    }
}
