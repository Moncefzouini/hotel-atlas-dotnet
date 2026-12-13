using Microsoft.Data.SqlClient;

namespace Hotel.Core.Donnees;

public interface IDepot<T>
{
    List<T> Lister(string recherche);
    T? Trouver(int id);
    void Ajouter(T element);
    void Modifier(T element);
    void Supprimer(int id);
}

public abstract class DepotBase<T> : IDepot<T> where T : class
{
    protected abstract string NomTable { get; }

    protected abstract T Convertir(SqlDataReader lecteur);

    public abstract List<T> Lister(string recherche);
    public abstract T? Trouver(int id);
    public abstract void Ajouter(T element);
    public abstract void Modifier(T element);

    public virtual void Supprimer(int id)
    {
        using (SqlConnection connexion = BaseDeDonnees.OuvrirConnexion())
        {
            SqlCommand commande = new SqlCommand("DELETE FROM " + NomTable + " WHERE Id = @Id", connexion);
            commande.Parameters.AddWithValue("@Id", id);
            commande.ExecuteNonQuery();
        }
    }

    protected List<T> LireListe(SqlCommand commande)
    {
        List<T> liste = new List<T>();
        using (SqlDataReader lecteur = commande.ExecuteReader())
        {
            while (lecteur.Read())
            {
                liste.Add(Convertir(lecteur));
            }
        }
        return liste;
    }

    protected T? LireUn(SqlCommand commande)
    {
        List<T> liste = LireListe(commande);
        if (liste.Count == 0) return null;
        return liste[0];
    }

    protected static string Motif(string recherche)
    {
        return "%" + recherche.Trim() + "%";
    }
}
