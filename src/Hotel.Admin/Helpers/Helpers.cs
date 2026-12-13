// ============================================================================================
//  Fichier      : Hotel.Admin/Helpers/Helpers.cs
//  Responsable  : Houssam
//  Rôle         : Petits outils du back-office : boîtes de dialogue, export, tri des grilles, couleurs des statuts, PDF.
//  À retenir    : Dialogs.Confirm / Dialogs.Error pour parler à l'utilisateur ; StatusBrushConverter colore les badges.
// ============================================================================================
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using Hotel.Admin.ViewModels;
using Hotel.Core.Entities;
using Hotel.Core.Services;
using Microsoft.Win32;

namespace Hotel.Admin.Helpers;

public static class Dialogs
{
    /// <summary>Notification non bloquante (toast) en bas à droite de la fenêtre principale.</summary>
    public static void Success(string message)
    {
        if (Application.Current.Windows.OfType<Views.MainWindow>().FirstOrDefault() is { } main) main.ShowToast(message);
        else Info(message);
    }

    public static void Info(string message, string title = "Information") =>
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);

    public static void Error(string message, string title = "Erreur") =>
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Warning);

    public static bool Confirm(string message, string title = "Confirmation") =>
        MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    public static string? SaveFile(string fileName, string filter)
    {
        var dlg = new SaveFileDialog { FileName = fileName, Filter = filter, AddExtension = true };
        return dlg.ShowDialog() == true ? dlg.FileName : null;
    }

    public static string? OpenFile(string filter)
    {
        var dlg = new OpenFileDialog { Filter = filter };
        return dlg.ShowDialog() == true ? dlg.FileName : null;
    }

    public static void OpenWithShell(string path) =>
        Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });

    /// <summary>Exécute une action en affichant proprement les erreurs métier / techniques.</summary>
    public static async Task Run(Func<Task> action)
    {
        try { await action(); }
        catch (BusinessException ex) { Error(ex.Message); }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException ex)
        {
            Serilog.Log.Error(ex, "Erreur base de données");
            Error("Enregistrement impossible : la donnée est peut-être déjà utilisée ou en doublon.\n\n" +
                  ex.GetBaseException().Message);
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Erreur");
            Error(ex.GetBaseException().Message);
        }
    }
}

public static class ExportHelper
{
    public const string Filter = "Classeur Excel (*.xlsx)|*.xlsx|Fichier CSV (*.csv)|*.csv";
    public const string ImportFilter = "Excel ou CSV (*.xlsx;*.csv)|*.xlsx;*.csv";

    public static void Export<T>(string baseName, IEnumerable<T> rows, IReadOnlyList<ExportColumn<T>> columns)
    {
        var path = Dialogs.SaveFile($"{baseName}-{DateTime.Now:yyyyMMdd}", Filter);
        if (path == null) return;
        DataExchangeService.Export(path, rows, columns, baseName);
        if (Dialogs.Confirm($"Export terminé :\n{path}\n\nOuvrir le fichier ?", "Export"))
            Dialogs.OpenWithShell(path);
    }
}

public static class GridHelper
{
    /// <summary>Remplace le tri local du DataGrid par un tri côté base de données (avant pagination).</summary>
    public static void EnableServerSort(DataGrid grid, IPagedList vm)
    {
        grid.Sorting += (_, e) =>
        {
            e.Handled = true;
            var path = e.Column.SortMemberPath;
            if (string.IsNullOrEmpty(path)) return;
            var desc = e.Column.SortDirection == ListSortDirection.Ascending;
            foreach (var c in grid.Columns) if (c != e.Column) c.SortDirection = null;
            e.Column.SortDirection = desc ? ListSortDirection.Descending : ListSortDirection.Ascending;
            vm.SortBy(path, desc);
        };
    }
}

/// <summary>Couleur associée à un statut (réservation, chambre, alerte).</summary>
public class StatusBrushConverter : IValueConverter
{
    private static SolidColorBrush B(string hex) => (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;

    public static Brush For(object? value) => value switch
    {
        ReservationStatus.EnAttente => B("#E89A1C"),
        ReservationStatus.Confirmee => B("#1565C0"),
        ReservationStatus.Arrivee => B("#2E7D32"),
        ReservationStatus.Partie => B("#757575"),
        ReservationStatus.Annulee => B("#C62828"),
        RoomStatus.Disponible => B("#2E7D32"),
        RoomStatus.Maintenance => B("#E89A1C"),
        RoomStatus.HorsService => B("#C62828"),
        AlertSeverity.Info => B("#1565C0"),
        AlertSeverity.Attention => B("#E89A1C"),
        AlertSeverity.Critique => B("#C62828"),
        EmailStatus.EnAttente => B("#E89A1C"),
        EmailStatus.Envoye => B("#2E7D32"),
        EmailStatus.Echec => B("#C62828"),
        "Error" or "Fatal" => B("#C62828"),
        "Warning" => B("#E89A1C"),
        "Information" => B("#1565C0"),
        true => B("#2E7D32"),
        false => B("#9E9E9E"),
        _ => Brushes.Gray
    };

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => For(value);
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}

/// <summary>Affiche le libellé français d'une énumération (« Confirmée » au lieu de « Confirmee »).</summary>
public class EnumLabelConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is Enum e ? e.Label() : value?.ToString() ?? "";
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}

public static class UiFixes
{
    /// <summary>Remplace le texte indicatif anglais « Select a date » des DatePicker par « jj/mm/aaaa ».</summary>
    public static void FrenchDatePickers()
    {
        EventManager.RegisterClassHandler(typeof(DatePicker), FrameworkElement.LoadedEvent, new RoutedEventHandler((s, _) =>
        {
            if (s is not DatePicker dp) return;
            dp.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, () =>
            {
                dp.ApplyTemplate();
                if (dp.Template?.FindName("PART_TextBox", dp) is System.Windows.Controls.Primitives.DatePickerTextBox tb)
                {
                    tb.ApplyTemplate();
                    if (tb.Template?.FindName("PART_Watermark", tb) is ContentControl wm) wm.Content = "jj/mm/aaaa";
                }
            });
        }));
    }
}

public static class PdfHelper
{
    /// <summary>Génère le bon PDF d'une réservation, l'enregistre et l'ouvre.</summary>
    public static async Task OpenVoucherAsync(int reservationId)
    {
        await using var db = AppServices.CreateDb();
        var r = await new ReservationService(db).GetFullAsync(reservationId)
                ?? throw new BusinessException("Réservation introuvable.");
        var path = Dialogs.SaveFile($"Bon-{r.Reference}", "Document PDF (*.pdf)|*.pdf");
        if (path == null) return;
        var bytes = await Task.Run(() => PdfService.GenerateVoucher(r, AppServices.Hotel));
        await File.WriteAllBytesAsync(path, bytes);
        Serilog.Log.Information("Bon PDF {Reference} généré par {User}", r.Reference, AppServices.CurrentUser?.Username);
        Dialogs.OpenWithShell(path);
    }

    /// <summary>Met en file l'e-mail de confirmation (avec le bon PDF en pièce jointe).</summary>
    public static async Task SendConfirmationAsync(int reservationId)
    {
        await using var db = AppServices.CreateDb();
        var r = await new ReservationService(db).GetFullAsync(reservationId)
                ?? throw new BusinessException("Réservation introuvable.");
        var pdf = await Task.Run(() => PdfService.GenerateVoucher(r, AppServices.Hotel));
        await AppServices.Emails.EnqueueAsync(EmailTemplates.ReservationConfirmation(r, AppServices.Hotel, pdf));
    }
}
