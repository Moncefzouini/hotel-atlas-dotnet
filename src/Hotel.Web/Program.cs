using System.Globalization;
using Hotel.Core.Donnees;
using Hotel.Core.Services;
using Microsoft.AspNetCore.Authentication.Cookies;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true);

BaseDeDonnees.ChaineConnexion = builder.Configuration["ConnectionStrings:Hotel"]!;
EmailService.Utilisateur = builder.Configuration["Smtp:Utilisateur"] ?? "";
EmailService.MotDePasseSmtp = builder.Configuration["Smtp:MotDePasse"] ?? "";
Journal.Application = "Web";
BaseDeDonnees.Initialiser();

builder.Services.AddControllersWithViews();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Compte/Connexion";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
    });

WebApplication app = builder.Build();

CultureInfo francais = new CultureInfo("fr-FR");
CultureInfo.DefaultThreadCurrentCulture = francais;
CultureInfo.DefaultThreadCurrentUICulture = francais;

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Erreur");
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");

Journal.Info("Site web démarré");
app.Run();
