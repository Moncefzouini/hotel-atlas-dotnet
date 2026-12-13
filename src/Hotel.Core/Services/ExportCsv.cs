using System.Text;
using Hotel.Core.Modeles;

namespace Hotel.Core.Services;

public static class ExportCsv
{
    public static int Exporter(string chemin, IEnumerable<IExportable> elements)
    {
        int nombre = 0;
        using (StreamWriter ecrivain = new StreamWriter(chemin, false, new UTF8Encoding(true)))
        {
            foreach (IExportable element in elements)
            {
                if (nombre == 0) ecrivain.WriteLine(element.EnTeteCsv);
                ecrivain.WriteLine(element.LigneCsv());
                nombre++;
            }
        }
        return nombre;
    }

    public static string Ligne(params object?[] valeurs)
    {
        List<string> champs = new List<string>();
        foreach (object? valeur in valeurs)
        {
            string texte = valeur?.ToString() ?? "";
            if (texte.Contains(';') || texte.Contains('"'))
                texte = "\"" + texte.Replace("\"", "\"\"") + "\"";
            champs.Add(texte);
        }
        return string.Join(";", champs);
    }
}
