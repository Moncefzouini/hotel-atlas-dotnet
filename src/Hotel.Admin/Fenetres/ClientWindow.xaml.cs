using System.Windows;
using Hotel.Core.Donnees;
using Hotel.Core.Modeles;
using Hotel.Core.Services;

namespace Hotel.Admin.Fenetres;

public partial class ClientWindow : Window
{
    private readonly Client client;

    public ClientWindow(Client client)
    {
        InitializeComponent();
        this.client = client;
        DataContext = client;
        Title = client.Id == 0 ? "Nouveau client" : "Modifier le client";
    }

    public Client Client
    {
        get { return client; }
    }

    private void Enregistrer_Click(object sender, RoutedEventArgs e)
    {
        if (!Outils.Valider(client)) return;

        Outils.Executer(() =>
        {
            ClientDepot depot = new ClientDepot();
            if (client.Id == 0)
            {
                depot.Ajouter(client);
                Journal.Info("Client " + client.Email + " créé");
            }
            else
            {
                depot.Modifier(client);
                Journal.Info("Client " + client.Email + " modifié");
            }
            DialogResult = true;
        });
    }
}
