// ============================================================================================
//  Fichier      : Hotel.Admin/Views/LogsView.xaml.cs
//  Responsable  : Houssam
//  Rôle         : Consultation des journaux (table Logs) filtrés par niveau et par application.
//  À retenir    : Lecture seule.
// ============================================================================================
using System.Windows;
using System.Windows.Controls;
using Hotel.Admin.Helpers;
using Hotel.Admin.ViewModels;

namespace Hotel.Admin.Views;

/// <summary>Journaux des deux applications, lus dans la table Logs.</summary>
public partial class LogsView : UserControl
{
    private readonly LogsViewModel _vm = new();

    public LogsView()
    {
        InitializeComponent();
        DataContext = _vm;
        GridHelper.EnableServerSort(Grid, _vm);
        Loaded += async (_, _) => await _vm.LoadAsync();
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e) => await _vm.LoadAsync();

    private void Details_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.Selected is not { } l) return;
        var text = $"{l.Timestamp:dd/MM/yyyy HH:mm:ss} · {l.Level} · {l.Application}\n{l.Source}\n\n{l.Message}";
        if (!string.IsNullOrEmpty(l.Exception))
            text += "\n\n" + (l.Exception.Length > 2500 ? l.Exception[..2500] + "…" : l.Exception);
        Dialogs.Info(text, "Détail du journal");
    }
}
