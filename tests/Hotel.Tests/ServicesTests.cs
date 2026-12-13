using System.Text;
using Hotel.Core.Modeles;
using Hotel.Core.Services;

namespace Hotel.Tests;

public class ServicesTests
{
    [Fact]
    public void Le_montant_vaut_prix_fois_nuits()
    {
        decimal montant = ReservationService.CalculerMontant(700, new DateTime(2026, 7, 1), new DateTime(2026, 7, 4));

        Assert.Equal(2100, montant);
    }

    [Fact]
    public void Un_depart_avant_l_arrivee_est_refuse()
    {
        Assert.Throws<RegleMetierException>(() =>
            ReservationService.CalculerMontant(700, new DateTime(2026, 7, 4), new DateTime(2026, 7, 1)));
    }

    [Fact]
    public void Une_arrivee_dans_le_passe_est_refusee()
    {
        Assert.Throws<RegleMetierException>(() =>
            ReservationService.VerifierDates(DateTime.Today.AddDays(-1), DateTime.Today.AddDays(2)));
    }

    [Fact]
    public void Un_sejour_de_plus_de_30_nuits_est_refuse()
    {
        Assert.Throws<RegleMetierException>(() =>
            ReservationService.VerifierDates(DateTime.Today, DateTime.Today.AddDays(31)));
    }

    [Theory]
    [InlineData(Reservation.EnAttente, Reservation.Confirmee, true)]
    [InlineData(Reservation.EnAttente, Reservation.Annulee, true)]
    [InlineData(Reservation.Confirmee, Reservation.EnSejour, true)]
    [InlineData(Reservation.EnSejour, Reservation.Terminee, true)]
    [InlineData(Reservation.EnAttente, Reservation.EnSejour, false)]
    [InlineData(Reservation.EnSejour, Reservation.Annulee, false)]
    [InlineData(Reservation.Terminee, Reservation.Confirmee, false)]
    [InlineData(Reservation.Annulee, Reservation.Confirmee, false)]
    public void Seules_certaines_transitions_sont_autorisees(string actuel, string nouveau, bool attendu)
    {
        Assert.Equal(attendu, ReservationService.TransitionAutorisee(actuel, nouveau));
    }

    [Fact]
    public void Chaque_reference_est_unique()
    {
        string premiere = ReservationService.NouvelleReference();
        string seconde = ReservationService.NouvelleReference();

        Assert.StartsWith("RES-", premiere);
        Assert.Equal(16, premiere.Length);
        Assert.NotEqual(premiere, seconde);
    }

    [Fact]
    public void Le_mot_de_passe_est_hache_puis_verifie()
    {
        string hash = MotDePasse.Hacher("Admin@123");

        Assert.NotEqual("Admin@123", hash);
        Assert.True(MotDePasse.Verifier("Admin@123", hash));
        Assert.False(MotDePasse.Verifier("mauvais", hash));
        Assert.False(MotDePasse.EstAssezLong("court"));
    }

    [Fact]
    public void Une_ligne_csv_protege_les_points_virgules()
    {
        string ligne = ExportCsv.Ligne("Chambre 101", "Wi-Fi; TV", 450);

        Assert.Equal("Chambre 101;\"Wi-Fi; TV\";450", ligne);
    }

    [Fact]
    public void L_export_ecrit_l_en_tete_puis_une_ligne_par_element()
    {
        string chemin = Path.GetTempFileName();
        List<IExportable> clients = new List<IExportable>
        {
            new Client("Sara", "Benjelloun", "sara@exemple.com", "Rabat"),
            new Client("Omar", "Berrada", "omar@exemple.com", "Tanger")
        };

        int nombre = ExportCsv.Exporter(chemin, clients);
        string[] lignes = File.ReadAllLines(chemin, Encoding.UTF8);
        File.Delete(chemin);

        Assert.Equal(2, nombre);
        Assert.Equal(3, lignes.Length);
        Assert.StartsWith("Prénom;Nom;E-mail", lignes[0]);
        Assert.StartsWith("Sara;Benjelloun", lignes[1]);
    }

    [Fact]
    public void Le_bon_de_reservation_est_un_vrai_pdf()
    {
        Reservation reservation = new Reservation
        {
            Reference = "RES-260101-TEST1",
            NomClient = "Sara Benjelloun",
            EmailClient = "sara@exemple.com",
            NumeroChambre = "101",
            NomType = "Chambre Double",
            DateArrivee = new DateTime(2026, 7, 1),
            DateDepart = new DateTime(2026, 7, 4),
            Montant = 2100
        };

        byte[] pdf = PdfService.BonDeReservation(reservation);

        Assert.True(pdf.Length > 1000);
        Assert.Equal("%PDF", Encoding.ASCII.GetString(pdf, 0, 4));
    }

    [Fact]
    public void Sans_configuration_smtp_l_email_n_est_pas_envoye()
    {
        EmailService.Utilisateur = "";
        Reservation reservation = new Reservation { Reference = "RES-TEST", EmailClient = "sara@exemple.com" };

        string resultat = EmailService.EnvoyerAnnulation(reservation);

        Assert.StartsWith("E-mail non envoyé", resultat);
    }
}
