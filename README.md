# Hôtel Atlas — Application de réservation d'hôtel (.NET 10)

Mini-projet DotNet 2026-27 : gestion des réservations d'un hôtel en deux parties qui partagent la même base de données.

| Partie | Technologie | Public |
|---|---|---|
| **Back-office** (`Hotel.Admin`) | WPF (.NET 10, MVVM avec CommunityToolkit.Mvvm) | Administrateurs, managers, réceptionnistes |
| **Front-office** (`Hotel.Web`) | ASP.NET Core MVC (.NET 10) | Clients |
| **Couche métier / données** (`Hotel.Core`) | Entity Framework Core 10 + SQL Server | Partagée par les deux applications |
| **Tests** (`Hotel.Tests`) | xUnit (21 tests) | — |

## Démarrage rapide

Prérequis : SDK .NET 10 (Windows pour le back-office WPF).

Front-office Web (https://localhost:7023) :

```powershell
dotnet run --project src/Hotel.Web --launch-profile https
```

Back-office WPF :

```powershell
dotnet run --project src/Hotel.Admin
```

Tests unitaires :

```powershell
dotnet test
```

### Base de données (SQL Server)

Les deux applications utilisent la base **SQL Server `HotelAtlas`** sur l'instance locale SQL Server Express (`.\SQLEXPRESS`, authentification Windows). La connexion se règle dans `appsettings.json` de chaque application :

```json
"ConnectionStrings": {
  "Hotel": "Server=.\\SQLEXPRESS;Database=HotelAtlas;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True"
}
```

Au premier lancement, la base est créée automatiquement puis remplie avec des données de démonstration (11 types de chambres avec photos réelles et tarifs saisonniers, 36 chambres, 13 clients, environ 700 réservations sur 5 mois, des paiements). Supprimer la base `HotelAtlas` dans SQL Server réinitialise la démo.

### Comptes de démonstration

| Application | Identifiant | Mot de passe | Rôle |
|---|---|---|---|
| Back-office | `admin` | `Admin@123` | Admin (tous les écrans, gestion des employés) |
| Back-office | `manager` | `Manager@123` | Manager |
| Back-office | `reception` | `Recep@123` | Réceptionniste |
| Front-office | `client@demo.ma` | `Client@123` | Client |

## Fonctionnalités

### Back-office (WPF)
- **Authentification** des employés (mots de passe hachés avec BCrypt, rôles Admin / Manager / Réceptionniste, comptes désactivables, changement de mot de passe).
- **Gestion des employés/utilisateurs** (réservée à l'Admin) : CRUD, réinitialisation du mot de passe avec envoi par e-mail.
- **Gestion des clients** : CRUD, création de réservation depuis la fiche client.
- **Types de chambres** : CRUD, **galerie d'images** (ajout, image principale, suppression), **tarifs saisonniers**.
- **Chambres et disponibilité** : CRUD, statut (Disponible / Maintenance / HorsService) et **planning visuel** de 7 à 31 jours, avec le taux d'occupation de la période.
- **Réservations** : création ou modification avec recherche des chambres libres et calcul du prix nuit par nuit ; cycle de vie *EnAttente → Confirmée → Arrivée (check-in) → Partie (check-out)* ou *Annulée*.
- **Paiements** : encaissement (espèces, carte, virement, en ligne), contrôle du reste dû, reçu par e-mail, total des paiements filtrés.
- **Alertes** générées automatiquement toutes les 5 minutes : arrivées et départs du jour, check-out en retard, clients non présentés, absence d'acompte, réservations à confirmer, chambres indisponibles. Un badge dans le menu affiche le nombre d'alertes non lues.
- **Tableau de bord** : taux d'occupation, arrivées et départs, montants encaissés et restant dus, graphiques (CA sur 12 mois, occupation prévue sur 14 jours, réservations par statut, CA par type de chambre).
- **Export Excel / CSV** de toutes les listes, avec les filtres en cours. **Import Excel / CSV** des clients et des chambres.
- **QR Code** de la réservation (affichage et export PNG).
- **Bon de réservation PDF** avec QR code (QuestPDF).
- **Notifications par e-mail** : confirmation avec le bon PDF en pièce jointe, annulation, reçu de paiement, création de compte employé.
- Sur toutes les listes : **recherche, filtres, tri en cliquant sur les colonnes et pagination**, exécutés côté base de données.

### Front-office (ASP.NET Core MVC)
- **Création de compte** et connexion (cookie d'authentification, validation côté client et serveur). Un client déjà connu de la réception peut activer son compte en ligne.
- **Recherche de chambres** par dates, nombre de personnes, mot-clé et prix maximum, avec tri et pagination. Le prix exact du séjour est affiché.
- Fiche du type de chambre : carrousel d'images et tarifs saisonniers.
- **Réservation** avec récapitulatif nuit par nuit et acompte en ligne de 30 % (simulé). Un **e-mail de confirmation** est envoyé avec le bon PDF en pièce jointe.
- **Mes réservations** : recherche, filtre par statut, tri et pagination ; détail avec QR code, **téléchargement du bon PDF** et annulation possible jusqu'à 48 h avant l'arrivée.
- Page publique `/Reservations/Verify/{référence}` vers laquelle pointe le QR code : elle vérifie l'authenticité d'un bon.

### Aspects techniques
- **Entity Framework Core** (code-first, `EnsureCreated`) sur **SQL Server**, partagée entre les deux applications.
- **Envoi d'e-mails asynchrone** : les e-mails sont enregistrés dans la table `OutboxEmails` (boîte d'envoi partagée par le site et le back-office), puis envoyés en arrière-plan (un `BackgroundService` côté Web, une tâche de fond côté WPF), avec 3 tentatives et un verrou qui empêche un double envoi.
- **Journaux** Serilog écrits dans la table `Logs` de SQL Server (colonne `Application` = `web` ou `admin`), conservés 30 jours et consultables dans le back-office (menu Journaux).
- Règles métier centralisées dans `Hotel.Core` (disponibilité, chevauchements, capacité, transitions de statut, solde) et couvertes par des tests.

## Configuration des e-mails

Tout est stocké dans SQL Server : rien n'est écrit sur le disque local.

- Les paramètres SMTP sont dans la table `EmailSettings`. Un administrateur les modifie dans le back-office, menu **E-mails > Paramètres SMTP** (avec Gmail : serveur `smtp.gmail.com`, port 587, l'adresse Gmail comme identifiant et un mot de passe d'application de 16 lettres). Le bouton **Envoyer un e-mail de test** vérifie la configuration.
- Tant que les paramètres sont incomplets, les e-mails restent « En attente » dans la boîte d'envoi et partent dès que la configuration est enregistrée. Les e-mails en échec peuvent être renvoyés depuis le même écran.

## Guide de lecture du code

Chaque fichier C# commence par un en-tête **Fichier / Responsable / Rôle / À retenir**. Pour comprendre le projet, lire dans cet ordre :

1. `Hotel.Core/Entities/Entities.cs` : les tables (Client, Room, Reservation, Payment...).
2. `Hotel.Core/Data/HotelDbContext.cs` : comment ces classes deviennent des tables SQL Server.
3. `Hotel.Core/Services/ReservationService.cs` et `PricingService.cs` : les règles métier (disponibilité, prix).
4. `Hotel.Web/Controllers/ReservationsController.cs` : une réservation côté client, du formulaire à l'e-mail.
5. `Hotel.Admin/ViewModels/PagedListViewModel.cs` puis `Views/ReservationsView.xaml.cs` : une liste du back-office.

| Membre | Partie | Dossiers |
|---|---|---|
| Moncef Zouini (chef de projet) | Modèle de données, base SQL Server, règles métier | `Hotel.Core/Entities`, `Data`, `Common`, services Reservation, Pricing, Alert, Dashboard |
| Houssam | Back-office WPF | `Hotel.Admin` |
| Othmane | Site client ASP.NET Core MVC | `Hotel.Web` |
| Reda | Documents, e-mails, journaux, tests | services Pdf, QrCode, DataExchange, Email, `Logging`, `Hotel.Tests` |

## Architecture

```
HotelReservation.sln
├── src/Hotel.Core      Entités, DbContext, services métier (réservation, tarifs, PDF, QR, e-mail, import/export, alertes, tableau de bord), logs
├── src/Hotel.Admin     WPF : Views (XAML), ViewModels (listes paginées), Helpers (formulaire générique, dialogues, export)
├── src/Hotel.Web       MVC : Controllers (Home, Rooms, Account, Reservations), Views Razor, ViewModels
└── tests/Hotel.Tests   Tests xUnit (SQLite en mémoire)
```

### Modèle de données

```mermaid
classDiagram
    class User { Username; FullName; Email; PasswordHash; Role; IsActive }
    class Client { FirstName; LastName; Email; Phone; IdDocument; PasswordHash? }
    class RoomType { Name; Capacity; BasePrice; SizeM2; Amenities }
    class RoomTypeImage { FileName; ContentType; Data; IsMain }
    class SeasonalRate { Name; StartDate; EndDate; PricePerNight }
    class Room { Number; Floor; Status }
    class Reservation { Reference; CheckIn; CheckOut; Adults; Children; TotalAmount; Status; Source }
    class Payment { Amount; PaidAt; Method; TransactionRef }
    class Alert { Key; Category; Message; Severity; IsRead }
    RoomType "1" --> "*" Room
    RoomType "1" --> "*" RoomTypeImage
    RoomType "1" --> "*" SeasonalRate
    Client "1" --> "*" Reservation
    Room "1" --> "*" Reservation
    User "0..1" --> "*" Reservation : créée par
    Reservation "1" --> "*" Payment
    Reservation "0..1" --> "*" Alert
```

### Cycle de vie d'une réservation

```mermaid
stateDiagram-v2
    [*] --> EnAttente : création au guichet
    [*] --> Confirmee : réservation en ligne
    EnAttente --> Confirmee : confirmation + e-mail
    EnAttente --> Annulee
    Confirmee --> Arrivee : check-in
    Confirmee --> Annulee : annulation + e-mail
    Arrivee --> Partie : check-out (solde réglé)
```

Une chambre est **occupée** sur `[CheckIn, CheckOut[` par toute réservation *EnAttente*, *Confirmée* ou *Arrivée*. Deux séjours qui se suivent (départ et arrivée le même jour) ne se chevauchent donc pas.

## Bibliothèques utilisées

EF Core SQL Server (SQLite en mémoire pour les tests), BCrypt.Net-Next, QuestPDF (licence Community), QRCoder, ClosedXML, CsvHelper, MailKit, Serilog, CommunityToolkit.Mvvm, xUnit.

## Photos des chambres

Les photos des types de chambres viennent d'[Unsplash](https://unsplash.com) (licence Unsplash, utilisation gratuite). Elles sont embarquées dans `Hotel.Core/Resources/Rooms` ; la liste des photographes est dans `CREDITS.md` du même dossier. Au démarrage, les images de démonstration de la base sont remplacées par ces photos ; celles ajoutées dans le back-office sont conservées.
