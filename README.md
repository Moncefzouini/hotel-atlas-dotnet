# Hôtel Atlas — Application de réservation d'hôtel (.NET 10)

Mini-projet DotNet 4IIR 2026-27 : gestion des réservations d'un hôtel en deux applications qui partagent la même base SQL Server et la même bibliothèque de code.

Le code est volontairement **simple** : il applique directement les notions du cours (héritage, classes abstraites, interfaces, ADO.NET, WPF).

| Projet | Technologie | Pour qui |
|---|---|---|
| `Hotel.Core` | Bibliothèque de classes : modèles, **ADO.NET** (`SqlConnection`, `SqlCommand`, `SqlDataReader`, `SqlDataAdapter`), services | Partagée |
| `Hotel.Admin` | **WPF** : XAML + code-behind + Binding | Réception, manager, administrateur |
| `Hotel.Web` | **ASP.NET Core MVC** : contrôleurs + vues Razor | Clients |
| `Hotel.Tests` | **xUnit** (29 tests) | — |

## Démarrage rapide

Prérequis : SDK .NET 10, SQL Server Express (instance `.\SQLEXPRESS`, authentification Windows).

```powershell
dotnet build
dotnet run --project src/Hotel.Admin
dotnet run --project src/Hotel.Web
dotnet test
```

Le site s'ouvre sur http://localhost:5226.

Au premier lancement, la base **`HotelAtlasDb`** est créée automatiquement (7 tables) et remplie avec des données de démonstration : 11 types de chambres, 36 chambres, 13 clients, 3 employés et environ 600 réservations. Supprimer la base dans SQL Server réinitialise la démo.

La chaîne de connexion est dans `appsettings.json` de chaque application :

```json
"ConnectionStrings": {
  "Hotel": "Server=.\\SQLEXPRESS;Database=HotelAtlasDb;Trusted_Connection=True;TrustServerCertificate=True;"
}
```

### Comptes de démonstration

| Application | Identifiant | Mot de passe | Rôle |
|---|---|---|---|
| Back-office | `admin` | `Admin@123` | Administrateur |
| Back-office | `manager` | `Manager@123` | Manager |
| Back-office | `reception` | `Recep@123` | Réceptionniste |
| Site web | `client@demo.ma` | `Client@123` | Client |

### E-mails (facultatif)

Pour envoyer les e-mails (confirmation avec le bon PDF, annulation), créer un fichier `appsettings.Local.json` à côté de `appsettings.json` dans `src/Hotel.Admin` et `src/Hotel.Web` :

```json
{ "Smtp": { "Utilisateur": "adresse@gmail.com", "MotDePasse": "mot de passe d'application Gmail" } }
```

Ce fichier est ignoré par Git : le mot de passe n'est jamais publié. Sans lui, l'application fonctionne normalement et l'échec d'envoi est noté dans le journal.

## Les notions du cours dans le code

| Chapitre | Où |
|---|---|
| 4 – Héritage, polymorphisme | `Personne` → `Client`, `Employe` → `Receptionniste`, `Manager` → `Administrateur` (`sealed`) ; `PeutGererEmployes`, `Description()` (`virtual` / `override`) |
| 5 – Classes abstraites | `Personne`, `Employe`, `DepotBase<T>` (membres `abstract` : `Description()`, `Role`, `NomTable`, `Convertir`…) |
| 6 – Interfaces | `IValidable`, `IExportable`, `IDepot<T>` |
| 8 – ADO.NET | `Hotel.Core/Donnees` : requêtes paramétrées, mode connecté (`SqlDataReader`) et déconnecté (`SqlDataAdapter` + `DataTable`) |
| 9 – WPF | `Hotel.Admin` : `Grid`, `StackPanel`, `DockPanel`, `DataGrid`, événements `Click`, `Binding Mode=TwoWay` |

## Fonctionnalités

**Back-office (WPF)** : connexion des employés (BCrypt, 3 rôles), tableau de bord, réservations (recherche des chambres libres, calcul du prix, confirmation, arrivée, départ, annulation), chambres, types de chambres, clients, paiements, employés (administrateur seulement), bon PDF, e-mails, export CSV.

**Site web (MVC)** : catalogue des chambres avec photos, recherche par dates, inscription et connexion, demande de réservation, « Mes réservations », annulation, téléchargement du bon PDF.

**Règles métier** (`ReservationService`) : dates valides (pas dans le passé, 30 nuits maximum), capacité de la chambre, pas de chevauchement, transitions de statut autorisées, paiement jamais supérieur au reste, départ seulement si tout est payé.

```
En attente ──► Confirmée ──► En séjour ──► Terminée
     └─────────────┴──► Annulée
```

## Architecture

```
HotelReservation.slnx
├── src/Hotel.Core
│   ├── Modeles     Personne, Client, Employe (+ filles), TypeChambre, Chambre, Reservation, Paiement, interfaces
│   ├── Donnees     BaseDeDonnees, ScriptBase, DepotBase<T> et les dépôts ADO.NET, DonneesDemo
│   └── Services    ReservationService, StatistiquesService, MotDePasse, PdfService, EmailService, ExportCsv, Journal
├── src/Hotel.Admin App.xaml, Outils.cs, Themes/Styles.xaml, Fenetres/ (8 fenêtres), Pages/ (7 pages)
├── src/Hotel.Web   Program.cs, Controllers/ (Home, Chambres, Compte, Reservations), Models/, Views/
└── tests/Hotel.Tests  ModelesTests.cs, ServicesTests.cs
```

## Équipe

| Membre | Partie | Dossiers |
|---|---|---|
| Moncef Zouini (chef de projet) | Services et qualité : PDF, e-mails, export CSV, journal, tests | `Hotel.Core/Services` (Pdf, Email, ExportCsv, Journal), `tests/Hotel.Tests` |
| Rida Boudlane | Modèle de données, ADO.NET, règles métier | `Hotel.Core/Modeles`, `Hotel.Core/Donnees`, `ReservationService`, `StatistiquesService`, `MotDePasse` |
| Houssam Eddine Echarfi | Back-office WPF | `Hotel.Admin` |
| Othmane El Gouffi | Site web | `Hotel.Web` |

## Bibliothèques utilisées

Microsoft.Data.SqlClient, BCrypt.Net-Next, QuestPDF (licence Community), Microsoft.Extensions.Configuration.Json, Bootstrap 5, xUnit.

## Photos des chambres

Les photos viennent d'[Unsplash](https://unsplash.com) (licence Unsplash, utilisation gratuite). Elles sont dans `src/Hotel.Web/wwwroot/images` ; la liste des photographes est dans `CREDITS.md` du même dossier.
