using System.Net;
using System.Net.Mail;
using Hotel.Core.Modeles;

namespace Hotel.Core.Services;

public static class EmailService
{
    public static string Serveur { get; set; } = "smtp.gmail.com";
    public static int Port { get; set; } = 587;
    public static string Utilisateur { get; set; } = "";
    public static string MotDePasseSmtp { get; set; } = "";

    public static bool EstConfigure
    {
        get { return Utilisateur != "" && MotDePasseSmtp != ""; }
    }

    public static void Envoyer(string destinataire, string sujet, string corpsHtml, byte[]? pdf, string nomPdf)
    {
        if (!EstConfigure) throw new InvalidOperationException("le serveur d'envoi (SMTP) n'est pas configuré");

        using (MailMessage message = new MailMessage())
        using (SmtpClient smtp = new SmtpClient(Serveur, Port))
        {
            message.From = new MailAddress(Utilisateur, InfosHotel.Nom);
            message.To.Add(destinataire);
            message.Subject = sujet;
            message.Body = corpsHtml;
            message.IsBodyHtml = true;
            if (pdf != null) message.Attachments.Add(new Attachment(new MemoryStream(pdf), nomPdf, "application/pdf"));

            smtp.EnableSsl = true;
            smtp.Credentials = new NetworkCredential(Utilisateur, MotDePasseSmtp);
            smtp.Send(message);
        }
    }

    public static string EnvoyerConfirmation(Reservation r)
    {
        string corps = "<h2>" + InfosHotel.Nom + "</h2>" +
                       "<p>Bonjour " + r.NomClient + ",</p>" +
                       "<p>Votre réservation <b>" + r.Reference + "</b> est confirmée : chambre " + r.NumeroChambre + " (" + r.NomType + "), " +
                       "du " + r.DateArrivee.ToString("dd/MM/yyyy") + " au " + r.DateDepart.ToString("dd/MM/yyyy") + ".</p>" +
                       "<p>Montant : " + r.Montant.ToString("N2") + " " + InfosHotel.Devise + ". Votre bon de réservation est joint.</p>" +
                       "<p>À bientôt !</p>";
        return EnvoyerSansErreur(r, "Confirmation de votre réservation " + r.Reference, corps, PdfService.BonDeReservation(r));
    }

    public static string EnvoyerAnnulation(Reservation r)
    {
        string corps = "<h2>" + InfosHotel.Nom + "</h2>" +
                       "<p>Bonjour " + r.NomClient + ",</p>" +
                       "<p>Votre réservation <b>" + r.Reference + "</b> du " + r.DateArrivee.ToString("dd/MM/yyyy") + " a été annulée.</p>" +
                       "<p>Pour toute question : " + InfosHotel.Telephone + ".</p>";
        return EnvoyerSansErreur(r, "Annulation de votre réservation " + r.Reference, corps, null);
    }

    private static string EnvoyerSansErreur(Reservation r, string sujet, string corps, byte[]? pdf)
    {
        try
        {
            Envoyer(r.EmailClient, sujet, corps, pdf, r.Reference + ".pdf");
            Journal.Info("E-mail « " + sujet + " » envoyé à " + r.EmailClient);
            return "E-mail envoyé à " + r.EmailClient + ".";
        }
        catch (Exception ex)
        {
            Journal.Erreur("E-mail non envoyé à " + r.EmailClient, ex);
            return "E-mail non envoyé : " + ex.Message;
        }
    }
}
