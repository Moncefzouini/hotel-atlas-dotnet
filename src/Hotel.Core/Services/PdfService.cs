using Hotel.Core.Modeles;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Hotel.Core.Services;

public static class PdfService
{
    public static byte[] BonDeReservation(Reservation r)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        Document document = Document.Create(conteneur =>
        {
            conteneur.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.DefaultTextStyle(style => style.FontSize(11));

                page.Header().Column(colonne =>
                {
                    colonne.Item().Text(InfosHotel.Nom).FontSize(24).Bold().FontColor(Colors.Green.Darken3);
                    colonne.Item().Text(InfosHotel.Adresse + "  ·  " + InfosHotel.Telephone).FontColor(Colors.Grey.Darken1);
                    colonne.Item().PaddingTop(15).Text("Bon de réservation " + r.Reference).FontSize(16).Bold();
                });

                page.Content().PaddingTop(20).Column(colonne =>
                {
                    colonne.Spacing(6);
                    Ligne(colonne, "Client", r.NomClient + " (" + r.EmailClient + ")");
                    Ligne(colonne, "Chambre", r.NumeroChambre + " — " + r.NomType);
                    Ligne(colonne, "Arrivée", r.DateArrivee.ToString("dddd dd MMMM yyyy") + " à partir de 14 h");
                    Ligne(colonne, "Départ", r.DateDepart.ToString("dddd dd MMMM yyyy") + " avant 12 h");
                    Ligne(colonne, "Séjour", r.Nuits + " nuit(s) · " + r.NbPersonnes + " personne(s)");
                    Ligne(colonne, "Statut", r.Statut);
                    colonne.Item().PaddingTop(10).LineHorizontal(1).LineColor(Colors.Grey.Lighten1);
                    Ligne(colonne, "Montant total", r.Montant.ToString("N2") + " " + InfosHotel.Devise);
                    Ligne(colonne, "Déjà payé", r.MontantPaye.ToString("N2") + " " + InfosHotel.Devise);
                    Ligne(colonne, "Reste à payer", r.Reste.ToString("N2") + " " + InfosHotel.Devise);
                });

                page.Footer().AlignCenter().Text("Merci de présenter ce bon à la réception. " + InfosHotel.Email)
                    .FontSize(9).FontColor(Colors.Grey.Darken1);
            });
        });

        return document.GeneratePdf();
    }

    private static void Ligne(ColumnDescriptor colonne, string libelle, string valeur)
    {
        colonne.Item().Row(ligne =>
        {
            ligne.ConstantItem(130).Text(libelle).Bold();
            ligne.RelativeItem().Text(valeur);
        });
    }
}
