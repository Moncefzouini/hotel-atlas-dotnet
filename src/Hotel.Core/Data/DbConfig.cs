using Microsoft.EntityFrameworkCore;

namespace Hotel.Core.Data;

public static class DbConfig
{
    public const string DefaultConnection =
        @"Server=.\SQLEXPRESS;Database=HotelAtlas;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True";

    public static DbContextOptionsBuilder UseHotelDatabase(this DbContextOptionsBuilder builder, string? connectionString) =>
        builder.UseSqlServer(string.IsNullOrWhiteSpace(connectionString) ? DefaultConnection : connectionString,
            o => o.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery));

    public static HotelDbContext CreateContext(string? connectionString)
    {
        var options = new DbContextOptionsBuilder<HotelDbContext>();
        options.UseHotelDatabase(connectionString);
        return new HotelDbContext(options.Options);
    }
}
