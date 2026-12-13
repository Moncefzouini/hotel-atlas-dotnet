using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace Hotel.Core.Data;

/// <summary>
/// EnsureCreated ne touche pas à une base qui existe déjà : cette classe y ajoute les tables
/// du modèle qui manquent (par exemple après l'ajout de la boîte d'envoi ou des journaux).
/// </summary>
public static class SchemaUpdater
{
    private static readonly Regex TableOf = new(@"CREATE\s+(?:TABLE|(?:UNIQUE\s+)?(?:NONCLUSTERED\s+)?INDEX\s+\[[^\]]+\]\s+ON)\s+\[(\w+)\]",
        RegexOptions.IgnoreCase);

    public static async Task<IReadOnlyList<string>> AddMissingTablesAsync(HotelDbContext db)
    {
        if (!db.IsSqlServer) return Array.Empty<string>();
        var existing = (await db.Database.SqlQueryRaw<string>("SELECT name AS [Value] FROM sys.tables").ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var added = new List<string>();
        var batches = Regex.Split(db.Database.GenerateCreateScript(), @"^\s*GO\s*$", RegexOptions.Multiline);
        foreach (var batch in batches)
        {
            var m = TableOf.Match(batch);
            if (!m.Success || existing.Contains(m.Groups[1].Value)) continue;
            try
            {
                await db.Database.ExecuteSqlRawAsync(batch);
                if (!added.Contains(m.Groups[1].Value)) added.Add(m.Groups[1].Value);
            }
            catch (Exception ex)
            {
                // L'autre application a pu créer la table au même moment.
                Log.Warning("Mise à jour du schéma ({Table}) : {Error}", m.Groups[1].Value, ex.Message);
            }
        }
        if (added.Count > 0) Log.Information("Tables ajoutées à la base : {Tables}", string.Join(", ", added));
        return added;
    }
}
