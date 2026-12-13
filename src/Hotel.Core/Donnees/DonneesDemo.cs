using Hotel.Core.Modeles;
using Hotel.Core.Services;

namespace Hotel.Core.Donnees;

public static class DonneesDemo
{
    public static void Inserer()
    {
        AjouterEmployes();
        List<TypeChambre> types = AjouterTypes();
        List<Chambre> chambres = AjouterChambres(types);
        List<Client> clients = AjouterClients();
        AjouterReservations(chambres, clients);
    }

    private static void AjouterEmployes()
    {
        EmployeDepot depot = new EmployeDepot();
        depot.Ajouter(NouvelEmploye(Employe.RoleAdministrateur, "admin", "Admin@123", "Karim", "Amrani"));
        depot.Ajouter(NouvelEmploye(Employe.RoleManager, "manager", "Manager@123", "Salma", "Bennani"));
        depot.Ajouter(NouvelEmploye(Employe.RoleReceptionniste, "reception", "Recep@123", "Youssef", "Alami"));
    }

    private static Employe NouvelEmploye(string role, string identifiant, string motDePasse, string prenom, string nom)
    {
        Employe employe = Employe.Creer(role);
        employe.Identifiant = identifiant;
        employe.MotDePasseHash = MotDePasse.Hacher(motDePasse);
        employe.Prenom = prenom;
        employe.Nom = nom;
        employe.Email = identifiant + "@hotel-atlas.ma";
        return employe;
    }

    private static List<TypeChambre> AjouterTypes()
    {
        List<TypeChambre> types = new List<TypeChambre>
        {
            NouveauType("Chambre Simple", 1, 18, 450, "simple.jpg", "Wi-Fi, TV, Climatisation, Douche",
                "Chambre confortable pour une personne, idéale pour les voyages d'affaires."),
            NouveauType("Chambre Twin", 2, 22, 650, "twin.jpg", "Wi-Fi, TV, Climatisation, 2 lits simples, Bureau",
                "Deux lits séparés, idéale pour des amis ou des collègues en déplacement."),
            NouveauType("Chambre Double", 2, 24, 700, "double.jpg", "Wi-Fi, TV, Climatisation, Minibar, Baignoire",
                "Chambre spacieuse avec un grand lit double et vue sur la ville."),
            NouveauType("Chambre Supérieure Vue Ville", 2, 28, 850, "superieure.jpg", "Wi-Fi, TV, Minibar, Bureau, Baie vitrée",
                "Grande baie vitrée sur les lumières de Casablanca et coin bureau."),
            NouveauType("Chambre Vue Piscine", 2, 30, 1050, "piscine.jpg", "Wi-Fi, TV, Climatisation, Terrasse privée",
                "Terrasse privée avec vue sur la piscine et les jardins de l'hôtel."),
            NouveauType("Chambre Familiale", 4, 36, 1100, "family.jpg", "Wi-Fi, TV, Climatisation, Minibar, 2 lits doubles",
                "Parfaite pour les familles : deux lits doubles et un coin salon."),
            NouveauType("Chambre Deluxe Vue Mer", 2, 32, 1250, "mer.jpg", "Wi-Fi, TV, Balcon vue mer, Baignoire",
                "Balcon face à l'océan Atlantique et salle de bain avec baignoire."),
            NouveauType("Suite Junior", 3, 45, 1600, "junior.jpg", "Wi-Fi, TV, Salon, Machine à café, Balcon",
                "Suite élégante avec salon séparé et balcon privé."),
            NouveauType("Suite Marocaine", 3, 55, 2100, "riad.jpg", "Wi-Fi, TV, Salon marocain, Zellige, Patio",
                "Esprit riad : zellige, bois sculpté, salon marocain et patio intérieur."),
            NouveauType("Suite Exécutive", 2, 60, 2400, "executive.jpg", "Wi-Fi, 2 TV, Salon, Bureau, Accès lounge",
                "Chambre et salon séparés, pensée pour les séjours d'affaires."),
            NouveauType("Suite Royale", 4, 80, 3200, "royal.jpg", "Wi-Fi, 2 TV, Salon, Jacuzzi, Terrasse",
                "Notre suite la plus prestigieuse, avec terrasse panoramique et jacuzzi."),
        };

        TypeChambreDepot depot = new TypeChambreDepot();
        foreach (TypeChambre type in types)
        {
            depot.Ajouter(type);
        }
        return types;
    }

    private static TypeChambre NouveauType(string nom, int capacite, int superficie, decimal prix, string image,
        string equipements, string description)
    {
        TypeChambre type = new TypeChambre();
        type.Nom = nom;
        type.Capacite = capacite;
        type.Superficie = superficie;
        type.PrixNuit = prix;
        type.Image = image;
        type.Equipements = equipements;
        type.Description = description;
        return type;
    }

    private static List<Chambre> AjouterChambres(List<TypeChambre> types)
    {
        int[] nombreParType = { 4, 3, 4, 3, 3, 4, 3, 4, 3, 3, 2 };
        ChambreDepot depot = new ChambreDepot();
        List<Chambre> chambres = new List<Chambre>();

        for (int i = 0; i < types.Count; i++)
        {
            int etage = i / 2 + 1;
            for (int k = 1; k <= nombreParType[i]; k++)
            {
                Chambre chambre = new Chambre();
                chambre.Numero = (etage * 100 + (i % 2) * 10 + k).ToString();
                chambre.Etage = etage;
                chambre.TypeChambreId = types[i].Id;
                chambre.NomType = types[i].Nom;
                chambre.PrixNuit = types[i].PrixNuit;
                chambre.Capacite = types[i].Capacite;
                depot.Ajouter(chambre);
                chambres.Add(chambre);
            }
        }

        chambres[5].Statut = Chambre.Maintenance;
        chambres[5].Notes = "Remplacement de la climatisation";
        depot.Modifier(chambres[5]);
        return chambres;
    }

    private static List<Client> AjouterClients()
    {
        string[,] noms =
        {
            { "Amine", "El Idrissi", "Casablanca", "Marocaine" }, { "Sara", "Benjelloun", "Rabat", "Marocaine" },
            { "Mehdi", "Tazi", "Fès", "Marocaine" }, { "Nadia", "Chraibi", "Marrakech", "Marocaine" },
            { "Julien", "Martin", "Lyon", "Française" }, { "Laura", "Garcia", "Madrid", "Espagnole" },
            { "Omar", "Berrada", "Tanger", "Marocaine" }, { "Imane", "Fassi", "Agadir", "Marocaine" },
            { "Karim", "Lahlou", "Casablanca", "Marocaine" }, { "Emma", "Schmidt", "Berlin", "Allemande" },
            { "Hamza", "Ouazzani", "Meknès", "Marocaine" }, { "Lina", "Kettani", "Oujda", "Marocaine" },
        };

        ClientDepot depot = new ClientDepot();
        List<Client> clients = new List<Client>();
        for (int i = 0; i < noms.GetLength(0); i++)
        {
            string email = (noms[i, 0] + "." + noms[i, 1]).Replace(" ", "").ToLower() + "@exemple.com";
            Client client = new Client(noms[i, 0], noms[i, 1], email, noms[i, 2]);
            client.Nationalite = noms[i, 3];
            client.Telephone = "+212 6 " + (10 + i) + " " + (20 + i) + " " + (30 + i) + " " + (40 + i);
            client.PieceIdentite = "AB" + (123456 + i * 731);
            depot.Ajouter(client);
            clients.Add(client);
        }

        Client demo = new Client("Client", "Démo", "client@demo.ma", "Casablanca");
        demo.Nationalite = "Marocaine";
        demo.MotDePasseHash = MotDePasse.Hacher("Client@123");
        depot.Ajouter(demo);
        clients.Add(demo);
        return clients;
    }

    private static void AjouterReservations(List<Chambre> chambres, List<Client> clients)
    {
        Random hasard = new Random(42);
        ReservationDepot reservations = new ReservationDepot();
        PaiementDepot paiements = new PaiementDepot();

        foreach (Chambre chambre in chambres)
        {
            if (chambre.Statut != Chambre.Disponible) continue;

            DateTime jour = DateTime.Today.AddDays(-60 + hasard.Next(0, 8));
            while (jour < DateTime.Today.AddDays(30))
            {
                Reservation reservation = new Reservation();
                reservation.Reference = ReservationService.NouvelleReference();
                reservation.ClientId = clients[hasard.Next(clients.Count)].Id;
                reservation.ChambreId = chambre.Id;
                reservation.DateArrivee = jour;
                reservation.DateDepart = jour.AddDays(hasard.Next(1, 6));
                reservation.NbPersonnes = hasard.Next(1, chambre.Capacite + 1);
                reservation.Montant = ReservationService.CalculerMontant(chambre.PrixNuit, reservation.DateArrivee, reservation.DateDepart);
                reservation.Origine = hasard.Next(3) == 0 ? Reservation.EnLigne : Reservation.Guichet;
                reservation.DateCreation = jour.AddDays(-hasard.Next(3, 30));
                reservation.Statut = StatutDemo(reservation, hasard);
                reservations.Ajouter(reservation);

                decimal paye = 0;
                if (reservation.Statut == Reservation.Terminee) paye = reservation.Montant;
                else if (reservation.Statut != Reservation.Annulee && hasard.Next(2) == 0) paye = Math.Round(reservation.Montant * 0.3m, 2);
                if (paye > 0)
                {
                    Paiement paiement = new Paiement();
                    paiement.ReservationId = reservation.Id;
                    paiement.Montant = paye;
                    paiement.Mode = Paiement.Modes[hasard.Next(Paiement.Modes.Length)];
                    paiement.DatePaiement = reservation.DateCreation.AddHours(2);
                    paiements.Ajouter(paiement);
                }

                jour = reservation.DateDepart.AddDays(hasard.Next(0, 5));
            }
        }
    }

    private static string StatutDemo(Reservation reservation, Random hasard)
    {
        if (reservation.DateDepart <= DateTime.Today)
            return hasard.Next(10) == 0 ? Reservation.Annulee : Reservation.Terminee;
        if (reservation.DateArrivee <= DateTime.Today)
            return Reservation.EnSejour;
        return hasard.Next(4) == 0 ? Reservation.EnAttente : Reservation.Confirmee;
    }
}
