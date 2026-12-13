// ============================================================================================
//  Fichier      : Hotel.Core/Data/HotelDbContext.cs
//  Responsable  : Moncef Zouini
//  Rôle         : Le DbContext EF Core : liste des tables (DbSet), index uniques et relations.
//  À retenir    : db.Reservations, db.Clients... = les tables ; OnModelCreating = contraintes de la base.
// ============================================================================================
using Hotel.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Hotel.Core.Data;

public class HotelDbContext : DbContext
{
    public HotelDbContext(DbContextOptions<HotelDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<RoomType> RoomTypes => Set<RoomType>();
    public DbSet<RoomTypeImage> RoomTypeImages => Set<RoomTypeImage>();
    public DbSet<SeasonalRate> SeasonalRates => Set<SeasonalRate>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Alert> Alerts => Set<Alert>();
    public DbSet<EmailSettings> EmailSettings => Set<EmailSettings>();
    public DbSet<OutboxEmail> OutboxEmails => Set<OutboxEmail>();
    public DbSet<LogEntry> Logs => Set<LogEntry>();

    public bool IsSqlServer => Database.ProviderName == "Microsoft.EntityFrameworkCore.SqlServer";

    protected override void OnConfiguring(DbContextOptionsBuilder options) =>
        // Le modèle diffère selon le moteur (voir ConfigureConventions) : un modèle en cache par moteur.
        options.ReplaceService<IModelCacheKeyFactory, ProviderModelCacheKeyFactory>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        if (IsSqlServer)
            builder.Properties<decimal>().HavePrecision(18, 2);         // montants : decimal(18,2)
        else
            builder.Properties<decimal>().HaveConversion<double>();    // SQLite ne sait ni trier ni agréger des decimal
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>().HasIndex(u => u.Username).IsUnique();
        b.Entity<User>().HasIndex(u => u.Email).IsUnique();
        b.Entity<Client>().HasIndex(c => c.Email).IsUnique();
        b.Entity<RoomType>().HasIndex(t => t.Name).IsUnique();
        b.Entity<Room>().HasIndex(r => r.Number).IsUnique();
        b.Entity<Reservation>().HasIndex(r => r.Reference).IsUnique();
        b.Entity<Reservation>().HasIndex(r => new { r.RoomId, r.CheckIn, r.CheckOut });
        b.Entity<Alert>().HasIndex(a => a.Key).IsUnique();
        b.Entity<OutboxEmail>().HasIndex(m => new { m.Status, m.NextAttemptAt });
        b.Entity<LogEntry>().HasIndex(l => l.Timestamp);

        b.Entity<Room>().HasOne(r => r.RoomType).WithMany(t => t.Rooms)
            .HasForeignKey(r => r.RoomTypeId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<RoomTypeImage>().HasOne(i => i.RoomType).WithMany(t => t.Images)
            .HasForeignKey(i => i.RoomTypeId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<SeasonalRate>().HasOne(s => s.RoomType).WithMany(t => t.SeasonalRates)
            .HasForeignKey(s => s.RoomTypeId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Reservation>().HasOne(r => r.Client).WithMany(c => c.Reservations)
            .HasForeignKey(r => r.ClientId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Reservation>().HasOne(r => r.Room).WithMany(r => r.Reservations)
            .HasForeignKey(r => r.RoomId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Reservation>().HasOne(r => r.CreatedBy).WithMany()
            .HasForeignKey(r => r.CreatedByUserId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<Payment>().HasOne(p => p.Reservation).WithMany(r => r.Payments)
            .HasForeignKey(p => p.ReservationId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Alert>().HasOne(a => a.Reservation).WithMany()
            .HasForeignKey(a => a.ReservationId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class ProviderModelCacheKeyFactory : IModelCacheKeyFactory
{
    public object Create(DbContext context, bool designTime) =>
        (context.GetType(), context.Database.ProviderName, designTime);
}
