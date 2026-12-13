// ============================================================================================
//  Fichier      : Hotel.Web/Infrastructure/Infrastructure.cs
//  Responsable  : Reda
//  Rôle         : Tâche de fond du site qui envoie les e-mails + petit utilitaire ClientId().
//  À retenir    : EmailBackgroundService démarre avec le site et vide la boîte d'envoi.
// ============================================================================================
using System.Security.Claims;
using Hotel.Core.Services;

namespace Hotel.Web.Infrastructure;

/// <summary>Service hébergé qui dépile la file d'e-mails en arrière-plan (envoi asynchrone).</summary>
public class EmailBackgroundService(EmailQueue queue) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken) => queue.RunAsync(stoppingToken);
}

public static class ClaimsExtensions
{
    public static int ClientId(this ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
}
