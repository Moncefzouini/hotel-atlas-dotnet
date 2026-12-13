using System.Globalization;
using System.Windows;
using System.Windows.Markup;
using Hotel.Admin.Fenetres;
using Hotel.Core.Donnees;
using Hotel.Core.Services;
using Microsoft.Extensions.Configuration;

namespace Hotel.Admin;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        CultureInfo francais = new CultureInfo("fr-FR");
        CultureInfo.DefaultThreadCurrentCulture = francais;
        CultureInfo.DefaultThreadCurrentUICulture = francais;
        FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage("fr-FR")));

        IConfiguration config = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json")
            .AddJsonFile("appsettings.Local.json", optional: true)
            .Build();

        BaseDeDonnees.ChaineConnexion = config["ConnectionStrings:Hotel"]!;
        EmailService.Utilisateur = config["Smtp:Utilisateur"] ?? "";
        EmailService.MotDePasseSmtp = config["Smtp:MotDePasse"] ?? "";
        Journal.Application = "Admin";

        try
        {
            BaseDeDonnees.Initialiser();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Impossible d'ouvrir la base de données :\n" + ex.Message, "Hôtel Atlas",
                MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown();
            return;
        }

        AfficherConnexion();
    }

    private void AfficherConnexion()
    {
        LoginWindow connexion = new LoginWindow();
        if (connexion.ShowDialog() != true)
        {
            Shutdown();
            return;
        }

        MainWindow principale = new MainWindow();
        principale.Closed += (s, e) =>
        {
            if (principale.Deconnecte) AfficherConnexion();
            else Shutdown();
        };
        principale.Show();
    }
}
