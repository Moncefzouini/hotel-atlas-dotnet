// ============================================================================================
//  Fichier      : Hotel.Admin/App.xaml.cs
//  Responsable  : Houssam
//  Rôle         : Démarrage du back-office : culture française, journaux, base de données, puis fenêtre de connexion.
//  À retenir    : OnStartup -> Initialize -> DbSeeder -> LoginWindow -> MainWindow.
// ============================================================================================
using System.Globalization;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Threading;
using Hotel.Admin.Views;
using Hotel.Core.Data;
using Hotel.Core.Logging;
using Serilog;

namespace Hotel.Admin;

public partial class App : Application
{
    private readonly CancellationTokenSource _cts = new();

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var fr = CultureInfo.GetCultureInfo("fr-FR");
        CultureInfo.DefaultThreadCurrentCulture = fr;
        CultureInfo.DefaultThreadCurrentUICulture = fr;
        Thread.CurrentThread.CurrentCulture = fr;
        FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(fr.IetfLanguageTag)));
        Helpers.UiFixes.FrenchDatePickers();

        DispatcherUnhandledException += OnUnhandled;

        try
        {
            AppServices.Initialize();
            LogConfig.Init("admin", AppServices.CreateDb);
            Log.Information("Démarrage du back-office");
            await using (var db = AppServices.CreateDb())
                await DbSeeder.InitializeAsync(db);
            _ = Task.Run(() => AppServices.Emails.RunAsync(_cts.Token));
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Initialisation impossible");
            MessageBox.Show($"Impossible d'initialiser l'application :\n{ex.Message}", "Erreur",
                MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

        ShowLogin();
    }

    public void ShowLogin()
    {
        var login = new LoginWindow();
        if (login.ShowDialog() == true)
        {
            var main = new MainWindow();
            main.Closed += (_, _) =>
            {
                if (main.LoggedOut) ShowLogin();
                else Shutdown();
            };
            main.Show();
        }
        else Shutdown();
    }

    private void OnUnhandled(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Log.Error(e.Exception, "Erreur non gérée");
        MessageBox.Show($"Une erreur inattendue est survenue :\n{e.Exception.GetBaseException().Message}",
            "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _cts.CancelAfter(TimeSpan.FromSeconds(3));
        Log.Information("Arrêt du back-office");
        Log.CloseAndFlush();
        base.OnExit(e);
    }
}
