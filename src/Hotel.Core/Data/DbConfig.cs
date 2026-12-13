using Microsoft.EntityFrameworkCore;

namespace Hotel.Core.Data;

/// <summary>Moteur de base de données utilisé par les deux applications.</summary>
public enum DbProvider { SqlServer, Sqlite }

/// <summary>
/// Configuration commune de la base de données partagée entre le back-office (WPF) et le front-office (Web).
/// Le moteur est choisi par la clé « Database:Provider » (SqlServer ou Sqlite) et la chaîne
/// de connexion par « ConnectionStrings:Hotel ».
/// </summary>
public static class DbConfig
{
    /// <summary>Base SQL Server utilisée si aucune chaîne n'est configurée (instance SQL Server Express locale).</summary>
    public const string DefaultSqlServer =
        @"Server=.\SQLEXPRESS;Database=HotelAtlas;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True";

    /// <summary>Dossier de données local : logs, e-mails .eml, smtp.json et ancienne base SQLite.</summary>
    public static string DefaultDataFolder =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HotelReservation");

    /// <summary>Ancienne base SQLite (avant le passage à SQL Server), importée automatiquement si elle existe.</summary>
    public static string LegacySqliteFile => Path.Combine(DefaultDataFolder, "hotel.db");

    public static DbProvider ParseProvider(string? value) =>
        string.Equals(value, "Sqlite", StringComparison.OrdinalIgnoreCase) ? DbProvider.Sqlite : DbProvider.SqlServer;

    /// <summary>Résout la chaîne de connexion ; le jeton {DataFolder} est remplacé par le dossier de données.</summary>
    public static string ResolveConnectionString(DbProvider provider, string? configured)
    {
        Directory.CreateDirectory(DefaultDataFolder);
        if (string.IsNullOrWhiteSpace(configured))
            return provider == DbProvider.SqlServer ? DefaultSqlServer : $"Data Source={LegacySqliteFile}";
        return configured.Replace("{DataFolder}", DefaultDataFolder);
    }

    public static DbContextOptionsBuilder UseHotelDatabase(this DbContextOptionsBuilder builder, DbProvider provider, string connectionString) =>
        provider == DbProvider.SqlServer
            ? builder.UseSqlServer(connectionString, o => o.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery))
            : builder.UseSqlite(connectionString, o => o.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery));

    public static DbContextOptions<HotelDbContext> BuildOptions(DbProvider provider, string connectionString)
    {
        var b = new DbContextOptionsBuilder<HotelDbContext>();
        b.UseHotelDatabase(provider, connectionString);
        return b.Options;
    }
}
