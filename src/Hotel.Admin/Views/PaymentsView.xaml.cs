// ============================================================================================
//  Fichier      : Hotel.Admin/Views/PaymentsView.xaml.cs
//  Responsable  : Houssam
//  Rôle         : Paiements : encaissement, remboursement (montant négatif), total, export.
//  À retenir    : Le reçu est envoyé par e-mail au client.
// ============================================================================================
using System.Windows;
using System.Windows.Controls;
using Hotel.Admin.Helpers;
using Hotel.Admin.ViewModels;
using Hotel.Core.Entities;
using Hotel.Core.Services;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace Hotel.Admin.Views;

public partial class PaymentsView : UserControl
{
    private readonly PaymentsViewModel _vm = new();

    public PaymentsView()
    {
        InitializeComponent();
        DataContext = _vm;
        GridHelper.EnableServerSort(Grid, _vm);
        Loaded += async (_, _) => await _vm.LoadAsync();
    }

    /// <summary>Formulaire d'encaissement. reservationId = null : choix de la réservation dans une liste.</summary>
    public static async Task<bool> AddPaymentAsync(int? reservationId)
    {
        var saved = false;
        await Dialogs.Run(async () =>
        {
            await using var db = AppServices.CreateDb();
            var open = await db.Reservations.Include(r => r.Client).Include(r => r.Payments)
                .Where(r => r.Status != ReservationStatus.Annulee && (reservationId == null || r.Id == reservationId))
                .OrderByDescending(r => r.CheckIn).AsNoTracking().ToListAsync();
            var choices = open.Where(r => r.Balance > 0)
                .Select(r => new { r.Id, r.Balance, Display = $"{r.Reference} — {r.Client!.FullName} — reste {r.Balance:N2}" }).ToList();
            if (choices.Count == 0) throw new BusinessException("Aucun solde à encaisser pour cette sélection.");

            var model = new PaymentForm { ReservationId = choices[0].Id, Amount = choices[0].Balance };
            var form = new FormWindow("Encaisser un paiement", model, new FormField[]
            {
                new("Réservation", "ReservationId", FieldKind.Combo, choices, "Display", "Id"),
                new("Montant *", "Amount", FieldKind.Decimal),
                new("Mode de paiement", "Method", FieldKind.Combo, Enum.GetValues<PaymentMethod>()),
                new("Réf. transaction", "TransactionRef"),
                new("Notes", "Notes"),
                new("Envoyer un reçu par e-mail", "SendReceipt", FieldKind.Check)
            }, extraValidation: () => model.Amount <= 0 ? "Le montant doit être positif." : null);
            if (form.ShowDialog() != true) return;

            var service = new ReservationService(db);
            var payment = await service.AddPaymentAsync(model.ReservationId, model.Amount, model.Method, model.TransactionRef, model.Notes);
            if (model.SendReceipt)
            {
                var full = await service.GetFullAsync(model.ReservationId);
                if (full != null) await AppServices.Emails.EnqueueAsync(EmailTemplates.PaymentReceived(full, payment, AppServices.Hotel));
            }
            Log.Information("Paiement encaissé par {User}", AppServices.CurrentUser?.Username);
            saved = true;
            Dialogs.Success($"Paiement de {model.Amount:N2} {AppServices.Hotel.Currency} enregistré.");
        });
        return saved;
    }

    private async void Add_Click(object sender, RoutedEventArgs e)
    {
        if (await AddPaymentAsync(null)) await _vm.LoadAsync();
    }

    private async void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.Selected is not { } p) return;
        if (!AppServices.IsManagerOrAdmin) { Dialogs.Error("Seuls un manager ou un administrateur peuvent supprimer un paiement."); return; }
        if (!Dialogs.Confirm($"Supprimer le paiement de {p.Amount:N2} du {p.PaidAt:g} ?")) return;
        await Dialogs.Run(async () =>
        {
            await using var db = AppServices.CreateDb();
            await db.Payments.Where(x => x.Id == p.Id).ExecuteDeleteAsync();
            Log.Warning("Paiement {Id} ({Amount}) supprimé par {User}", p.Id, p.Amount, AppServices.CurrentUser?.Username);
            await _vm.LoadAsync();
        });
    }

    private async void Export_Click(object sender, RoutedEventArgs e) => await Dialogs.Run(async () =>
        ExportHelper.Export("Paiements", await _vm.GetAllFilteredAsync(), new ExportColumn<Payment>[]
        {
            new("Date", p => p.PaidAt), new("Réservation", p => p.Reservation?.Reference),
            new("Client", p => p.Reservation?.Client?.FullName), new("Montant", p => p.Amount),
            new("Mode", p => p.Method.ToString()), new("Réf. transaction", p => p.TransactionRef), new("Notes", p => p.Notes)
        }));

    private class PaymentForm
    {
        public int ReservationId { get; set; }
        public decimal Amount { get; set; }
        public PaymentMethod Method { get; set; } = PaymentMethod.Especes;
        public string? TransactionRef { get; set; }
        public string? Notes { get; set; }
        public bool SendReceipt { get; set; } = true;
    }
}
