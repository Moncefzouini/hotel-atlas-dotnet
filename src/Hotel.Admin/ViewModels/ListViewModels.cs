// ============================================================================================
//  Fichier      : Hotel.Admin/ViewModels/ListViewModels.cs
//  Responsable  : Houssam
//  Rôle         : Les ViewModels de chaque liste (employés, clients, chambres, réservations, paiements...).
//  À retenir    : BuildQuery() applique la recherche et les filtres de l'écran à la requête EF Core.
// ============================================================================================
using CommunityToolkit.Mvvm.ComponentModel;
using Hotel.Core.Data;
using Hotel.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Admin.ViewModels;

public static class FilterOptions
{
    public const string All = "Tous";
    public static List<string> Of<TEnum>() where TEnum : struct, Enum =>
        new[] { All }.Concat(Enum.GetNames<TEnum>()).ToList();
    public static bool TryGet<TEnum>(string? value, out TEnum result) where TEnum : struct, Enum =>
        Enum.TryParse(value, out result) && value != All;
}

public partial class UsersViewModel : PagedListViewModel<User>
{
    [ObservableProperty] private string roleFilter = FilterOptions.All;
    [ObservableProperty] private bool activeOnly;
    public List<string> Roles { get; } = FilterOptions.Of<UserRole>();

    partial void OnRoleFilterChanged(string value) => FilterChanged();
    partial void OnActiveOnlyChanged(bool value) => FilterChanged();

    protected override IQueryable<User> BuildQuery(HotelDbContext db)
    {
        var q = db.Users.AsQueryable();
        if (!string.IsNullOrWhiteSpace(Search))
            q = q.Where(u => u.Username.Contains(Search) || u.FullName.Contains(Search) || u.Email.Contains(Search));
        if (FilterOptions.TryGet<UserRole>(RoleFilter, out var role)) q = q.Where(u => u.Role == role);
        if (ActiveOnly) q = q.Where(u => u.IsActive);
        return q;
    }
    protected override IQueryable<User> DefaultSort(IQueryable<User> q) => q.OrderBy(u => u.FullName);
}

public partial class ClientsViewModel : PagedListViewModel<Client>
{
    public List<string> AccountOptions { get; } = new() { FilterOptions.All, "Avec compte en ligne", "Sans compte en ligne" };
    [ObservableProperty] private string accountFilter = FilterOptions.All;
    partial void OnAccountFilterChanged(string value) => FilterChanged();

    protected override IQueryable<Client> BuildQuery(HotelDbContext db)
    {
        var q = db.Clients.AsQueryable();
        if (!string.IsNullOrWhiteSpace(Search))
            q = q.Where(c => c.FirstName.Contains(Search) || c.LastName.Contains(Search) || c.Email.Contains(Search)
                             || (c.Phone != null && c.Phone.Contains(Search)) || (c.City != null && c.City.Contains(Search))
                             || (c.IdDocument != null && c.IdDocument.Contains(Search)));
        if (AccountFilter == AccountOptions[1]) q = q.Where(c => c.PasswordHash != null && c.PasswordHash != "");
        if (AccountFilter == AccountOptions[2]) q = q.Where(c => c.PasswordHash == null || c.PasswordHash == "");
        return q;
    }
    protected override IQueryable<Client> DefaultSort(IQueryable<Client> q) => q.OrderBy(c => c.LastName).ThenBy(c => c.FirstName);
}

public partial class RoomTypesViewModel : PagedListViewModel<RoomType>
{
    protected override IQueryable<RoomType> BuildQuery(HotelDbContext db)
    {
        var q = db.RoomTypes.Include(t => t.Rooms).AsQueryable();
        if (!string.IsNullOrWhiteSpace(Search))
            q = q.Where(t => t.Name.Contains(Search) || (t.Amenities != null && t.Amenities.Contains(Search)));
        return q;
    }
    protected override IQueryable<RoomType> DefaultSort(IQueryable<RoomType> q) => q.OrderBy(t => t.BasePrice);
}

public partial class RoomsViewModel : PagedListViewModel<Room>
{
    [ObservableProperty] private string statusFilter = FilterOptions.All;
    [ObservableProperty] private RoomType? typeFilter;
    [ObservableProperty] private List<RoomType> roomTypes = new();
    public List<string> Statuses { get; } = FilterOptions.Of<RoomStatus>();

    partial void OnStatusFilterChanged(string value) => FilterChanged();
    partial void OnTypeFilterChanged(RoomType? value) => FilterChanged();

    public async Task LoadTypesAsync()
    {
        await using var db = AppServices.CreateDb();
        var list = await db.RoomTypes.OrderBy(t => t.Name).AsNoTracking().ToListAsync();
        list.Insert(0, new RoomType { Id = 0, Name = "Tous les types" });
        RoomTypes = list;
        TypeFilter ??= list[0];
    }

    protected override IQueryable<Room> BuildQuery(HotelDbContext db)
    {
        var q = db.Rooms.Include(r => r.RoomType).AsQueryable();
        if (!string.IsNullOrWhiteSpace(Search))
            q = q.Where(r => r.Number.Contains(Search) || r.RoomType!.Name.Contains(Search) || (r.Notes != null && r.Notes.Contains(Search)));
        if (FilterOptions.TryGet<RoomStatus>(StatusFilter, out var st)) q = q.Where(r => r.Status == st);
        if (TypeFilter is { Id: > 0 }) q = q.Where(r => r.RoomTypeId == TypeFilter.Id);
        return q;
    }
    protected override IQueryable<Room> DefaultSort(IQueryable<Room> q) => q.OrderBy(r => r.Number);
}

public partial class ReservationsViewModel : PagedListViewModel<Reservation>
{
    [ObservableProperty] private string statusFilter = FilterOptions.All;
    [ObservableProperty] private string sourceFilter = FilterOptions.All;
    [ObservableProperty] private DateTime? fromDate;
    [ObservableProperty] private DateTime? toDate;
    public List<string> Statuses { get; } = FilterOptions.Of<ReservationStatus>();
    public List<string> Sources { get; } = FilterOptions.Of<ReservationSource>();

    partial void OnStatusFilterChanged(string value) => FilterChanged();
    partial void OnSourceFilterChanged(string value) => FilterChanged();
    partial void OnFromDateChanged(DateTime? value) => FilterChanged();
    partial void OnToDateChanged(DateTime? value) => FilterChanged();

    protected override IQueryable<Reservation> BuildQuery(HotelDbContext db)
    {
        var q = db.Reservations.Include(r => r.Client).Include(r => r.Room).ThenInclude(r => r!.RoomType)
            .Include(r => r.Payments).AsQueryable();
        if (!string.IsNullOrWhiteSpace(Search))
            q = q.Where(r => r.Reference.Contains(Search) || r.Client!.FirstName.Contains(Search)
                             || r.Client.LastName.Contains(Search) || r.Client.Email.Contains(Search) || r.Room!.Number.Contains(Search));
        if (FilterOptions.TryGet<ReservationStatus>(StatusFilter, out var st)) q = q.Where(r => r.Status == st);
        if (FilterOptions.TryGet<ReservationSource>(SourceFilter, out var src)) q = q.Where(r => r.Source == src);
        if (FromDate.HasValue) q = q.Where(r => r.CheckOut > FromDate.Value.Date);
        if (ToDate.HasValue) q = q.Where(r => r.CheckIn <= ToDate.Value.Date);
        return q;
    }
    protected override IQueryable<Reservation> DefaultSort(IQueryable<Reservation> q) => q.OrderByDescending(r => r.CheckIn);
}

public partial class PaymentsViewModel : PagedListViewModel<Payment>
{
    [ObservableProperty] private string methodFilter = FilterOptions.All;
    [ObservableProperty] private DateTime? fromDate;
    [ObservableProperty] private DateTime? toDate;
    [ObservableProperty] private decimal filteredTotal;
    public List<string> Methods { get; } = FilterOptions.Of<PaymentMethod>();

    partial void OnMethodFilterChanged(string value) => FilterChanged();
    partial void OnFromDateChanged(DateTime? value) => FilterChanged();
    partial void OnToDateChanged(DateTime? value) => FilterChanged();

    protected override IQueryable<Payment> BuildQuery(HotelDbContext db)
    {
        var q = db.Payments.Include(p => p.Reservation).ThenInclude(r => r!.Client).AsQueryable();
        if (!string.IsNullOrWhiteSpace(Search))
            q = q.Where(p => p.Reservation!.Reference.Contains(Search) || p.Reservation.Client!.LastName.Contains(Search)
                             || p.Reservation.Client.FirstName.Contains(Search) || (p.TransactionRef != null && p.TransactionRef.Contains(Search)));
        if (FilterOptions.TryGet<PaymentMethod>(MethodFilter, out var m)) q = q.Where(p => p.Method == m);
        if (FromDate.HasValue) q = q.Where(p => p.PaidAt >= FromDate.Value.Date);
        if (ToDate.HasValue) q = q.Where(p => p.PaidAt < ToDate.Value.Date.AddDays(1));
        return q;
    }
    protected override IQueryable<Payment> DefaultSort(IQueryable<Payment> q) => q.OrderByDescending(p => p.PaidAt);

    protected override async Task OnLoadedAsync(HotelDbContext db) =>
        FilteredTotal = await BuildQuery(db).SumAsync(p => p.Amount);
}

public partial class AlertsViewModel : PagedListViewModel<Alert>
{
    [ObservableProperty] private bool unreadOnly = true;
    [ObservableProperty] private string severityFilter = FilterOptions.All;
    public List<string> Severities { get; } = FilterOptions.Of<AlertSeverity>();

    partial void OnUnreadOnlyChanged(bool value) => FilterChanged();
    partial void OnSeverityFilterChanged(string value) => FilterChanged();

    protected override IQueryable<Alert> BuildQuery(HotelDbContext db)
    {
        var q = db.Alerts.Include(a => a.Reservation).AsQueryable();
        if (!string.IsNullOrWhiteSpace(Search)) q = q.Where(a => a.Message.Contains(Search) || a.Category.Contains(Search));
        if (UnreadOnly) q = q.Where(a => !a.IsRead);
        if (FilterOptions.TryGet<AlertSeverity>(SeverityFilter, out var s)) q = q.Where(a => a.Severity == s);
        return q;
    }
    protected override IQueryable<Alert> DefaultSort(IQueryable<Alert> q) =>
        q.OrderBy(a => a.IsRead).ThenByDescending(a => a.Severity).ThenByDescending(a => a.CreatedAt);
}

public partial class OutboxViewModel : PagedListViewModel<OutboxEmail>
{
    [ObservableProperty] private string statusFilter = FilterOptions.All;
    [ObservableProperty] private string smtpSummary = "";
    public List<string> Statuses { get; } = FilterOptions.Of<EmailStatus>();
    partial void OnStatusFilterChanged(string value) => FilterChanged();

    protected override IQueryable<OutboxEmail> BuildQuery(HotelDbContext db)
    {
        // Le corps HTML et la pièce jointe ne sont pas chargés pour la liste.
        var q = db.OutboxEmails.Select(m => new OutboxEmail
        {
            Id = m.Id, To = m.To, ToName = m.ToName, Subject = m.Subject, Status = m.Status, Attempts = m.Attempts,
            LastError = m.LastError, CreatedAt = m.CreatedAt, SentAt = m.SentAt, AttachmentName = m.AttachmentName,
            NextAttemptAt = m.NextAttemptAt
        });
        if (!string.IsNullOrWhiteSpace(Search))
            q = q.Where(m => m.To.Contains(Search) || m.Subject.Contains(Search) || m.ToName.Contains(Search));
        if (FilterOptions.TryGet<EmailStatus>(StatusFilter, out var st)) q = q.Where(m => m.Status == st);
        return q;
    }
    protected override IQueryable<OutboxEmail> DefaultSort(IQueryable<OutboxEmail> q) => q.OrderByDescending(m => m.Id);

    protected override async Task OnLoadedAsync(HotelDbContext db)
    {
        var s = await db.EmailSettings.AsNoTracking().FirstOrDefaultAsync() ?? new EmailSettings();
        SmtpSummary = string.IsNullOrWhiteSpace(s.Host)
            ? "Aucun serveur SMTP : les e-mails restent en attente."
            : $"Serveur {s.Host}:{s.Port} · compte {(string.IsNullOrWhiteSpace(s.Username) ? "aucun" : s.Username)} · mot de passe "
              + (s.CleanPassword.Length > 0 ? "enregistré" : "MANQUANT : les e-mails restent en attente");
    }
}

public partial class LogsViewModel : PagedListViewModel<LogEntry>
{
    public const string ErrorsOnly = "Erreurs et avertissements";
    public List<string> Levels { get; } = new() { FilterOptions.All, ErrorsOnly, "Information", "Warning", "Error", "Fatal" };
    public List<string> Applications { get; } = new() { FilterOptions.All, "admin", "web" };
    [ObservableProperty] private string levelFilter = FilterOptions.All;
    [ObservableProperty] private string appFilter = FilterOptions.All;
    partial void OnLevelFilterChanged(string value) => FilterChanged();
    partial void OnAppFilterChanged(string value) => FilterChanged();

    protected override IQueryable<LogEntry> BuildQuery(HotelDbContext db)
    {
        var q = db.Logs.AsQueryable();
        if (!string.IsNullOrWhiteSpace(Search))
            q = q.Where(l => l.Message.Contains(Search) || (l.Source != null && l.Source.Contains(Search)));
        if (LevelFilter == ErrorsOnly) q = q.Where(l => l.Level == "Warning" || l.Level == "Error" || l.Level == "Fatal");
        else if (LevelFilter != FilterOptions.All) q = q.Where(l => l.Level == LevelFilter);
        if (AppFilter != FilterOptions.All) q = q.Where(l => l.Application == AppFilter);
        return q;
    }
    protected override IQueryable<LogEntry> DefaultSort(IQueryable<LogEntry> q) => q.OrderByDescending(l => l.Id);
}
