using System.IO.Compression;
using Hotel.Core.Entities;
using Hotel.Core.Services;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace Hotel.Core.Data;

/// <summary>Crée la base si besoin et insère un jeu de données de démonstration.</summary>
public static class DbSeeder
{
    public static async Task InitializeAsync(HotelDbContext db, bool seedDemoData = true)
    {
        await db.Database.EnsureCreatedAsync();
        await SchemaUpdater.AddMissingTablesAsync(db);
        await LocalDataImporter.EnsureEmailSettingsAsync(db);
        // Journaux : on garde 30 jours.
        var limit = DateTime.Now.AddDays(-30);
        await db.Logs.Where(l => l.Timestamp < limit).ExecuteDeleteAsync();
        if (await db.Users.AnyAsync())
        {
            await RoomImages.ReplacePlaceholdersAsync(db);
            return;
        }

        // Base SQL Server neuve : on reprend les données de l'ancienne base SQLite si elle existe.
        if (await SqliteImporter.TryImportAsync(db, DbConfig.LegacySqliteFile)) return;

        Log.Information("Initialisation de la base de données avec les données de démonstration");
        db.Users.AddRange(
            new User { Username = "admin", FullName = "Administrateur", Email = "admin@hotel-atlas.ma", Role = UserRole.Admin, PasswordHash = PasswordHasher.Hash("Admin@123") },
            new User { Username = "manager", FullName = "Salma Bennani", Email = "manager@hotel-atlas.ma", Role = UserRole.Manager, PasswordHash = PasswordHasher.Hash("Manager@123") },
            new User { Username = "reception", FullName = "Youssef Alami", Email = "reception@hotel-atlas.ma", Role = UserRole.Receptionniste, PasswordHash = PasswordHasher.Hash("Recep@123") });
        await db.SaveChangesAsync();
        if (!seedDemoData) return;

        var year = DateTime.Today.Year;
        var types = new[]
        {
            new RoomType { Name = "Chambre Simple", Capacity = 1, BasePrice = 450, SizeM2 = 18, Amenities = "Wi-Fi, TV, Climatisation, Douche",
                Description = "Chambre confortable pour une personne, idéale pour les voyages d'affaires." },
            new RoomType { Name = "Chambre Double", Capacity = 2, BasePrice = 700, SizeM2 = 24, Amenities = "Wi-Fi, TV, Climatisation, Minibar, Baignoire",
                Description = "Chambre spacieuse avec un grand lit double et vue sur la ville." },
            new RoomType { Name = "Chambre Familiale", Capacity = 4, BasePrice = 1100, SizeM2 = 36, Amenities = "Wi-Fi, TV, Climatisation, Minibar, 2 lits doubles",
                Description = "Parfaite pour les familles : deux lits doubles et un coin salon." },
            new RoomType { Name = "Suite Junior", Capacity = 3, BasePrice = 1600, SizeM2 = 45, Amenities = "Wi-Fi, TV, Salon, Machine à café, Balcon",
                Description = "Suite élégante avec salon séparé et balcon privé." },
            new RoomType { Name = "Suite Royale", Capacity = 4, BasePrice = 3200, SizeM2 = 80, Amenities = "Wi-Fi, 2 TV, Salon, Jacuzzi, Terrasse, Service majordome",
                Description = "Notre suite la plus prestigieuse, avec terrasse panoramique et jacuzzi." },
        };
        var colors = new (byte, byte, byte, byte, byte, byte)[]
        {
            (93, 140, 174, 230, 240, 250), (31, 58, 95, 196, 160, 98), (46, 125, 50, 200, 230, 201),
            (123, 31, 162, 240, 200, 250), (191, 144, 0, 60, 40, 10)
        };
        for (var i = 0; i < types.Length; i++)
        {
            var c = colors[i];
            types[i].Images.Add(RoomImages.For(types[i].Name, 0) is { } main
                ? new RoomTypeImage { FileName = "chambre.jpg", ContentType = "image/jpeg", IsMain = true, Data = main }
                : new RoomTypeImage { FileName = "photo1.png", ContentType = "image/png", IsMain = true,
                    Data = PlaceholderImage(640, 400, c.Item1, c.Item2, c.Item3, c.Item4, c.Item5, c.Item6) });
            types[i].Images.Add(RoomImages.For(types[i].Name, 1) is { } second
                ? new RoomTypeImage { FileName = "vue-2.jpg", ContentType = "image/jpeg", Data = second }
                : new RoomTypeImage { FileName = "photo2.png", ContentType = "image/png",
                    Data = PlaceholderImage(640, 400, c.Item4, c.Item5, c.Item6, c.Item1, c.Item2, c.Item3) });
            foreach (var y in new[] { year, year + 1 })
            {
                types[i].SeasonalRates.Add(new SeasonalRate { Name = $"Haute saison été {y}", StartDate = new DateTime(y, 7, 1), EndDate = new DateTime(y, 8, 31), PricePerNight = types[i].BasePrice * 1.3m });
                types[i].SeasonalRates.Add(new SeasonalRate { Name = $"Fêtes de fin d'année {y}", StartDate = new DateTime(y, 12, 20), EndDate = new DateTime(y + 1, 1, 3), PricePerNight = types[i].BasePrice * 1.5m });
            }
        }
        db.RoomTypes.AddRange(types);
        await db.SaveChangesAsync();

        var rooms = new List<Room>();
        var plan = new[] { (1, 0, 4), (1, 1, 4), (2, 1, 3), (2, 2, 3), (3, 2, 2), (3, 3, 3), (4, 4, 2) };
        var counters = new Dictionary<int, int>();
        foreach (var (floor, typeIdx, count) in plan)
            for (var k = 0; k < count; k++)
            {
                counters[floor] = counters.GetValueOrDefault(floor) + 1;
                rooms.Add(new Room { Number = $"{floor}{counters[floor]:00}", Floor = floor, RoomTypeId = types[typeIdx].Id });
            }
        rooms[5].Status = RoomStatus.Maintenance; rooms[5].Notes = "Remplacement de la climatisation";
        db.Rooms.AddRange(rooms);

        var names = new[]
        {
            ("Amine", "El Idrissi", "Casablanca", "Marocaine"), ("Sara", "Benjelloun", "Rabat", "Marocaine"),
            ("Mehdi", "Tazi", "Fès", "Marocaine"), ("Nadia", "Chraibi", "Marrakech", "Marocaine"),
            ("Julien", "Martin", "Lyon", "Française"), ("Laura", "García", "Madrid", "Espagnole"),
            ("Omar", "Berrada", "Tanger", "Marocaine"), ("Imane", "Fassi", "Agadir", "Marocaine"),
            ("Karim", "Lahlou", "Casablanca", "Marocaine"), ("Emma", "Schmidt", "Berlin", "Allemande"),
            ("Hamza", "Ouazzani", "Meknès", "Marocaine"), ("Lina", "Kettani", "Oujda", "Marocaine"),
        };
        var clients = names.Select((n, i) => new Client
        {
            FirstName = n.Item1, LastName = n.Item2, City = n.Item3, Nationality = n.Item4,
            Email = $"{Strip(n.Item1)}.{Strip(n.Item2)}@exemple.com".ToLowerInvariant(),
            Phone = $"+212 6 {10 + i:00} {20 + i:00} {30 + i:00} {40 + i:00}",
            IdDocument = $"{(char)('A' + i)}{(char)('B' + i % 5)}{123456 + i * 731}",
            CreatedAt = DateTime.Today.AddDays(-120 + i * 7)
        }).ToList();
        clients.Add(new Client { FirstName = "Client", LastName = "Démo", Email = "client@demo.ma", Phone = "+212 6 00 00 00 00",
            City = "Casablanca", Nationality = "Marocaine", PasswordHash = PasswordHasher.Hash("Client@123") });
        db.Clients.AddRange(clients);
        await db.SaveChangesAsync();

        // Réservations : passé, présent et futur, sans chevauchement par chambre.
        var rnd = new Random(42);
        var admin = await db.Users.FirstAsync();
        var reservations = new List<Reservation>();
        foreach (var room in rooms.Where(r => r.Status == RoomStatus.Disponible))
        {
            var type = types.First(t => t.Id == room.RoomTypeId);
            var day = DateTime.Today.AddDays(-150 + rnd.Next(0, 10));
            while (day < DateTime.Today.AddDays(40))
            {
                var nights = rnd.Next(1, 6);
                var checkIn = day; var checkOut = day.AddDays(nights);
                var client = clients[rnd.Next(clients.Count)];
                ReservationStatus status;
                if (checkOut < DateTime.Today) status = rnd.Next(10) == 0 ? ReservationStatus.Annulee : ReservationStatus.Partie;
                else if (checkIn <= DateTime.Today) status = ReservationStatus.Arrivee;
                else status = rnd.Next(4) == 0 ? ReservationStatus.EnAttente : ReservationStatus.Confirmee;
                var res = new Reservation
                {
                    Reference = ReservationService.NewReference(), ClientId = client.Id, RoomId = room.Id,
                    CheckIn = checkIn, CheckOut = checkOut, Adults = Math.Min(type.Capacity, rnd.Next(1, 3)),
                    TotalAmount = PricingService.Total(type, checkIn, checkOut), Status = status,
                    Source = rnd.Next(3) == 0 ? ReservationSource.EnLigne : ReservationSource.Guichet,
                    CreatedAt = checkIn.AddDays(-rnd.Next(3, 30)), CreatedByUserId = admin.Id
                };
                if (status == ReservationStatus.Partie)
                    res.Payments.Add(new Payment { Amount = res.TotalAmount, PaidAt = checkOut.AddHours(11), Method = (PaymentMethod)rnd.Next(4) });
                else if (status is ReservationStatus.Arrivee or ReservationStatus.Confirmee && rnd.Next(2) == 0)
                    res.Payments.Add(new Payment { Amount = Math.Round(res.TotalAmount * 0.3m, 2), PaidAt = res.CreatedAt.AddHours(1), Method = PaymentMethod.Carte, TransactionRef = $"TX{rnd.Next(100000, 999999)}" });
                reservations.Add(res);
                day = checkOut.AddDays(rnd.Next(0, 6));
            }
        }
        db.Reservations.AddRange(reservations);
        await db.SaveChangesAsync();
        Log.Information("Données de démonstration : {Rooms} chambres, {Clients} clients, {Res} réservations",
            rooms.Count, clients.Count, reservations.Count);
    }

    private static string Strip(string s) => DataExchangeService.Normalize(s);

    /// <summary>Génère une image PNG en dégradé (photo d'exemple) sans dépendance graphique.</summary>
    public static byte[] PlaceholderImage(int w, int h, byte r1, byte g1, byte b1, byte r2, byte g2, byte b2)
    {
        var raw = new byte[h * (w * 3 + 1)];
        for (var y = 0; y < h; y++)
        {
            var row = y * (w * 3 + 1);
            raw[row] = 0;
            for (var x = 0; x < w; x++)
            {
                var t = (x / (double)w + y / (double)h) / 2;
                var stripe = ((x + y) / 40) % 2 == 0 ? 1.0 : 0.94;
                raw[row + 1 + x * 3] = (byte)((r1 + (r2 - r1) * t) * stripe);
                raw[row + 2 + x * 3] = (byte)((g1 + (g2 - g1) * t) * stripe);
                raw[row + 3 + x * 3] = (byte)((b1 + (b2 - b1) * t) * stripe);
            }
        }
        using var ms = new MemoryStream();
        ms.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        var ihdr = new byte[13];
        WriteBE(ihdr, 0, (uint)w); WriteBE(ihdr, 4, (uint)h);
        ihdr[8] = 8; ihdr[9] = 2; // 8 bits, RGB
        Chunk(ms, "IHDR", ihdr);
        using (var z = new MemoryStream())
        {
            using (var zs = new ZLibStream(z, CompressionLevel.Optimal, true)) zs.Write(raw);
            Chunk(ms, "IDAT", z.ToArray());
        }
        Chunk(ms, "IEND", Array.Empty<byte>());
        return ms.ToArray();
    }

    private static void Chunk(Stream s, string type, byte[] data)
    {
        var len = new byte[4]; WriteBE(len, 0, (uint)data.Length); s.Write(len);
        var td = System.Text.Encoding.ASCII.GetBytes(type).Concat(data).ToArray();
        s.Write(td);
        var crc = new byte[4]; WriteBE(crc, 0, Crc32(td)); s.Write(crc);
    }

    private static uint Crc32(byte[] data)
    {
        var crc = 0xFFFFFFFFu;
        foreach (var b in data)
        {
            crc ^= b;
            for (var k = 0; k < 8; k++) crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
        }
        return ~crc;
    }

    private static void WriteBE(byte[] b, int o, uint v)
    {
        b[o] = (byte)(v >> 24); b[o + 1] = (byte)(v >> 16); b[o + 2] = (byte)(v >> 8); b[o + 3] = (byte)v;
    }
}
