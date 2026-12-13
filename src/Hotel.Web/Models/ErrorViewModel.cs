// ============================================================================================
//  Fichier      : Hotel.Web/Models/ErrorViewModel.cs
//  Responsable  : Othmane
//  Rôle         : Modèle de la page d'erreur.
//  À retenir    : Généré par le modèle de projet MVC.
// ============================================================================================
namespace Hotel.Web.Models;

public class ErrorViewModel
{
    public string? RequestId { get; set; }

    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}
