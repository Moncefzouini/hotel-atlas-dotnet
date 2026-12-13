// ============================================================================================
//  Fichier      : tests/Hotel.Tests/ServiceTests.cs
//  Responsable  : Reda
//  Rôle         : Les 30 tests unitaires xUnit des règles métier, sur une base SQLite en mémoire.
//  À retenir    : Chaque test : préparer les données (Arrange), agir (Act), vérifier (Assert). Lancer : dotnet test.
// ============================================================================================
using Hotel.Core.Data;
using Hotel.Core.Entities;
using Hotel.Core.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Tests;

/// <summary>Base SQLite en mémoire : mêmes contraintes que la vraie base.</summary>
public sealed class TestDb : IDisposable
{
    private readonly SqliteConnection _conn = new("Data Source=:memory:");
    public HotelDbContext Db { get; }
    public RoomType Type { get; }
    public Room Room1 { get; }
    public Room Room2 { get; }
    public Client Client { get; }

    public TestDb()
    {
        _conn.Open();
        Db = new HotelDbContext(new DbContextOptionsBuilder<HotelDbContext>().UseSqlite(_conn).Options);
        Db.Database.EnsureCreated();
        Type = new RoomType { Name = "Double", Capacity = 2, BasePrice = 100 };
        Db.RoomTypes.Add(Type);
        Db.SaveChanges();
        Room1 = new Room { Number = "101", RoomTypeId = Type.Id };
        Room2 = new Room { Number = "102", RoomTypeId = Type.Id };
        Client = new Client { FirstName = "Test", LastName = "Client", Email = "t@test.ma" };
        Db.AddRange(Room1, Room2, Client);
        Db.SaveChanges();
    }

    /// <summary>Nouveau contexte sur la même base (comme une autre application).</summary>
    public HotelDbContext NewContext() => new(new DbContextOptionsBuilder<HotelDbContext>().UseSqlite(_conn).Options);

    public void Dispose() { Db.Dispose(); _conn.Dispose(); }
}

public class PricingTests
{
    [Fact]
    public void Total_uses_base_price_when_no_season()
    {
        var t = new RoomType { BasePrice = 100 };
        Assert.Equal(300, PricingService.Total(t, new DateTime(2026, 3, 1), new DateTime(2026, 3, 4)));
    }

    [Fact]
    public void Seasonal_rate_applies_only_inside_period()
    {
        var t = new RoomType { BasePrice = 100 };
        t.SeasonalRates.Add(new SeasonalRate { Name = "Été", StartDate = new DateTime(2026, 7, 1), EndDate = new DateTime(2026, 7, 31), PricePerNight = 150 });
        // nuits du 30/06 (standard), 01/07 et 02/07 (saison)
        var nights = PricingService.Breakdown(t, new DateTime(2026, 6, 30), new DateTime(2026, 7, 3));
        Assert.Equal(3, nights.Count);
        Assert.Equal(new[] { 100m, 150m, 150m }, nights.Select(n => n.Price));
    }

    [Fact]
    public void Most_specific_season_wins()
    {
        var t = new RoomType { BasePrice = 100 };
        t.SeasonalRates.Add(new SeasonalRate { Name = "Été", StartDate = new DateTime(2026, 7, 1), EndDate = new DateTime(2026, 8, 31), PricePerNight = 150 });
        t.SeasonalRates.Add(new SeasonalRate { Name = "Festival", StartDate = new DateTime(2026, 7, 10), EndDate = new DateTime(2026, 7, 12), PricePerNight = 300 });
        Assert.Equal(300, PricingService.Total(t, new DateTime(2026, 7, 11), new DateTime(2026, 7, 12)));
    }
}

public class ReservationServiceTests
{
    private static readonly DateTime D = DateTime.Today.AddDays(10);

    [Fact]
    public async Task Create_computes_total_and_reference()
    {
        using var t = new TestDb();
        var r = await new ReservationService(t.Db).CreateAsync(t.Client.Id, t.Room1.Id, D, D.AddDays(2), 2, 0, ReservationSource.Guichet);
        Assert.Equal(200, r.TotalAmount);
        Assert.StartsWith("RES-", r.Reference);
        Assert.Equal(ReservationStatus.EnAttente, r.Status);
    }

    [Fact]
    public async Task Online_reservation_is_confirmed()
    {
        using var t = new TestDb();
        var r = await new ReservationService(t.Db).CreateAsync(t.Client.Id, t.Room1.Id, D, D.AddDays(1), 1, 0, ReservationSource.EnLigne);
        Assert.Equal(ReservationStatus.Confirmee, r.Status);
    }

    [Fact]
    public async Task Overlapping_reservation_is_refused()
    {
        using var t = new TestDb();
        var s = new ReservationService(t.Db);
        await s.CreateAsync(t.Client.Id, t.Room1.Id, D, D.AddDays(3), 1, 0, ReservationSource.Guichet);
        await Assert.ThrowsAsync<BusinessException>(() =>
            s.CreateAsync(t.Client.Id, t.Room1.Id, D.AddDays(2), D.AddDays(4), 1, 0, ReservationSource.Guichet));
    }

    [Fact]
    public async Task Back_to_back_reservations_are_allowed()
    {
        using var t = new TestDb();
        var s = new ReservationService(t.Db);
        await s.CreateAsync(t.Client.Id, t.Room1.Id, D, D.AddDays(3), 1, 0, ReservationSource.Guichet);
        var second = await s.CreateAsync(t.Client.Id, t.Room1.Id, D.AddDays(3), D.AddDays(5), 1, 0, ReservationSource.Guichet);
        Assert.NotEqual(0, second.Id);
    }

    [Fact]
    public async Task Cancelled_reservation_frees_the_room()
    {
        using var t = new TestDb();
        var s = new ReservationService(t.Db);
        var r = await s.CreateAsync(t.Client.Id, t.Room1.Id, D, D.AddDays(3), 1, 0, ReservationSource.Guichet);
        Assert.False(await s.IsRoomAvailableAsync(t.Room1.Id, D, D.AddDays(1)));
        await s.ChangeStatusAsync(r.Id, ReservationStatus.Annulee);
        Assert.True(await s.IsRoomAvailableAsync(t.Room1.Id, D, D.AddDays(1)));
    }

    [Fact]
    public async Task Available_rooms_excludes_booked_and_maintenance()
    {
        using var t = new TestDb();
        var s = new ReservationService(t.Db);
        await s.CreateAsync(t.Client.Id, t.Room1.Id, D, D.AddDays(2), 1, 0, ReservationSource.Guichet);
        Assert.Single(await s.GetAvailableRoomsAsync(D, D.AddDays(2)));
        t.Room2.Status = RoomStatus.Maintenance;
        await t.Db.SaveChangesAsync();
        Assert.Empty(await s.GetAvailableRoomsAsync(D, D.AddDays(2)));
    }

    [Fact]
    public async Task Capacity_is_enforced()
    {
        using var t = new TestDb();
        await Assert.ThrowsAsync<BusinessException>(() =>
            new ReservationService(t.Db).CreateAsync(t.Client.Id, t.Room1.Id, D, D.AddDays(1), 2, 1, ReservationSource.Guichet));
    }

    [Theory]
    [InlineData(ReservationStatus.EnAttente, ReservationStatus.Confirmee, true)]
    [InlineData(ReservationStatus.Confirmee, ReservationStatus.Arrivee, true)]
    [InlineData(ReservationStatus.Arrivee, ReservationStatus.Partie, true)]
    [InlineData(ReservationStatus.Partie, ReservationStatus.Annulee, false)]
    [InlineData(ReservationStatus.Annulee, ReservationStatus.Confirmee, false)]
    [InlineData(ReservationStatus.EnAttente, ReservationStatus.Partie, false)]
    public void Status_transitions(ReservationStatus from, ReservationStatus to, bool expected) =>
        Assert.Equal(expected, ReservationService.CanTransition(from, to));

    [Fact]
    public async Task Payment_cannot_exceed_balance()
    {
        using var t = new TestDb();
        var s = new ReservationService(t.Db);
        var r = await s.CreateAsync(t.Client.Id, t.Room1.Id, D, D.AddDays(2), 1, 0, ReservationSource.Guichet);
        await s.AddPaymentAsync(r.Id, 150, PaymentMethod.Carte);
        await Assert.ThrowsAsync<BusinessException>(() => s.AddPaymentAsync(r.Id, 60, PaymentMethod.Carte));
        var full = await s.GetFullAsync(r.Id);
        Assert.Equal(50, full!.Balance);
    }

    [Fact]
    public void Invalid_dates_are_rejected()
    {
        Assert.Throws<BusinessException>(() => ReservationService.ValidateDates(D, D));
        Assert.Throws<BusinessException>(() => ReservationService.ValidateDates(DateTime.Today.AddDays(-1), DateTime.Today.AddDays(1)));
    }
}

public class DocumentTests
{
    [Fact]
    public async Task Voucher_pdf_and_qr_are_generated()
    {
        using var t = new TestDb();
        var s = new ReservationService(t.Db);
        var r = await s.CreateAsync(t.Client.Id, t.Room1.Id, DateTime.Today.AddDays(5), DateTime.Today.AddDays(7), 1, 0, ReservationSource.Guichet);
        var full = (await s.GetFullAsync(r.Id))!;
        var pdf = PdfService.GenerateVoucher(full, new HotelInfo());
        Assert.True(pdf.Length > 1000);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(pdf, 0, 4));
        var png = QrCodeService.ForReservation(full, new HotelInfo());
        Assert.Equal(new byte[] { 137, 80, 78, 71 }, png.Take(4));
    }

    [Fact]
    public async Task Clients_export_then_import_round_trip()
    {
        using var t = new TestDb();
        var dir = Directory.CreateTempSubdirectory();
        foreach (var ext in new[] { ".xlsx", ".csv" })
        {
            var path = Path.Combine(dir.FullName, "clients" + ext);
            var rows = new[] { new Client { FirstName = "Ali", LastName = "Naciri", Email = $"ali{ext.Trim('.')}@test.ma", City = "Fès" } };
            DataExchangeService.Export(path, rows, new ExportColumn<Client>[]
            {
                new("Prénom", c => c.FirstName), new("Nom", c => c.LastName), new("Email", c => c.Email), new("Ville", c => c.City)
            });
            var report = await DataExchangeService.ImportClientsAsync(t.Db, path);
            Assert.Equal(1, report.Created);
            Assert.True(await t.Db.Clients.AnyAsync(c => c.Email == rows[0].Email && c.City == "Fès"));
        }
        dir.Delete(true);
    }

    [Fact]
    public void Password_hash_roundtrip()
    {
        var h = PasswordHasher.Hash("Secret@123");
        Assert.True(PasswordHasher.Verify("Secret@123", h));
        Assert.False(PasswordHasher.Verify("wrong", h));
    }
}

public class OutboxTests
{
    private static EmailMessage Msg() => new("c@test.ma", "Client", "Sujet", "<p>x</p>",
        new[] { new EmailAttachment("bon.pdf", new byte[] { 1, 2, 3 }) });

    [Fact]
    public async Task Enqueue_stores_message_with_attachment_in_database()
    {
        using var t = new TestDb();
        var queue = new EmailQueue(t.NewContext);
        await queue.EnqueueAsync(Msg());
        var m = Assert.Single(t.NewContext().OutboxEmails.ToList());
        Assert.Equal(EmailStatus.EnAttente, m.Status);
        Assert.Equal("bon.pdf", m.AttachmentName);
        Assert.Equal(new byte[] { 1, 2, 3 }, m.AttachmentData);
    }

    [Fact]
    public async Task Incomplete_smtp_settings_keep_messages_pending()
    {
        using var t = new TestDb();
        t.Db.EmailSettings.Add(new EmailSettings { Host = "smtp.gmail.com", Username = "x@gmail.com", Password = "" });
        t.Db.SaveChanges();
        var queue = new EmailQueue(t.NewContext);
        await queue.EnqueueAsync(Msg());
        Assert.Equal(0, await queue.ProcessDueAsync());
        var m = Assert.Single(t.NewContext().OutboxEmails.ToList());
        Assert.Equal(EmailStatus.EnAttente, m.Status);
        Assert.Equal(0, m.Attempts);
    }

    [Fact]
    public async Task Failed_send_is_retried_then_marked_as_failure()
    {
        using var t = new TestDb();
        // Port fermé : la connexion échoue immédiatement.
        t.Db.EmailSettings.Add(new EmailSettings { Host = "127.0.0.1", Port = 1, UseSsl = false });
        t.Db.SaveChanges();
        var queue = new EmailQueue(t.NewContext);
        await queue.EnqueueAsync(Msg());
        for (var i = 0; i < EmailQueue.MaxAttempts; i++)
        {
            await queue.ProcessDueAsync();
            t.NewContext().OutboxEmails.ExecuteUpdate(s => s.SetProperty(m => m.NextAttemptAt, DateTime.Now.AddMinutes(-1)));
        }
        var m = Assert.Single(t.NewContext().OutboxEmails.ToList());
        Assert.Equal(EmailStatus.Echec, m.Status);
        Assert.Equal(EmailQueue.MaxAttempts, m.Attempts);
        Assert.False(string.IsNullOrEmpty(m.LastError));

        await queue.RetryAsync(m.Id);
        m = t.NewContext().OutboxEmails.Single();
        Assert.Equal(EmailStatus.EnAttente, m.Status);
        Assert.Equal(0, m.Attempts);
    }
}

public class RoomImageTests
{
    [Theory]
    [InlineData("Chambre Simple")]
    [InlineData("Chambre Double")]
    [InlineData("Chambre Familiale")]
    [InlineData("Suite Junior")]
    [InlineData("Suite Royale")]
    public void Each_room_type_has_two_jpeg_illustrations(string type)
    {
        foreach (var i in new[] { 0, 1 })
        {
            var data = RoomImages.For(type, i);
            Assert.NotNull(data);
            Assert.True(data!.Length > 10_000);
            Assert.Equal(new byte[] { 0xFF, 0xD8 }, data[..2]);   // en-tête JPEG
        }
    }

    [Fact]
    public async Task Seeder_fills_an_empty_database_with_photos()
    {
        // Base vide (sans les données de TestDb) : le seeder doit tout créer lui-même.
        using var conn = new SqliteConnection("Data Source=:memory:");
        conn.Open();
        HotelDbContext NewDb() => new(new DbContextOptionsBuilder<HotelDbContext>().UseSqlite(conn).Options);
        await DbSeeder.InitializeAsync(NewDb());

        var db = NewDb();
        Assert.Equal(3, db.Users.Count());
        Assert.Equal(11, db.RoomTypes.Count());
        Assert.Equal(36, db.Rooms.Count());
        Assert.Equal(22, db.RoomTypeImages.Count());
        Assert.All(db.RoomTypeImages.ToList(), i => Assert.Equal("image/jpeg", i.ContentType));
        Assert.True(db.Reservations.Any());

        // Un second démarrage ne crée aucun doublon.
        await DbSeeder.InitializeAsync(NewDb());
        Assert.Equal(11, NewDb().RoomTypes.Count());
        Assert.Equal(36, NewDb().Rooms.Count());
    }
}
