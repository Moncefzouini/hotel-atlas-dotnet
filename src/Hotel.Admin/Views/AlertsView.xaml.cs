// ============================================================================================
//  Fichier      : Hotel.Admin/Views/AlertsView.xaml.cs
//  Responsable  : Houssam
//  Rôle         : Alertes générées automatiquement, marquées lues ou non lues.
//  À retenir    : Le bouton « Analyser » relance AlertService.GenerateAsync().
// ============================================================================================
using System.Windows;
using System.Windows.Controls;
using Hotel.Admin.Helpers;
using Hotel.Admin.ViewModels;
using Hotel.Core.Services;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Admin.Views;

public partial class AlertsView : UserControl
{
    private readonly AlertsViewModel _vm = new();
    private readonly MainWindow _main;

    public AlertsView(MainWindow main)
    {
        InitializeComponent();
        _main = main;
        DataContext = _vm;
        GridHelper.EnableServerSort(Grid, _vm);
        Loaded += async (_, _) => await _vm.LoadAsync();
    }

    private async Task ReloadAsync()
    {
        await _vm.LoadAsync();
        await _main.RefreshAlertsAsync();
    }

    private async void Generate_Click(object sender, RoutedEventArgs e) => await Dialogs.Run(async () =>
    {
        await using var db = AppServices.CreateDb();
        var count = await new AlertService(db).GenerateAsync();
        await ReloadAsync();
        Dialogs.Success(count == 0 ? "Aucune nouvelle alerte." : $"{count} nouvelle(s) alerte(s).");
    });

    private async void MarkRead_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.Selected is not { } a) return;
        await Dialogs.Run(async () =>
        {
            await using var db = AppServices.CreateDb();
            await db.Alerts.Where(x => x.Id == a.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.IsRead, true));
            await ReloadAsync();
        });
    }

    private async void MarkAllRead_Click(object sender, RoutedEventArgs e) => await Dialogs.Run(async () =>
    {
        await using var db = AppServices.CreateDb();
        await db.Alerts.Where(x => !x.IsRead).ExecuteUpdateAsync(s => s.SetProperty(x => x.IsRead, true));
        await ReloadAsync();
    });

    private async void OpenReservation_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.Selected?.ReservationId is not { } id) { Dialogs.Info("Cette alerte n'est liée à aucune réservation."); return; }
        await Dialogs.Run(() => PdfHelper.OpenVoucherAsync(id));
    }
}
