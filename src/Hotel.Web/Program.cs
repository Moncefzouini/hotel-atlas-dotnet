// ============================================================================================
//  Fichier      : Hotel.Web/Program.cs
//  Responsable  : Othmane
//  Rôle         : Démarrage du site : services (base, e-mails, authentification), pipeline HTTP et routes.
//  À retenir    : builder.Services = ce que le site utilise ; app.Use... = ce que traverse chaque requête.
// ============================================================================================
using Hotel.Core.Data;
using Hotel.Core.Logging;
using Hotel.Core.Services;
using Hotel.Web.Infrastructure;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Serilog;

// Journal de démarrage (console) le temps de lire la configuration ; ensuite tout part dans la base.
Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    var hotelInfo = builder.Configuration.GetSection("Hotel").Get<HotelInfo>() ?? new HotelInfo();
    var connectionString = builder.Configuration.GetConnectionString("Hotel") ?? DbConfig.DefaultConnection;
    Func<HotelDbContext> createDb = () => DbConfig.CreateContext(connectionString);

    builder.Host.UseSerilog((ctx, cfg) => LogConfig.Configure(cfg, "web", createDb).WriteTo.Console());
    builder.Services.AddDbContext<HotelDbContext>(o => o.UseHotelDatabase(connectionString));
    builder.Services.AddSingleton(hotelInfo);
    builder.Services.AddSingleton(new EmailQueue(createDb));
    builder.Services.AddHostedService<EmailBackgroundService>();
    builder.Services.AddScoped<ReservationService>();

    builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
        .AddCookie(o =>
        {
            o.LoginPath = "/Account/Login";
            o.LogoutPath = "/Account/Logout";
            o.AccessDeniedPath = "/Account/Login";
            o.ExpireTimeSpan = TimeSpan.FromDays(7);
            o.SlidingExpiration = true;
        });
    builder.Services.AddAuthorization();
    builder.Services.AddControllersWithViews();

    var app = builder.Build();

    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<HotelDbContext>();
        await DbSeeder.InitializeAsync(db);
    }

    if (!app.Environment.IsDevelopment())
    {
        app.UseExceptionHandler("/Home/Error");
        app.UseHsts();
    }

    var fr = new System.Globalization.CultureInfo("fr-FR");
    app.UseRequestLocalization(new Microsoft.AspNetCore.Builder.RequestLocalizationOptions
    {
        DefaultRequestCulture = new Microsoft.AspNetCore.Localization.RequestCulture(fr),
        SupportedCultures = new[] { fr }, SupportedUICultures = new[] { fr }
    });
    app.UseSerilogRequestLogging();
    app.UseHttpsRedirection();
    app.UseRouting();
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapStaticAssets();
    app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}")
        .WithStaticAssets();

    Log.Information("Front-office démarré");
    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "Le front-office s'est arrêté de façon inattendue");
}
finally
{
    Log.CloseAndFlush();
}
