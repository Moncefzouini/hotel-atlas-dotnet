// ============================================================================================
//  Fichier      : Hotel.Admin/Views/ReservationEditWindow.xaml.cs
//  Responsable  : Houssam
//  Rôle         : Fenêtre de création/modification d'une réservation avec calcul du prix en direct.
//  À retenir    : Ne propose que les chambres libres sur la période choisie.
// ============================================================================================
using System.Windows;
using System.Windows.Controls;
using Hotel.Admin.Helpers;
using Hotel.Core.Entities;
using Hotel.Core.Services;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Admin.Views;

public partial class ReservationEditWindow : Window
{
    private record ClientItem(int Id, string Display);
    private record RoomItem(Room Room, string Display);

    private readonly int? _reservationId;
    private readonly int? _initialClientId;
    private List<RoomType> _types = new();
    private bool _loading = true;

    public ReservationEditWindow(int? reservationId, int? clientId = null)
    {
        InitializeComponent();
        _reservationId = reservationId;
        _initialClientId = clientId;
        AdultsBox.ItemsSource = Enumerable.Range(1, 6).ToList();
        ChildrenBox.ItemsSource = Enumerable.Range(0, 6).ToList();
        Loaded += async (_, _) => await Dialogs.Run(InitAsync);
    }

    private async Task InitAsync()
    {
        await using var db = AppServices.CreateDb();
        await LoadClientsAsync();
        _types = await db.RoomTypes.Include(t => t.SeasonalRates).OrderBy(t => t.BasePrice).AsNoTracking().ToListAsync();
        TypeBox.ItemsSource = new[] { new RoomType { Id = 0, Name = "Tous les types" } }.Concat(_types).ToList();
        TypeBox.SelectedIndex = 0;

        Reservation? existing = null;
        if (_reservationId.HasValue)
        {
            existing = await db.Reservations.Include(r => r.Room).AsNoTracking().FirstOrDefaultAsync(r => r.Id == _reservationId)
                       ?? throw new BusinessException("Réservation introuvable.");
            Header.Text = $"Réservation {existing.Reference} — {existing.Status}";
            Title = $"Réservation {existing.Reference}";
            ClientBox.SelectedItem = ((List<ClientItem>)ClientBox.ItemsSource).FirstOrDefault(c => c.Id == existing.ClientId);
            ClientBox.IsEnabled = false;
            CheckInPicker.SelectedDate = existing.CheckIn;
            CheckOutPicker.SelectedDate = existing.CheckOut;
            AdultsBox.SelectedItem = existing.Adults;
            ChildrenBox.SelectedItem = existing.Children;
            NotesBox.Text = existing.Notes;
            ConfirmNow.Visibility = Visibility.Collapsed;
            if (existing.Status is ReservationStatus.Annulee or ReservationStatus.Partie)
            {
                SaveButton.IsEnabled = false;
                ErrorText.Text = "Réservation annulée ou terminée : lecture seule.";
            }
        }
        else
        {
            if (_initialClientId.HasValue)
                ClientBox.SelectedItem = ((List<ClientItem>)ClientBox.ItemsSource).FirstOrDefault(c => c.Id == _initialClientId);
            CheckInPicker.SelectedDate = DateTime.Today;
            CheckOutPicker.SelectedDate = DateTime.Today.AddDays(1);
            AdultsBox.SelectedItem = 1;
            ChildrenBox.SelectedItem = 0;
        }
        _loading = false;
        await RefreshRoomsAsync(existing?.RoomId);
    }

    private async Task LoadClientsAsync(int? select = null)
    {
        await using var db = AppServices.CreateDb();
        var clients = await db.Clients.OrderBy(c => c.LastName).ThenBy(c => c.FirstName)
            .Select(c => new ClientItem(c.Id, c.LastName + " " + c.FirstName + " — " + c.Email)).ToListAsync();
        ClientBox.ItemsSource = clients;
        if (select.HasValue) ClientBox.SelectedItem = clients.FirstOrDefault(c => c.Id == select);
    }

    private async void NewClient_Click(object sender, RoutedEventArgs e)
    {
        var client = await ClientsView.CreateClientAsync();
        if (client != null) await LoadClientsAsync(client.Id);
    }

    private async void Criteria_Changed(object? sender, EventArgs e)
    {
        if (_loading) return;
        await Dialogs.Run(() => RefreshRoomsAsync((RoomBox.SelectedItem as RoomItem)?.Room.Id));
    }

    private void Room_Changed(object sender, SelectionChangedEventArgs e) => UpdatePrice();

    /// <summary>Recharge la liste des chambres libres selon les dates, le nombre de personnes et le type.</summary>
    private async Task RefreshRoomsAsync(int? keepRoomId)
    {
        ErrorText.Text = "";
        if (CheckInPicker.SelectedDate is not { } inD || CheckOutPicker.SelectedDate is not { } outD || outD <= inD)
        {
            RoomBox.ItemsSource = null;
            AvailabilityText.Text = "Choisissez des dates valides (départ après l'arrivée).";
            UpdatePrice();
            return;
        }
        var guests = (AdultsBox.SelectedItem as int? ?? 1) + (ChildrenBox.SelectedItem as int? ?? 0);
        var typeId = (TypeBox.SelectedItem as RoomType)?.Id is > 0 and var id ? id : (int?)null;

        await using var db = AppServices.CreateDb();
        var rooms = await new ReservationService(db).GetAvailableRoomsAsync(inD, outD, guests, typeId, _reservationId);
        var items = rooms.Select(r => new RoomItem(r,
            $"{r.Number} — {r.RoomType!.Name} (étage {r.Floor}, {r.RoomType.Capacity} pers.)")).ToList();
        RoomBox.ItemsSource = items;
        RoomBox.SelectedItem = items.FirstOrDefault(i => i.Room.Id == keepRoomId) ?? items.FirstOrDefault();
        AvailabilityText.Text = items.Count == 0
            ? "Aucune chambre disponible pour ces critères."
            : $"{items.Count} chambre(s) disponible(s) pour {guests} personne(s).";
        UpdatePrice();
    }

    private void UpdatePrice()
    {
        if (RoomBox.SelectedItem is not RoomItem item || CheckInPicker.SelectedDate is not { } inD ||
            CheckOutPicker.SelectedDate is not { } outD || outD <= inD)
        {
            NightsGrid.ItemsSource = null;
            TotalText.Text = "—";
            return;
        }
        var type = _types.First(t => t.Id == item.Room.RoomTypeId);
        var nights = PricingService.Breakdown(type, inD, outD);
        NightsGrid.ItemsSource = nights;
        TotalText.Text = $"{nights.Sum(n => n.Price):N2} {AppServices.Hotel.Currency} · {nights.Count} nuit(s)";
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = "";
        if (ClientBox.SelectedItem is not ClientItem client) { ErrorText.Text = "Sélectionnez un client."; return; }
        if (RoomBox.SelectedItem is not RoomItem room) { ErrorText.Text = "Sélectionnez une chambre disponible."; return; }
        var inD = CheckInPicker.SelectedDate!.Value;
        var outD = CheckOutPicker.SelectedDate!.Value;
        var adults = AdultsBox.SelectedItem as int? ?? 1;
        var children = ChildrenBox.SelectedItem as int? ?? 0;

        SaveButton.IsEnabled = false;
        try
        {
            await using var db = AppServices.CreateDb();
            var service = new ReservationService(db);
            if (_reservationId.HasValue)
            {
                await service.UpdateAsync(_reservationId.Value, room.Room.Id, inD, outD, adults, children, NotesBox.Text);
            }
            else
            {
                var res = await service.CreateAsync(client.Id, room.Room.Id, inD, outD, adults, children,
                    ReservationSource.Guichet, AppServices.CurrentUser?.Id, NotesBox.Text);
                if (ConfirmNow.IsChecked == true)
                {
                    await service.ChangeStatusAsync(res.Id, ReservationStatus.Confirmee);
                    await PdfHelper.SendConfirmationAsync(res.Id);
                }
                Dialogs.Success($"Réservation {res.Reference} enregistrée ({res.TotalAmount:N2} {AppServices.Hotel.Currency}).");
            }
            DialogResult = true;
        }
        catch (BusinessException ex) { ErrorText.Text = ex.Message; }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Enregistrement de réservation");
            ErrorText.Text = ex.GetBaseException().Message;
        }
        finally { SaveButton.IsEnabled = true; }
    }
}
