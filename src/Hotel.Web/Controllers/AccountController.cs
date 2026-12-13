// ============================================================================================
//  Fichier      : Hotel.Web/Controllers/AccountController.cs
//  Responsable  : Othmane
//  Rôle         : Inscription, connexion, déconnexion et profil des clients.
//  À retenir    : Connexion par cookie : le ClientId est rangé dans les « claims » de l'utilisateur.
// ============================================================================================
using System.Security.Claims;
using Hotel.Core.Data;
using Hotel.Core.Entities;
using Hotel.Core.Services;
using Hotel.Web.Infrastructure;
using Hotel.Web.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Web.Controllers;

public class AccountController(HotelDbContext db, EmailQueue emails, HotelInfo hotel, ILogger<AccountController> log) : Controller
{
    [HttpGet]
    public IActionResult Register() => View(new RegisterViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);
        var email = vm.Email.Trim().ToLowerInvariant();
        var client = await db.Clients.FirstOrDefaultAsync(c => c.Email.ToLower() == email);
        if (client?.HasOnlineAccount == true)
        {
            ModelState.AddModelError(nameof(vm.Email), "Un compte existe déjà avec cet e-mail.");
            return View(vm);
        }
        // Un client déjà connu de la réception peut activer son compte en ligne.
        if (client == null)
        {
            client = new Client { Email = email };
            db.Clients.Add(client);
        }
        client.FirstName = vm.FirstName.Trim();
        client.LastName = vm.LastName.Trim();
        client.Phone = vm.Phone;
        client.City = vm.City;
        client.Nationality = vm.Nationality;
        client.IdDocument = vm.IdDocument;
        client.PasswordHash = PasswordHasher.Hash(vm.Password);
        await db.SaveChangesAsync();
        log.LogInformation("Compte client créé : {Email}", email);

        await emails.EnqueueAsync(EmailTemplates.Welcome(client, hotel));
        await SignInAsync(client, false);
        TempData["Success"] = "Votre compte a été créé. Bienvenue !";
        return RedirectToAction("Index", "Rooms");
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null) => View(new LoginViewModel { ReturnUrl = returnUrl });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);
        var email = vm.Email.Trim().ToLowerInvariant();
        var client = await db.Clients.FirstOrDefaultAsync(c => c.Email.ToLower() == email);
        if (client == null || !PasswordHasher.Verify(vm.Password, client.PasswordHash))
        {
            log.LogWarning("Échec de connexion pour {Email}", email);
            ModelState.AddModelError("", "E-mail ou mot de passe incorrect.");
            return View(vm);
        }
        await SignInAsync(client, vm.RememberMe);
        log.LogInformation("Connexion client {Email}", email);
        return Url.IsLocalUrl(vm.ReturnUrl) ? Redirect(vm.ReturnUrl) : RedirectToAction("Index", "Home");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    [Authorize, HttpGet]
    public async Task<IActionResult> Profile()
    {
        var c = await db.Clients.FindAsync(User.ClientId());
        if (c == null) return await ForceLogout();
        return View(new ProfileViewModel
        {
            FirstName = c.FirstName, LastName = c.LastName, Email = c.Email, Phone = c.Phone,
            Address = c.Address, City = c.City, Nationality = c.Nationality, IdDocument = c.IdDocument
        });
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileViewModel vm)
    {
        var c = await db.Clients.FindAsync(User.ClientId());
        if (c == null) return await ForceLogout();
        vm.Email = c.Email;
        if (!ModelState.IsValid) return View(vm);
        c.FirstName = vm.FirstName; c.LastName = vm.LastName; c.Phone = vm.Phone; c.Address = vm.Address;
        c.City = vm.City; c.Nationality = vm.Nationality; c.IdDocument = vm.IdDocument;
        await db.SaveChangesAsync();
        await SignInAsync(c, true);
        TempData["Success"] = "Profil mis à jour.";
        return RedirectToAction(nameof(Profile));
    }

    private async Task<IActionResult> ForceLogout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    private Task SignInAsync(Client c, bool persistent)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, c.Id.ToString()),
            new(ClaimTypes.Name, c.FullName),
            new(ClaimTypes.Email, c.Email),
            new(ClaimTypes.Role, "Client")
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
        return HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal,
            new AuthenticationProperties { IsPersistent = persistent });
    }
}
