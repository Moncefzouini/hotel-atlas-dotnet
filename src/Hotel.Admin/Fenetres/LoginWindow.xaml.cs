using System.Windows;
using Hotel.Core.Donnees;
using Hotel.Core.Modeles;
using Hotel.Core.Services;

namespace Hotel.Admin.Fenetres;

public partial class LoginWindow : Window
{
    private int echecs = 0;

    public LoginWindow()
    {
        InitializeComponent();
        txtIdentifiant.Focus();
    }

    private void Connexion_Click(object sender, RoutedEventArgs e)
    {
        txtErreur.Text = "";
        if (echecs >= 5)
        {
            txtErreur.Text = "Trop d'essais. Fermez l'application et réessayez plus tard.";
            return;
        }

        EmployeDepot depot = new EmployeDepot();
        Employe? employe = depot.TrouverParIdentifiant(txtIdentifiant.Text);

        if (employe == null || !MotDePasse.Verifier(txtMotDePasse.Password, employe.MotDePasseHash))
        {
            echecs++;
            Journal.Info("Échec de connexion pour « " + txtIdentifiant.Text + " »");
            txtErreur.Text = "Identifiant ou mot de passe incorrect.";
            return;
        }

        if (!employe.Actif)
        {
            txtErreur.Text = "Ce compte est désactivé.";
            return;
        }

        depot.EnregistrerConnexion(employe.Id);
        Session.Employe = employe;
        Journal.Info(employe.Description() + " connecté");
        DialogResult = true;
    }
}
