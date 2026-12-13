using System.Windows;
using Hotel.Core.Donnees;
using Hotel.Core.Modeles;
using Hotel.Core.Services;

namespace Hotel.Admin.Fenetres;

public partial class EmployeWindow : Window
{
    private readonly Employe employe;

    public EmployeWindow(Employe employe)
    {
        InitializeComponent();
        this.employe = employe;
        DataContext = employe;
        cmbRole.ItemsSource = Employe.Roles;
        cmbRole.SelectedItem = employe.Role;

        if (employe.Id == 0)
        {
            Title = "Nouvel employé";
        }
        else
        {
            Title = "Modifier " + employe.NomComplet;
            lblMotDePasse.Content = "Nouveau mot de passe";
        }
    }

    private void Enregistrer_Click(object sender, RoutedEventArgs e)
    {
        if (!Outils.Valider(employe)) return;

        string role = (string)cmbRole.SelectedItem;
        string motDePasse = txtMotDePasse.Password;

        if (employe.Id == Session.Employe!.Id && (role != Employe.RoleAdministrateur || !employe.Actif))
        {
            Outils.Info("Vous ne pouvez pas retirer votre propre rôle d'administrateur ni désactiver votre compte.");
            return;
        }
        if (employe.Id == 0 && motDePasse == "")
        {
            Outils.Info("Saisissez un mot de passe pour le nouvel employé.");
            return;
        }
        if (motDePasse != "" && !MotDePasse.EstAssezLong(motDePasse))
        {
            Outils.Info("Le mot de passe doit contenir au moins 8 caractères.");
            return;
        }

        Employe resultat = Employe.Creer(role);
        resultat.Id = employe.Id;
        resultat.Prenom = employe.Prenom;
        resultat.Nom = employe.Nom;
        resultat.Email = employe.Email;
        resultat.Telephone = employe.Telephone;
        resultat.Identifiant = employe.Identifiant;
        resultat.Actif = employe.Actif;
        resultat.MotDePasseHash = motDePasse == "" ? employe.MotDePasseHash : MotDePasse.Hacher(motDePasse);

        Outils.Executer(() =>
        {
            EmployeDepot depot = new EmployeDepot();
            if (resultat.Id == 0) depot.Ajouter(resultat);
            else depot.Modifier(resultat);
            Journal.Info("Employé " + resultat.Description() + " enregistré par " + Session.Employe.Identifiant);
            DialogResult = true;
        });
    }
}
