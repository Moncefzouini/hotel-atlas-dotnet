using Hotel.Core.Donnees;
using Hotel.Core.Modeles;
using Hotel.Core.Services;
using Hotel.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace Hotel.Web.Controllers;

public class ChambresController : Controller
{
    private readonly TypeChambreDepot types = new TypeChambreDepot();

    public IActionResult Index(RechercheModel recherche, bool chercher = false)
    {
        ViewBag.Recherche = recherche;
        List<TypeChambre> liste = types.Lister("");
        if (!chercher) return View(liste);

        try
        {
            List<Chambre> libres = new ReservationService().ChambresLibres(recherche.DateArrivee, recherche.DateDepart, recherche.NbPersonnes);
            List<TypeChambre> disponibles = new List<TypeChambre>();
            foreach (TypeChambre type in liste)
            {
                foreach (Chambre chambre in libres)
                {
                    if (chambre.TypeChambreId == type.Id)
                    {
                        disponibles.Add(type);
                        break;
                    }
                }
            }
            ViewBag.Message = disponibles.Count + " type(s) de chambre disponible(s) pour vos dates.";
            return View(disponibles);
        }
        catch (RegleMetierException ex)
        {
            ViewBag.Erreur = ex.Message;
            return View(liste);
        }
    }

    public IActionResult Details(int id, RechercheModel recherche)
    {
        TypeChambre? type = types.Trouver(id);
        if (type == null) return NotFound();

        ViewBag.Recherche = recherche;
        return View(type);
    }
}
