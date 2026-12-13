using System.Security.Claims;
using Hotel.Core.Donnees;
using Hotel.Core.Modeles;
using Hotel.Core.Services;
using Hotel.Web.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace Hotel.Web.Controllers;

public class CompteController : Controller
{
    private readonly ClientDepot clients = new ClientDepot();

    public IActionResult Connexion(string? returnUrl)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View(new ConnexionModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Connexion(ConnexionModel modele, string? returnUrl)
    {
        if (!ModelState.IsValid) return View(modele);

        Client? client = clients.TrouverParEmail(modele.Email);
        if (client == null || client.MotDePasseHash == null || !MotDePasse.Verifier(modele.MotDePasse, client.MotDePasseHash))
        {
            ModelState.AddModelError("", "E-mail ou mot de passe incorrect.");
            return View(modele);
        }

        await Connecter(client);
        if (returnUrl != null && Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
        return RedirectToAction("Index", "Reservations");
    }

    public IActionResult Inscription()
    {
        return View(new InscriptionModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Inscription(InscriptionModel modele)
    {
        if (!ModelState.IsValid) return View(modele);

        Client? client = clients.TrouverParEmail(modele.Email);
        if (client != null && client.ACompteEnLigne)
        {
            ModelState.AddModelError("Email", "Un compte existe déjà avec cet e-mail.");
            return View(modele);
        }

        if (client == null)
        {
            client = new Client(modele.Prenom, modele.Nom, modele.Email, modele.Ville ?? "");
            client.Telephone = modele.Telephone ?? "";
            client.MotDePasseHash = MotDePasse.Hacher(modele.MotDePasse);
            clients.Ajouter(client);
        }
        else
        {
            client.MotDePasseHash = MotDePasse.Hacher(modele.MotDePasse);
            clients.Modifier(client);
        }

        Journal.Info("Compte en ligne créé pour " + client.Email);
        await Connecter(client);
        return RedirectToAction("Index", "Chambres");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deconnexion()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    private async Task Connecter(Client client)
    {
        List<Claim> infos = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, client.Id.ToString()),
            new Claim(ClaimTypes.Name, client.NomComplet),
            new Claim(ClaimTypes.Email, client.Email)
        };
        ClaimsIdentity identite = new ClaimsIdentity(infos, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identite));
    }
}
