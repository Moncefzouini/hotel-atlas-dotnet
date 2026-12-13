// ============================================================================================
//  Fichier      : Hotel.Admin/Views/DashboardView.xaml.cs
//  Responsable  : Houssam
//  Rôle         : Tableau de bord : indicateurs et graphiques à barres.
//  À retenir    : Les données viennent de DashboardService.
// ============================================================================================
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Hotel.Admin.Helpers;
using Hotel.Core.Entities;
using Hotel.Core.Services;

namespace Hotel.Admin.Views;

public record KpiItem(string Label, string Value, string Hint, string Icon, Brush Accent);
public record BarItem(string Label, double Width, string Display, Brush Brush);

public partial class DashboardView : UserControl
{
    public DashboardView()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e) => await LoadAsync();

    private async Task LoadAsync()
    {
        await Dialogs.Run(async () =>
        {
            await using var db = AppServices.CreateDb();
            var s = await new DashboardService(db).GetAsync();
            var cur = AppServices.Hotel.Currency;
            Today.Text = DateTime.Today.ToString("dddd d MMMM yyyy");

            Kpis.ItemsSource = new[]
            {
                new KpiItem("Taux d'occupation", $"{s.OccupancyRate:0} %", $"{s.OccupiedRooms} / {s.TotalRooms} chambres occupées", "🛏", Hex("#1F3A5F")),
                new KpiItem("Arrivées du jour", s.ArrivalsToday.ToString(), "réservations attendues", "⤵", Hex("#2E7D32")),
                new KpiItem("Départs du jour", s.DeparturesToday.ToString(), "check-out à effectuer", "⤴", Hex("#6D4C41")),
                new KpiItem("En attente", s.PendingReservations.ToString(), "réservations à confirmer", "⏳", Hex("#E89A1C")),
                new KpiItem("Encaissé ce mois", $"{s.RevenueThisMonth:N0} {cur}", "paiements reçus", "💰", Hex("#B08C4F")),
                new KpiItem("Reste à encaisser", $"{s.OutstandingBalance:N0} {cur}", "sur réservations actives", "🧾", Hex("#C62828")),
                new KpiItem("Clients", s.TotalClients.ToString(), "fiches clients", "👥", Hex("#1565C0")),
                new KpiItem("Alertes non lues", s.UnreadAlerts.ToString(), "voir le menu Alertes", "🔔", Hex("#7B1FA2")),
            };

            var brand = (Brush)Application.Current.Resources["Brand"];
            var gold = (Brush)Application.Current.Resources["Gold"];
            RevenueChart.ItemsSource = Vertical(s.RevenueByMonth, v => $"{v / 1000:0.#}k", brand, 150);
            OccupancyChart.ItemsSource = Vertical(s.OccupancyNext14Days, v => $"{v:0}%", gold, 150, 100);
            var statuses = Enum.GetValues<ReservationStatus>();
            StatusChart.ItemsSource = s.ReservationsByStatus.Select((p, i) => new BarItem(p.Label,
                Scale(p.Value, s.ReservationsByStatus.Max(x => x.Value), 300), p.Value.ToString("0"),
                StatusBrushConverter.For(statuses[i]))).ToList();
            TypeChart.ItemsSource = s.RevenueByRoomType.Select(p => new BarItem(p.Label,
                Scale(p.Value, s.RevenueByRoomType.Select(x => x.Value).DefaultIfEmpty(0).Max(), 260),
                $"{p.Value:N0} {cur}", brand)).ToList();
        });
    }

    private static Brush Hex(string hex) => (Brush)new BrushConverter().ConvertFromString(hex)!;

    private static double Scale(double v, double max, double size) => max <= 0 ? 0 : Math.Max(2, v / max * size);

    private static List<BarItem> Vertical(List<ChartPoint> points, Func<double, string> format, Brush brush, double height, double? fixedMax = null)
    {
        var max = fixedMax ?? points.Select(p => p.Value).DefaultIfEmpty(0).Max();
        return points.Select(p => new BarItem(p.Label, Scale(p.Value, max, height), format(p.Value), brush)).ToList();
    }
}
