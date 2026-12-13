// ============================================================================================
//  Fichier      : Hotel.Core/Services/DataExchangeService.cs
//  Responsable  : Reda
//  Rôle         : Import et export Excel (ClosedXML) et CSV (CsvHelper).
//  À retenir    : Export = liste -> fichier ; import = fichier -> base, avec un rapport des lignes rejetées.
// ============================================================================================
using System.Globalization;
using ClosedXML.Excel;
using CsvHelper;
using CsvHelper.Configuration;
using Hotel.Core.Data;
using Hotel.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace Hotel.Core.Services;

/// <summary>Colonne d'export : en-tête + fonction de lecture de la valeur.</summary>
public record ExportColumn<T>(string Header, Func<T, object?> Value);

public record ImportReport(int Created, int Updated, int Skipped, List<string> Errors)
{
    public override string ToString() =>
        $"{Created} créé(s), {Updated} mis à jour, {Skipped} ignoré(s)" +
        (Errors.Count > 0 ? $"\n\nErreurs :\n- {string.Join("\n- ", Errors.Take(15))}" : "");
}

/// <summary>Import / export de données au format Excel (.xlsx) et CSV.</summary>
public static class DataExchangeService
{
    private static readonly ILogger Log = Serilog.Log.ForContext(typeof(DataExchangeService));

    // ---------- EXPORT ----------

    public static void Export<T>(string path, IEnumerable<T> rows, IReadOnlyList<ExportColumn<T>> columns, string sheetName = "Données")
    {
        if (Path.GetExtension(path).Equals(".csv", StringComparison.OrdinalIgnoreCase))
            ExportCsv(path, rows, columns);
        else
            ExportExcel(path, rows, columns, sheetName);
        Log.Information("Export {Type} vers {Path}", typeof(T).Name, path);
    }

    public static void ExportExcel<T>(string path, IEnumerable<T> rows, IReadOnlyList<ExportColumn<T>> columns, string sheetName)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add(sheetName.Length > 31 ? sheetName[..31] : sheetName);
        for (var c = 0; c < columns.Count; c++)
        {
            var cell = ws.Cell(1, c + 1);
            cell.Value = columns[c].Header;
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#1F3A5F");
            cell.Style.Font.FontColor = XLColor.White;
        }
        var r = 2;
        foreach (var row in rows)
        {
            for (var c = 0; c < columns.Count; c++)
            {
                var v = columns[c].Value(row);
                var cell = ws.Cell(r, c + 1);
                cell.Value = v switch
                {
                    null => Blank.Value,
                    DateTime d => d,
                    decimal m => m,
                    int i => i,
                    double db => db,
                    bool b => b,
                    _ => v.ToString()
                };
                if (v is DateTime dt) cell.Style.DateFormat.Format = dt.TimeOfDay == TimeSpan.Zero ? "dd/MM/yyyy" : "dd/MM/yyyy HH:mm";
                if (v is decimal) cell.Style.NumberFormat.Format = "#,##0.00";
            }
            r++;
        }
        var table = ws.Range(1, 1, Math.Max(1, r - 1), columns.Count);
        table.SetAutoFilter();
        ws.SheetView.FreezeRows(1);
        ws.Columns().AdjustToContents(1, Math.Min(r, 200));
        wb.SaveAs(path);
    }

    public static void ExportCsv<T>(string path, IEnumerable<T> rows, IReadOnlyList<ExportColumn<T>> columns)
    {
        using var writer = new StreamWriter(path, false, new System.Text.UTF8Encoding(true));
        using var csv = new CsvWriter(writer, new CsvConfiguration(CultureInfo.GetCultureInfo("fr-FR")) { Delimiter = ";" });
        foreach (var c in columns) csv.WriteField(c.Header);
        csv.NextRecord();
        foreach (var row in rows)
        {
            foreach (var c in columns)
            {
                var v = c.Value(row);
                csv.WriteField(v switch
                {
                    DateTime d => d.TimeOfDay == TimeSpan.Zero ? d.ToString("dd/MM/yyyy") : d.ToString("dd/MM/yyyy HH:mm"),
                    decimal m => m.ToString("0.00", CultureInfo.InvariantCulture),
                    null => "",
                    _ => v.ToString()
                });
            }
            csv.NextRecord();
        }
    }

    // ---------- IMPORT ----------

    /// <summary>Lit un fichier .xlsx ou .csv et renvoie les lignes sous forme de dictionnaires (en-tête → valeur).</summary>
    public static List<Dictionary<string, string>> ReadRows(string path)
    {
        var rows = new List<Dictionary<string, string>>();
        if (Path.GetExtension(path).Equals(".csv", StringComparison.OrdinalIgnoreCase))
        {
            var firstLine = File.ReadLines(path).FirstOrDefault() ?? "";
            var delimiter = firstLine.Count(ch => ch == ';') >= firstLine.Count(ch => ch == ',') ? ";" : ",";
            using var reader = new StreamReader(path);
            using var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
                { Delimiter = delimiter, MissingFieldFound = null, BadDataFound = null });
            csv.Read(); csv.ReadHeader();
            var headers = csv.HeaderRecord ?? Array.Empty<string>();
            while (csv.Read())
                rows.Add(headers.ToDictionary(h => Normalize(h), h => (csv.GetField(h) ?? "").Trim()));
        }
        else
        {
            using var wb = new XLWorkbook(path);
            var ws = wb.Worksheet(1);
            var used = ws.RangeUsed();
            if (used == null) return rows;
            var headers = used.FirstRow().Cells().Select(c => Normalize(c.GetString())).ToList();
            foreach (var row in used.RowsUsed().Skip(1))
            {
                var dict = new Dictionary<string, string>();
                for (var i = 0; i < headers.Count; i++)
                {
                    var cell = row.Cell(i + 1);
                    dict[headers[i]] = cell.DataType == XLDataType.DateTime
                        ? cell.GetDateTime().ToString("dd/MM/yyyy")
                        : cell.GetFormattedString().Trim();
                }
                rows.Add(dict);
            }
        }
        return rows;
    }

    /// <summary>Normalise un en-tête : minuscules, sans accents ni espaces ("Prénom" → "prenom").</summary>
    public static string Normalize(string header)
    {
        var formD = header.Trim().ToLowerInvariant().Normalize(System.Text.NormalizationForm.FormD);
        return new string(formD.Where(ch => CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark
                                            && char.IsLetterOrDigit(ch)).ToArray());
    }

    private static string? Get(Dictionary<string, string> row, params string[] keys)
    {
        foreach (var k in keys)
            if (row.TryGetValue(k, out var v) && !string.IsNullOrWhiteSpace(v)) return v;
        return null;
    }

    /// <summary>Import des clients (clé : e-mail). Colonnes reconnues : Prénom, Nom, Email, Téléphone, Adresse, Ville, Nationalité, CIN/Passeport.</summary>
    public static async Task<ImportReport> ImportClientsAsync(HotelDbContext db, string path)
    {
        var rows = ReadRows(path);
        int created = 0, updated = 0, skipped = 0; var errors = new List<string>();
        var line = 1;
        foreach (var row in rows)
        {
            line++;
            var email = Get(row, "email", "mail", "courriel");
            var first = Get(row, "prenom", "firstname");
            var last = Get(row, "nom", "lastname");
            if (email == null || first == null || last == null || !email.Contains('@'))
            {
                skipped++; errors.Add($"Ligne {line} : prénom, nom et e-mail valides obligatoires."); continue;
            }
            var client = await db.Clients.FirstOrDefaultAsync(c => c.Email == email);
            if (client == null) { client = new Client { Email = email }; db.Clients.Add(client); created++; }
            else updated++;
            client.FirstName = first;
            client.LastName = last;
            client.Phone = Get(row, "telephone", "tel", "phone") ?? client.Phone;
            client.Address = Get(row, "adresse", "address") ?? client.Address;
            client.City = Get(row, "ville", "city") ?? client.City;
            client.Nationality = Get(row, "nationalite", "nationality") ?? client.Nationality;
            client.IdDocument = Get(row, "cinpasseport", "cin", "passeport", "piecedidentite", "iddocument") ?? client.IdDocument;
        }
        await db.SaveChangesAsync();
        Log.Information("Import clients depuis {Path} : {Created} créés, {Updated} mis à jour, {Skipped} ignorés", path, created, updated, skipped);
        return new ImportReport(created, updated, skipped, errors);
    }

    /// <summary>Import des chambres (clé : numéro). Colonnes : Numéro, Étage, Type, Statut, Notes.</summary>
    public static async Task<ImportReport> ImportRoomsAsync(HotelDbContext db, string path)
    {
        var rows = ReadRows(path);
        var types = await db.RoomTypes.ToListAsync();
        int created = 0, updated = 0, skipped = 0; var errors = new List<string>();
        var line = 1;
        foreach (var row in rows)
        {
            line++;
            var number = Get(row, "numero", "number", "chambre");
            var typeName = Get(row, "type", "typedechambre", "roomtype");
            var type = types.FirstOrDefault(t => t.Name.Equals(typeName, StringComparison.OrdinalIgnoreCase));
            if (number == null || type == null)
            {
                skipped++; errors.Add($"Ligne {line} : numéro ou type de chambre inconnu ({typeName})."); continue;
            }
            var room = await db.Rooms.FirstOrDefaultAsync(r => r.Number == number);
            if (room == null) { room = new Room { Number = number }; db.Rooms.Add(room); created++; }
            else updated++;
            room.RoomTypeId = type.Id;
            room.Floor = int.TryParse(Get(row, "etage", "floor"), out var f) ? f : room.Floor;
            if (Enum.TryParse<RoomStatus>(Get(row, "statut", "status"), true, out var st)) room.Status = st;
            room.Notes = Get(row, "notes", "remarques") ?? room.Notes;
        }
        await db.SaveChangesAsync();
        Log.Information("Import chambres depuis {Path} : {Created} créées, {Updated} mises à jour", path, created, updated);
        return new ImportReport(created, updated, skipped, errors);
    }
}
