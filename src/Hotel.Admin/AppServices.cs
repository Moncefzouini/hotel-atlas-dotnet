using Hotel.Core.Data;
using Hotel.Core.Entities;
using Hotel.Core.Services;
using Microsoft.Extensions.Configuration;

namespace Hotel.Admin;

/// <summary>Point d'accès aux services partagés du back-office (configuration, base, e-mails, session).</summary>
public static class AppServices
{
    public static IConfiguration Config { get; private set; } = null!;
    public static DbProvider Provider { get; private set; } = DbProvider.SqlServer;
    public static string ConnectionString { get; private set; } = "";
    public static HotelInfo Hotel { get; private set; } = new();
    public static EmailQueue Emails { get; private set; } = null!;
    public static User? CurrentUser { get; set; }

    public static bool IsAdmin => CurrentUser?.Role == UserRole.Admin;
    public static bool IsManagerOrAdmin => CurrentUser?.Role is UserRole.Admin or UserRole.Manager;

    public static void Initialize()
    {
        Config = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true)
            .Build();
        Provider = DbConfig.ParseProvider(Config["Database:Provider"]);
        ConnectionString = DbConfig.ResolveConnectionString(Provider, Config.GetConnectionString("Hotel"));
        Hotel = Config.GetSection("Hotel").Get<HotelInfo>() ?? new HotelInfo();
        Emails = new EmailQueue(CreateDb);
    }

    public static HotelDbContext CreateDb() => new(DbConfig.BuildOptions(Provider, ConnectionString));
}
