// ============================================================================================
//  Fichier      : Hotel.Core/Data/DbConfig.cs
//  Responsable  : Moncef Zouini
//  Rôle         : Crée la connexion à SQL Server pour les deux applications.
//  À retenir    : DbConfig.CreateContext(chaîne) donne un contexte prêt à l'emploi.
// ============================================================================================
using Microsoft.EntityFrameworkCore;

namespace Hotel.Core.Data;

/// <summary>
/// Connexion à la base SQL Server, partagée par le back-office (WPF) et le site (Web).
/// La chaîne de connexion vient de « ConnectionStrings:Hotel » dans appsettings.json.
/// </summary>
public static class DbConfig
{
    /// <summary>Chaîne utilisée si appsettings.json n'en donne pas : SQL Server Express local, base HotelAtlas.</summary>
    public const string DefaultConnection =
        @"Server=.\SQLEXPRESS;Database=HotelAtlas;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True";

    /// <summary>Branche EF Core sur SQL Server (requêtes découpées pour éviter les jointures trop lourdes).</summary>
    public static DbContextOptionsBuilder UseHotelDatabase(this DbContextOptionsBuilder builder, string? connectionString) =>
        builder.UseSqlServer(string.IsNullOrWhiteSpace(connectionString) ? DefaultConnection : connectionString,
            o => o.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery));

    /// <summary>Crée un nouveau contexte de base (à utiliser avec « using » puis à jeter).</summary>
    public static HotelDbContext CreateContext(string? connectionString)
    {
        var options = new DbContextOptionsBuilder<HotelDbContext>();
        options.UseHotelDatabase(connectionString);
        return new HotelDbContext(options.Options);
    }
}
