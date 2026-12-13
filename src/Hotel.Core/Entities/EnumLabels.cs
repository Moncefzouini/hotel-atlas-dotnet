// ============================================================================================
//  Fichier      : Hotel.Core/Entities/EnumLabels.cs
//  Responsable  : Moncef Zouini
//  Rôle         : Libellés français des énumérations (ex. Confirmee -> « Confirmée »).
//  À retenir    : Toujours afficher x.Label() plutôt que le nom brut de l'enum.
// ============================================================================================
namespace Hotel.Core.Entities;

/// <summary>Libellés français (avec accents) des énumérations, pour l'affichage.</summary>
public static class EnumLabels
{
    private static readonly Dictionary<Enum, string> Labels = new()
    {
        [ReservationStatus.EnAttente] = "En attente",
        [ReservationStatus.Confirmee] = "Confirmée",
        [ReservationStatus.Arrivee] = "En séjour",
        [ReservationStatus.Partie] = "Terminée",
        [ReservationStatus.Annulee] = "Annulée",
        [RoomStatus.Disponible] = "Disponible",
        [RoomStatus.Maintenance] = "Maintenance",
        [RoomStatus.HorsService] = "Hors service",
        [PaymentMethod.Especes] = "Espèces",
        [PaymentMethod.Carte] = "Carte bancaire",
        [PaymentMethod.Virement] = "Virement",
        [PaymentMethod.EnLigne] = "Paiement en ligne",
        [ReservationSource.Guichet] = "Réception",
        [ReservationSource.EnLigne] = "Site web",
        [UserRole.Admin] = "Administrateur",
        [UserRole.Manager] = "Manager",
        [UserRole.Receptionniste] = "Réceptionniste",
        [AlertSeverity.Info] = "Info",
        [AlertSeverity.Attention] = "Attention",
        [AlertSeverity.Critique] = "Critique",
        [EmailStatus.EnAttente] = "En attente",
        [EmailStatus.Envoye] = "Envoyé",
        [EmailStatus.Echec] = "Échec",
    };

    public static string Label(this Enum value) => Labels.TryGetValue(value, out var l) ? l : value.ToString();
}
