// ============================================================================================
//  Fichier      : Hotel.Core/Services/PdfService.cs
//  Responsable  : Reda
//  Rôle         : Génère le bon de réservation PDF avec QuestPDF.
//  À retenir    : Le PDF contient le client, la chambre, le détail du prix, les paiements et le QR code.
// ============================================================================================
using System.Globalization;
using Hotel.Core.Entities;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Hotel.Core.Services;

/// <summary>Génération du bon de réservation PDF (avec QR code) via QuestPDF.</summary>
public static class PdfService
{
    private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");
    private const string Primary = "#1F3A5F";

    static PdfService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    /// <param name="r">Réservation avec Client, Room.RoomType(.SeasonalRates) et Payments chargés.</param>
    public static byte[] GenerateVoucher(Reservation r, HotelInfo hotel)
    {
        var qr = QrCodeService.ForReservation(r, hotel);
        var nights = r.Room?.RoomType != null
            ? PricingService.Breakdown(r.Room.RoomType, r.CheckIn, r.CheckOut)
            : Array.Empty<NightPrice>();
        string Money(decimal v) => $"{v.ToString("N2", Fr)} {hotel.Currency}";

        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(36);
            page.DefaultTextStyle(t => t.FontSize(10).FontColor(Colors.Grey.Darken4));

            page.Header().Column(col =>
            {
                col.Item().Row(row =>
                {
                    row.RelativeItem().Column(c =>
                    {
                        c.Item().Text(hotel.Name).FontSize(22).Bold().FontColor(Primary);
                        c.Item().Text(hotel.Address).FontColor(Colors.Grey.Darken1);
                        c.Item().Text($"{hotel.Phone} · {hotel.Email}").FontColor(Colors.Grey.Darken1);
                    });
                    row.ConstantItem(170).AlignRight().Column(c =>
                    {
                        c.Item().AlignRight().Text("BON DE RÉSERVATION").Bold().FontSize(12).FontColor(Primary);
                        c.Item().AlignRight().Text(r.Reference).FontSize(14).Bold();
                        c.Item().AlignRight().Text($"Émis le {DateTime.Now.ToString("g", Fr)}").FontSize(8);
                    });
                });
                col.Item().PaddingTop(8).LineHorizontal(2).LineColor(Primary);
            });

            page.Content().PaddingVertical(14).Column(col =>
            {
                col.Spacing(14);

                col.Item().Row(row =>
                {
                    row.RelativeItem().Column(c =>
                    {
                        Section(c, "Client");
                        Line(c, "Nom", r.Client?.FullName);
                        Line(c, "E-mail", r.Client?.Email);
                        Line(c, "Téléphone", r.Client?.Phone);
                        Line(c, "Pièce d'identité", r.Client?.IdDocument);

                        Section(c, "Séjour", 10);
                        Line(c, "Arrivée", r.CheckIn.ToString("dddd d MMMM yyyy", Fr) + " (à partir de 14h)");
                        Line(c, "Départ", r.CheckOut.ToString("dddd d MMMM yyyy", Fr) + " (avant 12h)");
                        Line(c, "Nuits", r.Nights.ToString());
                        Line(c, "Chambre", $"N° {r.Room?.Number} – {r.Room?.RoomType?.Name} (étage {r.Room?.Floor})");
                        Line(c, "Occupants", $"{r.Adults} adulte(s), {r.Children} enfant(s)");
                        Line(c, "Statut", r.Status.Label());
                    });
                    row.ConstantItem(150).AlignRight().Column(c =>
                    {
                        c.Item().Width(140).Image(qr);
                        c.Item().AlignCenter().Text("Présentez ce code à la réception").FontSize(7)
                            .FontColor(Colors.Grey.Darken1);
                    });
                });

                col.Item().Column(c =>
                {
                    Section(c, "Détail du tarif");
                    c.Item().Table(t =>
                    {
                        t.ColumnsDefinition(cd => { cd.RelativeColumn(2); cd.RelativeColumn(3); cd.RelativeColumn(2); });
                        t.Header(h =>
                        {
                            foreach (var title in new[] { "Nuit du", "Tarif", "Prix" })
                                h.Cell().Background(Primary).Padding(4).Text(title).FontColor(Colors.White).Bold();
                        });
                        var i = 0;
                        foreach (var n in nights)
                        {
                            var bg = i++ % 2 == 0 ? Colors.White : Colors.Grey.Lighten4;
                            t.Cell().Background(bg).Padding(4).Text(n.Date.ToString("ddd dd/MM/yyyy", Fr));
                            t.Cell().Background(bg).Padding(4).Text(n.RateName);
                            t.Cell().Background(bg).Padding(4).AlignRight().Text(Money(n.Price));
                        }
                    });
                });

                col.Item().AlignRight().Width(260).Column(c =>
                {
                    Total(c, "Montant total", Money(r.TotalAmount), true);
                    Total(c, "Déjà payé", Money(r.PaidAmount), false);
                    Total(c, "Reste à payer", Money(r.Balance), true);
                });

                if (r.Payments.Count > 0)
                {
                    col.Item().Column(c =>
                    {
                        Section(c, "Paiements");
                        foreach (var p in r.Payments.OrderBy(p => p.PaidAt))
                            c.Item().Text($"• {p.PaidAt.ToString("g", Fr)} – {p.Method.Label()} – {Money(p.Amount)}" +
                                          (string.IsNullOrEmpty(p.TransactionRef) ? "" : $" (réf. {p.TransactionRef})"));
                    });
                }

                col.Item().Background(Colors.Grey.Lighten4).Padding(10).Column(c =>
                {
                    c.Item().Text("Conditions").Bold();
                    c.Item().Text("Annulation gratuite jusqu'à 48 h avant l'arrivée. Le solde est réglé à la réception " +
                                  "lors du check-in. Une pièce d'identité sera demandée à l'arrivée.").FontSize(9);
                });
            });

            page.Footer().AlignCenter().Text(t =>
            {
                t.DefaultTextStyle(s => s.FontSize(8).FontColor(Colors.Grey.Darken1));
                t.Span($"{hotel.Name} – Merci de votre confiance · Page ");
                t.CurrentPageNumber();
                t.Span(" / ");
                t.TotalPages();
            });
        })).GeneratePdf();
    }

    private static void Section(ColumnDescriptor c, string title, float top = 0) =>
        c.Item().PaddingTop(top).PaddingBottom(4).Text(title.ToUpper()).Bold().FontSize(9).FontColor(Primary);

    private static void Line(ColumnDescriptor c, string label, string? value) =>
        c.Item().Text(t =>
        {
            t.Span($"{label} : ").SemiBold();
            t.Span(string.IsNullOrWhiteSpace(value) ? "—" : value);
        });

    private static void Total(ColumnDescriptor c, string label, string value, bool bold) =>
        c.Item().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(3).Row(row =>
        {
            var l = row.RelativeItem().Text(label);
            var v = row.RelativeItem().AlignRight().Text(value);
            if (bold) { l.Bold(); v.Bold(); }
        });
}
