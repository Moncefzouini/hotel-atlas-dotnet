using Hotel.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace Hotel.Core.Data;

/// <summary>
/// Copie le contenu de l'ancienne base SQLite dans une base SQL Server vide,
/// en conservant les identifiants (IDENTITY_INSERT) pour garder toutes les relations.
/// </summary>
public static class SqliteImporter
{
    public static async Task<bool> TryImportAsync(HotelDbContext target, string sqliteFile)
    {
        if (!target.IsSqlServer || !File.Exists(sqliteFile)) return false;

        await using var source = new HotelDbContext(DbConfig.BuildOptions(DbProvider.Sqlite, $"Data Source={sqliteFile}"));
        try
        {
            if (!await source.Users.AnyAsync()) return false;
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Ancienne base SQLite illisible, import ignoré : {File}", sqliteFile);
            return false;
        }

        Log.Information("Import des données de l'ancienne base SQLite {File} vers SQL Server", sqliteFile);
        await target.Database.OpenConnectionAsync();
        await using var tx = await target.Database.BeginTransactionAsync();

        // Ordre imposé par les clés étrangères.
        var counts = new List<string>
        {
            await CopyAsync(source.Users, target),
            await CopyAsync(source.Clients, target),
            await CopyAsync(source.RoomTypes, target),
            await CopyAsync(source.RoomTypeImages, target),
            await CopyAsync(source.SeasonalRates, target),
            await CopyAsync(source.Rooms, target),
            await CopyAsync(source.Reservations, target),
            await CopyAsync(source.Payments, target),
            await CopyAsync(source.Alerts, target),
        };

        await tx.CommitAsync();
        await target.Database.CloseConnectionAsync();
        Log.Information("Import terminé : {Counts}", string.Join(", ", counts));
        return true;
    }

    private static async Task<string> CopyAsync<T>(DbSet<T> rows, HotelDbContext target) where T : class
    {
        var table = target.Model.FindEntityType(typeof(T))!.GetTableName()!;
        var list = await rows.AsNoTracking().ToListAsync();
        if (list.Count > 0)
        {
            // Nom de table issu du modèle EF (jamais d'une saisie utilisateur).
            var quoted = "[" + table.Replace("]", "]]") + "]";
#pragma warning disable EF1003 // SET IDENTITY_INSERT n'accepte pas de paramètre ; le nom vient du modèle
            await target.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT " + quoted + " ON");
            target.AddRange(list);
            await target.SaveChangesAsync();
            await target.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT " + quoted + " OFF");
#pragma warning restore EF1003
            target.ChangeTracker.Clear();
        }
        return $"{table} {list.Count}";
    }
}
