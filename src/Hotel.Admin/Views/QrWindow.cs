// ============================================================================================
//  Fichier      : Hotel.Admin/Views/QrWindow.cs
//  Responsable  : Houssam
//  Rôle         : Petite fenêtre qui affiche le QR code d'une réservation.
//  À retenir    : L'image vient de QrCodeService.
// ============================================================================================
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Hotel.Admin.Helpers;
using Hotel.Core.Entities;
using Hotel.Core.Services;

namespace Hotel.Admin.Views;

/// <summary>Affiche le QR code d'une réservation et permet de l'enregistrer en PNG.</summary>
public class QrWindow : Window
{
    public QrWindow(Reservation r)
    {
        Title = $"QR Code — {r.Reference}";
        Width = 420; SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize;

        var png = QrCodeService.ForReservation(r, AppServices.Hotel);
        var bmp = new BitmapImage();
        bmp.BeginInit(); bmp.StreamSource = new MemoryStream(png); bmp.CacheOption = BitmapCacheOption.OnLoad; bmp.EndInit();

        var save = new Button { Content = "Enregistrer en PNG", Style = (Style)Application.Current.Resources["Primary"], Margin = new Thickness(0, 10, 0, 0) };
        save.Click += async (_, _) =>
        {
            var path = Dialogs.SaveFile($"QR-{r.Reference}", "Image PNG (*.png)|*.png");
            if (path != null) { await File.WriteAllBytesAsync(path, png); Dialogs.Success("QR code enregistré."); }
        };

        Content = new StackPanel
        {
            Margin = new Thickness(20),
            Children =
            {
                new Image { Source = bmp, Width = 320, Height = 320 },
                new TextBlock { Text = QrCodeService.ReservationPayload(r, AppServices.Hotel), TextWrapping = TextWrapping.Wrap,
                                FontSize = 11, Foreground = (System.Windows.Media.Brush)Application.Current.Resources["Muted"], Margin = new Thickness(0, 8, 0, 0) },
                save
            }
        };
    }
}
