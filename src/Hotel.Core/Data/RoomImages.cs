using Hotel.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace Hotel.Core.Data;

/// <summary>
/// Photos des types de chambres (Unsplash, voir Resources/Rooms/CREDITS.md), embarquées dans Hotel.Core :
/// une vue de la chambre et une vue de la salle de bain ou du salon.
/// </summary>
public static class RoomImages
{
    private static readonly Dictionary<string, (string Main, string Second)> ByType = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Chambre Simple"] = ("simple1", "simple2"),
        ["Chambre Double"] = ("double1", "double2"),
        ["Chambre Familiale"] = ("family1", "family2"),
        ["Suite Junior"] = ("junior1", "junior2"),
        ["Suite Royale"] = ("royal1", "royal2"),
    };

    /// <summary>Illustration n° index (0 = principale) d'un type de chambre, ou null si le type n'en a pas.</summary>
    public static byte[]? For(string typeName, int index)
    {
        if (!ByType.TryGetValue(typeName, out var names)) return null;
        var name = index == 0 ? names.Main : names.Second;
        using var stream = typeof(RoomImages).Assembly.GetManifestResourceStream($"Hotel.Core.Resources.Rooms.{name}.jpg");
        if (stream == null) return null;
        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        return ms.ToArray();
    }

    /// <summary>
    /// Met à jour les images de démonstration (anciens dégradés photo1/photo2.png, puis illustrations
    /// chambre.jpg / vue-2.jpg) avec les photos embarquées. Les photos ajoutées dans le back-office ne sont pas touchées.
    /// </summary>
    public static async Task ReplacePlaceholdersAsync(HotelDbContext db)
    {
        var demoNames = new[] { "photo1.png", "photo2.png", "chambre.jpg", "vue-2.jpg" };
        var demo = await db.RoomTypeImages.Include(i => i.RoomType)
            .Where(i => demoNames.Contains(i.FileName))
            .ToListAsync();
        var replaced = 0;
        foreach (var img in demo)
        {
            var first = img.FileName is "photo1.png" or "chambre.jpg";
            var data = For(img.RoomType!.Name, first ? 0 : 1);
            if (data == null || data.AsSpan().SequenceEqual(img.Data)) continue;
            img.Data = data;
            img.ContentType = "image/jpeg";
            img.FileName = first ? "chambre.jpg" : "vue-2.jpg";
            replaced++;
        }
        if (replaced == 0) return;
        await db.SaveChangesAsync();
        Log.Information("{Count} image(s) de démonstration remplacée(s) par les photos des chambres", replaced);
    }
}
