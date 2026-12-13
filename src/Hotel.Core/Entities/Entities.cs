// ============================================================================================
//  Fichier      : Hotel.Core/Entities/Entities.cs
//  Responsable  : Moncef Zouini
//  Rôle         : Les classes du modèle : chaque classe devient une table SQL Server (approche code-first).
//  À retenir    : Reservation est au centre : un Client + une Room + des dates + un statut + des Payments.
// ============================================================================================
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Hotel.Core.Entities;

public enum UserRole { Admin, Manager, Receptionniste }
public enum RoomStatus { Disponible, Maintenance, HorsService }
public enum ReservationStatus { EnAttente, Confirmee, Arrivee, Partie, Annulee }
public enum PaymentMethod { Especes, Carte, Virement, EnLigne }
public enum ReservationSource { Guichet, EnLigne }
public enum AlertSeverity { Info, Attention, Critique }

/// <summary>Employé / utilisateur du back-office.</summary>
public class User
{
    public int Id { get; set; }
    [Required, MaxLength(50)] public string Username { get; set; } = "";
    [Required, MaxLength(100)] public string FullName { get; set; } = "";
    [Required, MaxLength(150), EmailAddress] public string Email { get; set; } = "";
    [MaxLength(30)] public string? Phone { get; set; }
    [Required] public string PasswordHash { get; set; } = "";
    public UserRole Role { get; set; } = UserRole.Receptionniste;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? LastLoginAt { get; set; }
}

/// <summary>Client de l'hôtel. PasswordHash est renseigné s'il possède un compte front-office.</summary>
public class Client
{
    public int Id { get; set; }
    [Required, MaxLength(60)] public string FirstName { get; set; } = "";
    [Required, MaxLength(60)] public string LastName { get; set; } = "";
    [Required, MaxLength(150), EmailAddress] public string Email { get; set; } = "";
    [MaxLength(30)] public string? Phone { get; set; }
    [MaxLength(200)] public string? Address { get; set; }
    [MaxLength(60)] public string? City { get; set; }
    [MaxLength(60)] public string? Nationality { get; set; }
    [MaxLength(30)] public string? IdDocument { get; set; }
    public string? PasswordHash { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public List<Reservation> Reservations { get; set; } = new();

    [NotMapped] public string FullName => $"{FirstName} {LastName}";
    [NotMapped] public bool HasOnlineAccount => !string.IsNullOrEmpty(PasswordHash);
}

public class RoomType
{
    public int Id { get; set; }
    [Required, MaxLength(60)] public string Name { get; set; } = "";
    [MaxLength(1000)] public string? Description { get; set; }
    [Range(1, 20)] public int Capacity { get; set; } = 2;
    [Range(0, 1_000_000)] public decimal BasePrice { get; set; }
    [MaxLength(500)] public string? Amenities { get; set; }
    [Range(0, 10000)] public int SizeM2 { get; set; }

    public List<Room> Rooms { get; set; } = new();
    public List<RoomTypeImage> Images { get; set; } = new();
    public List<SeasonalRate> SeasonalRates { get; set; } = new();
}

public class RoomTypeImage
{
    public int Id { get; set; }
    public int RoomTypeId { get; set; }
    public RoomType? RoomType { get; set; }
    [MaxLength(200)] public string FileName { get; set; } = "";
    [MaxLength(50)] public string ContentType { get; set; } = "image/jpeg";
    public byte[] Data { get; set; } = Array.Empty<byte>();
    public bool IsMain { get; set; }
}

/// <summary>Tarif saisonnier : remplace le prix de base pour les nuits comprises dans [StartDate, EndDate].</summary>
public class SeasonalRate
{
    public int Id { get; set; }
    public int RoomTypeId { get; set; }
    public RoomType? RoomType { get; set; }
    [Required, MaxLength(60)] public string Name { get; set; } = "";
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    [Range(0, 1_000_000)] public decimal PricePerNight { get; set; }
}

public class Room
{
    public int Id { get; set; }
    [Required, MaxLength(10)] public string Number { get; set; } = "";
    public int Floor { get; set; }
    public int RoomTypeId { get; set; }
    public RoomType? RoomType { get; set; }
    public RoomStatus Status { get; set; } = RoomStatus.Disponible;
    [MaxLength(300)] public string? Notes { get; set; }

    public List<Reservation> Reservations { get; set; } = new();
}

public class Reservation
{
    public int Id { get; set; }
    [Required, MaxLength(30)] public string Reference { get; set; } = "";
    public int ClientId { get; set; }
    public Client? Client { get; set; }
    public int RoomId { get; set; }
    public Room? Room { get; set; }
    public DateTime CheckIn { get; set; }
    public DateTime CheckOut { get; set; }
    [Range(1, 20)] public int Adults { get; set; } = 1;
    [Range(0, 20)] public int Children { get; set; }
    public decimal TotalAmount { get; set; }
    public ReservationStatus Status { get; set; } = ReservationStatus.EnAttente;
    public ReservationSource Source { get; set; } = ReservationSource.Guichet;
    [MaxLength(500)] public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public int? CreatedByUserId { get; set; }
    public User? CreatedBy { get; set; }

    public List<Payment> Payments { get; set; } = new();

    [NotMapped] public int Nights => Math.Max(0, (CheckOut.Date - CheckIn.Date).Days);
    [NotMapped] public decimal PaidAmount => Payments.Sum(p => p.Amount);
    [NotMapped] public decimal Balance => TotalAmount - PaidAmount;
}

public class Payment
{
    public int Id { get; set; }
    public int ReservationId { get; set; }
    public Reservation? Reservation { get; set; }
    public decimal Amount { get; set; }
    public DateTime PaidAt { get; set; } = DateTime.Now;
    public PaymentMethod Method { get; set; } = PaymentMethod.Especes;
    [MaxLength(60)] public string? TransactionRef { get; set; }
    [MaxLength(300)] public string? Notes { get; set; }
}

public class Alert
{
    public int Id { get; set; }
    /// <summary>Clé unique pour éviter de générer deux fois la même alerte.</summary>
    [Required, MaxLength(100)] public string Key { get; set; } = "";
    [MaxLength(60)] public string Category { get; set; } = "";
    [Required, MaxLength(500)] public string Message { get; set; } = "";
    public AlertSeverity Severity { get; set; } = AlertSeverity.Info;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public bool IsRead { get; set; }
    public int? ReservationId { get; set; }
    public Reservation? Reservation { get; set; }
}

public enum EmailStatus { EnAttente, Envoye, Echec }

/// <summary>Paramètres SMTP, communs au back-office et au site (une seule ligne, Id = 1).</summary>
public class EmailSettings
{
    [DatabaseGenerated(DatabaseGeneratedOption.None)] public int Id { get; set; } = 1;
    [MaxLength(150)] public string? Host { get; set; }
    [Range(1, 65535)] public int Port { get; set; } = 587;
    public bool UseSsl { get; set; } = true;
    [MaxLength(150)] public string? Username { get; set; }
    [MaxLength(200)] public string? Password { get; set; }
    [Required, MaxLength(150), EmailAddress] public string FromAddress { get; set; } = "no-reply@hotel-atlas.ma";
    [Required, MaxLength(100)] public string FromName { get; set; } = "Hôtel Atlas";

    /// <summary>Mot de passe sans espaces (Google l'affiche par groupes de 4 lettres).</summary>
    [NotMapped] public string CleanPassword => (Password ?? "").Replace(" ", "");
    /// <summary>Vrai si le serveur et, quand un identifiant est donné, le mot de passe sont renseignés.</summary>
    [NotMapped] public bool IsComplete => !string.IsNullOrWhiteSpace(Host)
                                          && (string.IsNullOrWhiteSpace(Username) || CleanPassword.Length > 0);
}

/// <summary>E-mail à envoyer (boîte d'envoi) : il reste en base jusqu'à son envoi, puis comme historique.</summary>
public class OutboxEmail
{
    public int Id { get; set; }
    [Required, MaxLength(150)] public string To { get; set; } = "";
    [MaxLength(150)] public string ToName { get; set; } = "";
    [Required, MaxLength(300)] public string Subject { get; set; } = "";
    public string HtmlBody { get; set; } = "";
    [MaxLength(200)] public string? AttachmentName { get; set; }
    [MaxLength(100)] public string? AttachmentType { get; set; }
    public byte[]? AttachmentData { get; set; }
    public EmailStatus Status { get; set; } = EmailStatus.EnAttente;
    public int Attempts { get; set; }
    public DateTime NextAttemptAt { get; set; } = DateTime.Now;
    [MaxLength(1000)] public string? LastError { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? SentAt { get; set; }
}

/// <summary>Ligne du journal applicatif (Serilog), écrite par les deux applications.</summary>
public class LogEntry
{
    public long Id { get; set; }
    public DateTime Timestamp { get; set; }
    [Required, MaxLength(12)] public string Level { get; set; } = "";
    [Required, MaxLength(10)] public string Application { get; set; } = "";
    [MaxLength(200)] public string? Source { get; set; }
    public string Message { get; set; } = "";
    public string? Exception { get; set; }
}
