// ============================================================================================
//  Fichier      : Hotel.Admin/Views/ReservationsView.xaml.cs
//  Responsable  : Houssam
//  Rôle         : Liste des réservations et actions : créer, confirmer, check-in/out, annuler, PDF, QR.
//  À retenir    : Chaque bouton appelle ReservationService puis rafraîchit la liste.
// ============================================================================================
using System.Windows;
using System.Windows.Controls;
using Hotel.Admin.Helpers;
using Hotel.Admin.ViewModels;
using Hotel.Core.Entities;
using Hotel.Core.Services;

namespace Hotel.Admin.Views;

public partial class ReservationsView : UserControl
{
    private readonly ReservationsViewModel _vm = new();

    public ReservationsView()
    {
        InitializeComponent();
        DataContext = _vm;
        GridHelper.EnableServerSort(Grid, _vm);
        Loaded += async (_, _) => await _vm.LoadAsync();
    }

    private Reservation? Current => _vm.Selected ?? NotifyNone();
    private static Reservation? NotifyNone() { Dialogs.Info("Sélectionnez d'abord une réservation."); return null; }

    private async void Add_Click(object sender, RoutedEventArgs e)
    {
        if (new ReservationEditWindow(null) { Owner = Window.GetWindow(this) }.ShowDialog() == true) await _vm.LoadAsync();
    }

    private async void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (Current is not { } r) return;
        if (new ReservationEditWindow(r.Id) { Owner = Window.GetWindow(this) }.ShowDialog() == true) await _vm.LoadAsync();
    }

    private async Task ChangeStatus(ReservationStatus status, string question, Func<int, Task>? after = null)
    {
        if (Current is not { } r) return;
        if (!Dialogs.Confirm(string.Format(question, r.Reference, r.Client?.FullName))) return;
        await Dialogs.Run(async () =>
        {
            await using var db = AppServices.CreateDb();
            await new ReservationService(db).ChangeStatusAsync(r.Id, status);
            if (after != null) await after(r.Id);
            Dialogs.Success($"{r.Reference} : {status.Label()}");
            await _vm.LoadAsync();
        });
    }

    private async void Confirm_Click(object sender, RoutedEventArgs e) =>
        await ChangeStatus(ReservationStatus.Confirmee, "Confirmer la réservation {0} de {1} ?\nUn e-mail de confirmation avec le bon PDF sera envoyé au client.",
            async id => await PdfHelper.SendConfirmationAsync(id));

    private async void CheckIn_Click(object sender, RoutedEventArgs e)
    {
        if (Current is { Balance: > 0 } r &&
            !Dialogs.Confirm($"Il reste {r.Balance:N2} {AppServices.Hotel.Currency} à payer. Effectuer le check-in quand même ?")) return;
        await ChangeStatus(ReservationStatus.Arrivee, "Enregistrer l'arrivée (check-in) pour {0} – {1} ?");
    }

    private async void CheckOut_Click(object sender, RoutedEventArgs e)
    {
        if (Current is { Balance: > 0 } r)
        {
            Dialogs.Error($"Le solde n'est pas réglé ({r.Balance:N2} {AppServices.Hotel.Currency}). Enregistrez le paiement avant le check-out.");
            return;
        }
        await ChangeStatus(ReservationStatus.Partie, "Enregistrer le départ (check-out) pour {0} – {1} ?");
    }

    private async void Cancel_Click(object sender, RoutedEventArgs e) =>
        await ChangeStatus(ReservationStatus.Annulee, "Annuler la réservation {0} de {1} ?\nLe client sera prévenu par e-mail.",
            async id =>
            {
                await using var db = AppServices.CreateDb();
                var full = await new ReservationService(db).GetFullAsync(id);
                if (full != null) await AppServices.Emails.EnqueueAsync(EmailTemplates.ReservationCancelled(full, AppServices.Hotel));
            });

    private async void Payment_Click(object sender, RoutedEventArgs e)
    {
        if (Current is not { } r) return;
        if (await PaymentsView.AddPaymentAsync(r.Id)) await _vm.LoadAsync();
    }

    private async void Pdf_Click(object sender, RoutedEventArgs e)
    {
        if (Current is not { } r) return;
        await Dialogs.Run(() => PdfHelper.OpenVoucherAsync(r.Id));
    }

    private async void Qr_Click(object sender, RoutedEventArgs e)
    {
        if (Current is not { } r) return;
        await Dialogs.Run(async () =>
        {
            await using var db = AppServices.CreateDb();
            var full = await new ReservationService(db).GetFullAsync(r.Id) ?? throw new BusinessException("Réservation introuvable.");
            new QrWindow(full) { Owner = Window.GetWindow(this) }.ShowDialog();
        });
    }

    private async void Email_Click(object sender, RoutedEventArgs e)
    {
        if (Current is not { } r) return;
        if (r.Status == ReservationStatus.Annulee) { Dialogs.Error("La réservation est annulée."); return; }
        await Dialogs.Run(async () =>
        {
            await PdfHelper.SendConfirmationAsync(r.Id);
            Dialogs.Success($"L'e-mail de confirmation pour {r.Client?.Email} est dans la boîte d'envoi (menu E-mails).");
        });
    }

    private async void Export_Click(object sender, RoutedEventArgs e) => await Dialogs.Run(async () =>
        ExportHelper.Export("Reservations", await _vm.GetAllFilteredAsync(), new ExportColumn<Reservation>[]
        {
            new("Référence", r => r.Reference), new("Client", r => r.Client?.FullName), new("Email", r => r.Client?.Email),
            new("Chambre", r => r.Room?.Number), new("Type", r => r.Room?.RoomType?.Name),
            new("Arrivée", r => r.CheckIn), new("Départ", r => r.CheckOut), new("Nuits", r => r.Nights),
            new("Adultes", r => r.Adults), new("Enfants", r => r.Children),
            new("Montant", r => r.TotalAmount), new("Payé", r => r.PaidAmount), new("Reste", r => r.Balance),
            new("Statut", r => r.Status.ToString()), new("Origine", r => r.Source.ToString()), new("Créée le", r => r.CreatedAt)
        }));
}
