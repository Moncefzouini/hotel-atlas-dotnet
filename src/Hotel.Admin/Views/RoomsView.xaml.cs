// ============================================================================================
//  Fichier      : Hotel.Admin/Views/RoomsView.xaml.cs
//  Responsable  : Houssam
//  Rôle         : Chambres : liste, statut, planning d'occupation, import/export.
//  À retenir    : Le planning dessine une case par jour et par chambre.
// ============================================================================================
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Hotel.Admin.Helpers;
using Hotel.Admin.ViewModels;
using Hotel.Core.Entities;
using Hotel.Core.Services;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace Hotel.Admin.Views;

public record PlanningHeaderCell(string Text, double Width);
public record PlanningCell(string Text, Brush Brush, string Tooltip);
public record PlanningRow(string Number, string TypeName, List<PlanningCell> Cells);

public partial class RoomsView : UserControl
{
    private readonly RoomsViewModel _vm = new();
    private bool _ready;

    public RoomsView()
    {
        InitializeComponent();
        DataContext = _vm;
        GridHelper.EnableServerSort(Grid, _vm);
        PlanningDays.ItemsSource = new[] { 7, 14, 21, 31 };
        PlanningDays.SelectedItem = 14;
        PlanningStart.SelectedDate = DateTime.Today;
        Loaded += async (_, _) =>
        {
            await _vm.LoadTypesAsync();
            await _vm.LoadAsync();
            _ready = true;
            await LoadPlanningAsync();
        };
    }

    private async Task<FormField[]> FieldsAsync()
    {
        await using var db = AppServices.CreateDb();
        var types = await db.RoomTypes.OrderBy(t => t.Name).AsNoTracking().ToListAsync();
        return new FormField[]
        {
            new("Numéro *", "Number"), new("Étage", "Floor", FieldKind.Int),
            new("Type de chambre", "RoomTypeId", FieldKind.Combo, types, "Name", "Id"),
            new("Statut", "Status", FieldKind.Combo, Enum.GetValues<RoomStatus>()),
            new("Notes", "Notes", FieldKind.MultiLine)
        };
    }

    private async void Add_Click(object sender, RoutedEventArgs e)
    {
        var room = new Room();
        var fields = await FieldsAsync();
        if (new FormWindow("Nouvelle chambre", room, fields, extraValidation: () =>
                room.RoomTypeId == 0 ? "Choisissez un type de chambre." : null).ShowDialog() != true) return;
        await Dialogs.Run(async () =>
        {
            await using var db = AppServices.CreateDb();
            if (await db.Rooms.AnyAsync(r => r.Number == room.Number))
                throw new BusinessException($"La chambre {room.Number} existe déjà.");
            db.Rooms.Add(room);
            await db.SaveChangesAsync();
            Log.Information("Chambre {Number} créée", room.Number);
            Dialogs.Success($"Chambre {room.Number} créée.");
            await _vm.LoadAsync();
            await LoadPlanningAsync();
        });
    }

    private async void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.Selected is not { } selected) return;
        var fields = await FieldsAsync();
        await Dialogs.Run(async () =>
        {
            await using var db = AppServices.CreateDb();
            var room = await db.Rooms.FindAsync(selected.Id) ?? throw new BusinessException("Chambre introuvable.");
            if (new FormWindow($"Modifier la chambre {room.Number}", room, fields).ShowDialog() != true) return;
            await db.SaveChangesAsync();
            Log.Information("Chambre {Number} modifiée (statut {Status})", room.Number, room.Status);
            await _vm.LoadAsync();
            await LoadPlanningAsync();
        });
    }

    private async void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.Selected is not { } selected) return;
        await Dialogs.Run(async () =>
        {
            await using var db = AppServices.CreateDb();
            if (await db.Reservations.AnyAsync(r => r.RoomId == selected.Id))
                throw new BusinessException("Cette chambre a un historique de réservations : passez-la plutôt « HorsService ».");
            if (!Dialogs.Confirm($"Supprimer la chambre {selected.Number} ?")) return;
            await db.Rooms.Where(r => r.Id == selected.Id).ExecuteDeleteAsync();
            await _vm.LoadAsync();
            await LoadPlanningAsync();
        });
    }

    private async void Import_Click(object sender, RoutedEventArgs e)
    {
        var path = Dialogs.OpenFile(ExportHelper.ImportFilter);
        if (path == null) return;
        await Dialogs.Run(async () =>
        {
            await using var db = AppServices.CreateDb();
            var report = await DataExchangeService.ImportRoomsAsync(db, path);
            Dialogs.Info(report.ToString(), "Import des chambres");
            await _vm.LoadAsync();
            await LoadPlanningAsync();
        });
    }

    private async void Export_Click(object sender, RoutedEventArgs e) => await Dialogs.Run(async () =>
        ExportHelper.Export("Chambres", await _vm.GetAllFilteredAsync(), new ExportColumn<Room>[]
        {
            new("Numéro", r => r.Number), new("Étage", r => r.Floor), new("Type", r => r.RoomType?.Name),
            new("Statut", r => r.Status.ToString()), new("Notes", r => r.Notes)
        }));

    // ---------- Planning ----------

    private async void Planning_Changed(object? sender, EventArgs e) { if (_ready) await LoadPlanningAsync(); }
    private async void RefreshPlanning_Click(object sender, RoutedEventArgs e) => await LoadPlanningAsync();

    private async Task LoadPlanningAsync()
    {
        var start = (PlanningStart.SelectedDate ?? DateTime.Today).Date;
        var days = PlanningDays.SelectedItem as int? ?? 14;
        var end = start.AddDays(days);

        await using var db = AppServices.CreateDb();
        var rooms = await db.Rooms.Include(r => r.RoomType).OrderBy(r => r.Number).AsNoTracking().ToListAsync();
        var reservations = await db.Reservations.Include(r => r.Client)
            .Where(r => ReservationService.BlockingStatuses.Contains(r.Status) && r.CheckIn < end && r.CheckOut > start)
            .AsNoTracking().ToListAsync();

        PlanningHeader.ItemsSource = new[] { new PlanningHeaderCell("Chambre", 160) }
            .Concat(Enumerable.Range(0, days).Select(i => new PlanningHeaderCell(start.AddDays(i).ToString("ddd\ndd/MM"), 56))).ToList();

        var free = Brush("#E8F5E9");
        var occupiedCells = 0;
        var rows = new List<PlanningRow>();
        foreach (var room in rooms)
        {
            var cells = new List<PlanningCell>();
            for (var i = 0; i < days; i++)
            {
                var d = start.AddDays(i);
                if (room.Status != RoomStatus.Disponible)
                {
                    cells.Add(new PlanningCell(room.Status.ToString(), Brush("#BDBDBD"), $"{room.Status} {room.Notes}"));
                    continue;
                }
                var r = reservations.FirstOrDefault(x => x.RoomId == room.Id && x.CheckIn <= d && x.CheckOut > d);
                if (r == null) { cells.Add(new PlanningCell("", free, $"Chambre {room.Number} libre le {d:dd/MM/yyyy}")); continue; }
                occupiedCells++;
                var brush = r.Status switch
                {
                    ReservationStatus.Arrivee => Brush("#2E7D32"),
                    ReservationStatus.EnAttente => Brush("#E89A1C"),
                    _ => Brush("#1565C0")
                };
                cells.Add(new PlanningCell(r.CheckIn == d || i == 0 ? r.Client?.LastName ?? "" : "", brush,
                    $"{r.Reference} – {r.Client?.FullName}\n{r.CheckIn:dd/MM} → {r.CheckOut:dd/MM} ({r.Status})"));
            }
            rows.Add(new PlanningRow(room.Number, room.RoomType?.Name ?? "", cells));
        }
        PlanningRows.ItemsSource = rows;
        var available = rooms.Count(r => r.Status == RoomStatus.Disponible) * days;
        PlanningSummary.Text = available == 0 ? "" :
            $"Occupation sur la période : {occupiedCells * 100.0 / available:0.0} % ({occupiedCells} nuitées réservées / {available} disponibles)";
    }

    private static SolidColorBrush Brush(string hex) => (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
}
