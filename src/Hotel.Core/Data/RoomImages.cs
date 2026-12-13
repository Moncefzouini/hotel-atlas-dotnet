namespace Hotel.Core.Data;

public static class RoomImages
{
    private static readonly Dictionary<string, (string Main, string Second)> ByType = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Chambre Simple"] = ("simple1", "simple2"),
        ["Chambre Double"] = ("double1", "double2"),
        ["Chambre Familiale"] = ("family1", "family2"),
        ["Suite Junior"] = ("junior1", "junior2"),
        ["Suite Royale"] = ("royal1", "royal2"),
        ["Chambre Twin"] = ("twin1", "twin2"),
        ["Chambre Supérieure Vue Ville"] = ("superieure1", "superieure2"),
        ["Chambre Deluxe Vue Mer"] = ("mer1", "mer2"),
        ["Chambre Vue Piscine"] = ("piscine1", "piscine2"),
        ["Suite Marocaine"] = ("riad1", "riad2"),
        ["Suite Exécutive"] = ("executive1", "executive2"),
    };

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
}
