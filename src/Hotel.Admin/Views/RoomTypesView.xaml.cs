// ============================================================================================
//  Fichier      : Hotel.Admin/Views/RoomTypesView.xaml.cs
//  Responsable  : Houssam
//  Rôle         : Types de chambres, leurs photos et leurs tarifs saisonniers.
//  À retenir    : Les photos sont stockées en base (table RoomTypeImages).
// ============================================================================================
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Hotel.Admin.Helpers;
using Hotel.Admin.ViewModels;
using Hotel.Core.Entities;
using Hotel.Core.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;
using Serilog;

namespace Hotel.Admin.Views;

public partial class RoomTypesView : UserControl
{
    private readonly RoomTypesViewModel _vm = new();

    public RoomTypesView()
    {
        InitializeComponent();
        DataContext = _vm;
        GridHelper.EnableServerSort(Grid, _vm);
        Loaded += async (_, _) => await _vm.LoadAsync();
    }

    private static readonly FormField[] Fields =
    {
        new("Nom *", "Name"), new("Description", "Description", FieldKind.MultiLine),
        new("Capacité (pers.)", "Capacity", FieldKind.Int), new("Superficie (m²)", "SizeM2", FieldKind.Int),
        new("Prix de base / nuit", "BasePrice", FieldKind.Decimal), new("Équipements", "Amenities", FieldKind.MultiLine)
    };

    private static readonly FormField[] RateFields =
    {
        new("Nom *", "Name"), new("Du", "StartDate", FieldKind.Date), new("Au", "EndDate", FieldKind.Date),
        new("Prix / nuit", "PricePerNight", FieldKind.Decimal)
    };

    private async void Grid_SelectionChanged(object sender, SelectionChangedEventArgs e) => await LoadDetailsAsync();

    private async Task LoadDetailsAsync()
    {
        if (_vm.Selected is not { } t)
        {
            DetailPanel.IsEnabled = false;
            DetailTitle.Text = "Sélectionnez un type de chambre";
            Images.ItemsSource = null; Rates.ItemsSource = null;
            return;
        }
        await using var db = AppServices.CreateDb();
        DetailPanel.IsEnabled = true;
        DetailTitle.Text = t.Name;
        Images.ItemsSource = await db.RoomTypeImages.Where(i => i.RoomTypeId == t.Id).OrderByDescending(i => i.IsMain).AsNoTracking().ToListAsync();
        Rates.ItemsSource = await db.SeasonalRates.Where(s => s.RoomTypeId == t.Id).OrderBy(s => s.StartDate).AsNoTracking().ToListAsync();
    }

    private async void Add_Click(object sender, RoutedEventArgs e)
    {
        var type = new RoomType();
        if (new FormWindow("Nouveau type de chambre", type, Fields).ShowDialog() != true) return;
        await Dialogs.Run(async () =>
        {
            await using var db = AppServices.CreateDb();
            db.RoomTypes.Add(type);
            await db.SaveChangesAsync();
            Log.Information("Type de chambre {Name} créé", type.Name);
            await _vm.LoadAsync();
        });
    }

    private async void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.Selected is not { } selected) return;
        await Dialogs.Run(async () =>
        {
            await using var db = AppServices.CreateDb();
            var type = await db.RoomTypes.FindAsync(selected.Id) ?? throw new BusinessException("Type introuvable.");
            if (new FormWindow("Modifier le type de chambre", type, Fields).ShowDialog() != true) return;
            await db.SaveChangesAsync();
            Log.Information("Type de chambre {Name} modifié", type.Name);
            await _vm.LoadAsync();
        });
    }

    private async void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.Selected is not { } selected) return;
        await Dialogs.Run(async () =>
        {
            await using var db = AppServices.CreateDb();
            if (await db.Rooms.AnyAsync(r => r.RoomTypeId == selected.Id))
                throw new BusinessException("Des chambres utilisent ce type : supprimez-les ou changez leur type d'abord.");
            if (!Dialogs.Confirm($"Supprimer le type « {selected.Name} » (images et tarifs compris) ?")) return;
            db.RoomTypes.Remove((await db.RoomTypes.FindAsync(selected.Id))!);
            await db.SaveChangesAsync();
            await _vm.LoadAsync();
        });
    }

    private async void AddImage_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.Selected is not { } t) return;
        var dlg = new OpenFileDialog { Filter = "Images (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png", Multiselect = true };
        if (dlg.ShowDialog() != true) return;
        await Dialogs.Run(async () =>
        {
            await using var db = AppServices.CreateDb();
            var hasMain = await db.RoomTypeImages.AnyAsync(i => i.RoomTypeId == t.Id && i.IsMain);
            foreach (var file in dlg.FileNames)
            {
                var info = new FileInfo(file);
                if (info.Length > 5 * 1024 * 1024) throw new BusinessException($"{info.Name} dépasse 5 Mo.");
                db.RoomTypeImages.Add(new RoomTypeImage
                {
                    RoomTypeId = t.Id, FileName = info.Name, Data = await File.ReadAllBytesAsync(file),
                    ContentType = info.Extension.Equals(".png", StringComparison.OrdinalIgnoreCase) ? "image/png" : "image/jpeg",
                    IsMain = !hasMain
                });
                hasMain = true;
            }
            await db.SaveChangesAsync();
            await LoadDetailsAsync();
        });
    }

    private async void MainImage_Click(object sender, RoutedEventArgs e)
    {
        if (Images.SelectedItem is not RoomTypeImage img) return;
        await Dialogs.Run(async () =>
        {
            await using var db = AppServices.CreateDb();
            await db.RoomTypeImages.Where(i => i.RoomTypeId == img.RoomTypeId)
                .ExecuteUpdateAsync(s => s.SetProperty(i => i.IsMain, i => i.Id == img.Id));
            await LoadDetailsAsync();
        });
    }

    private async void DeleteImage_Click(object sender, RoutedEventArgs e)
    {
        if (Images.SelectedItem is not RoomTypeImage img || !Dialogs.Confirm("Supprimer cette image ?")) return;
        await Dialogs.Run(async () =>
        {
            await using var db = AppServices.CreateDb();
            await db.RoomTypeImages.Where(i => i.Id == img.Id).ExecuteDeleteAsync();
            await LoadDetailsAsync();
        });
    }

    private static string? ValidateRate(SeasonalRate r) =>
        r.EndDate < r.StartDate ? "La date de fin doit être postérieure à la date de début." :
        r.PricePerNight <= 0 ? "Le prix doit être positif." : null;

    private async void AddRate_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.Selected is not { } t) return;
        var rate = new SeasonalRate { RoomTypeId = t.Id, StartDate = DateTime.Today, EndDate = DateTime.Today.AddDays(30), PricePerNight = t.BasePrice };
        if (new FormWindow("Nouveau tarif saisonnier", rate, RateFields, extraValidation: () => ValidateRate(rate)).ShowDialog() != true) return;
        await Dialogs.Run(async () =>
        {
            await using var db = AppServices.CreateDb();
            db.SeasonalRates.Add(rate);
            await db.SaveChangesAsync();
            Log.Information("Tarif {Name} ajouté au type {Type}", rate.Name, t.Name);
            await LoadDetailsAsync();
        });
    }

    private async void EditRate_Click(object sender, RoutedEventArgs e)
    {
        if (Rates.SelectedItem is not SeasonalRate selected) return;
        await Dialogs.Run(async () =>
        {
            await using var db = AppServices.CreateDb();
            var rate = await db.SeasonalRates.FindAsync(selected.Id) ?? throw new BusinessException("Tarif introuvable.");
            if (new FormWindow("Modifier le tarif", rate, RateFields, extraValidation: () => ValidateRate(rate)).ShowDialog() != true) return;
            await db.SaveChangesAsync();
            await LoadDetailsAsync();
        });
    }

    private async void DeleteRate_Click(object sender, RoutedEventArgs e)
    {
        if (Rates.SelectedItem is not SeasonalRate rate || !Dialogs.Confirm($"Supprimer le tarif « {rate.Name} » ?")) return;
        await Dialogs.Run(async () =>
        {
            await using var db = AppServices.CreateDb();
            await db.SeasonalRates.Where(s => s.Id == rate.Id).ExecuteDeleteAsync();
            await LoadDetailsAsync();
        });
    }

    private async void Export_Click(object sender, RoutedEventArgs e) => await Dialogs.Run(async () =>
        ExportHelper.Export("TypesChambres", await _vm.GetAllFilteredAsync(), new ExportColumn<RoomType>[]
        {
            new("Nom", t => t.Name), new("Capacité", t => t.Capacity), new("Superficie", t => t.SizeM2),
            new("Prix de base", t => t.BasePrice), new("Nombre de chambres", t => t.Rooms.Count),
            new("Équipements", t => t.Amenities), new("Description", t => t.Description)
        }));
}
