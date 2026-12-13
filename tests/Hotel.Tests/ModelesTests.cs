using Hotel.Core.Modeles;

namespace Hotel.Tests;

public class ModelesTests
{
    [Fact]
    public void Un_client_est_une_personne()
    {
        Personne personne = new Client("Sara", "Benjelloun", "sara@exemple.com", "Rabat");

        Assert.True(personne is Client);
        Assert.Equal("Sara Benjelloun", personne.ToString());
        Assert.Equal("Client de Rabat", personne.Description());
    }

    [Theory]
    [InlineData(Employe.RoleReceptionniste, typeof(Receptionniste))]
    [InlineData(Employe.RoleManager, typeof(Manager))]
    [InlineData(Employe.RoleAdministrateur, typeof(Administrateur))]
    public void Creer_donne_la_bonne_classe_selon_le_role(string role, Type classeAttendue)
    {
        Employe employe = Employe.Creer(role);

        Assert.IsType(classeAttendue, employe);
        Assert.Equal(role, employe.Role);
    }

    [Fact]
    public void Les_droits_dependent_de_la_classe()
    {
        Employe receptionniste = new Receptionniste();
        Employe manager = new Manager();
        Employe administrateur = new Administrateur();

        Assert.False(receptionniste.PeutSupprimerPaiement);
        Assert.True(manager.PeutSupprimerPaiement);
        Assert.False(manager.PeutGererEmployes);
        Assert.True(administrateur.PeutSupprimerPaiement);
        Assert.True(administrateur.PeutGererEmployes);
        Assert.True(administrateur is Manager);
    }

    [Fact]
    public void Un_client_sans_email_valide_est_refuse()
    {
        IValidable client = new Client("Omar", "Berrada", "omar-sans-arobase", "Tanger");

        Assert.Equal("L'adresse e-mail n'est pas valide.", client.Valider());
    }

    [Fact]
    public void Un_client_complet_est_valide()
    {
        IValidable client = new Client("Omar", "Berrada", "omar@exemple.com", "Tanger");

        Assert.Null(client.Valider());
    }

    [Fact]
    public void Un_type_de_chambre_doit_avoir_un_prix_positif()
    {
        TypeChambre type = new TypeChambre { Nom = "Test", Capacite = 2, PrixNuit = 0 };

        Assert.Equal("Le prix par nuit doit être positif.", type.Valider());
    }

    [Fact]
    public void Une_chambre_doit_avoir_un_type()
    {
        Chambre chambre = new Chambre { Numero = "101", Etage = 1, TypeChambreId = 0 };

        Assert.Equal("Choisissez un type de chambre.", chambre.Valider());
    }

    [Fact]
    public void Une_reservation_calcule_ses_nuits_et_son_reste()
    {
        Reservation reservation = new Reservation
        {
            DateArrivee = new DateTime(2026, 7, 1),
            DateDepart = new DateTime(2026, 7, 4),
            Montant = 2100,
            MontantPaye = 600
        };

        Assert.Equal(3, reservation.Nuits);
        Assert.Equal(1500, reservation.Reste);
        Assert.True(reservation.EstActive);
    }

    [Fact]
    public void Une_reservation_annulee_n_est_plus_active()
    {
        Reservation reservation = new Reservation { Statut = Reservation.Annulee };

        Assert.False(reservation.EstActive);
    }
}
