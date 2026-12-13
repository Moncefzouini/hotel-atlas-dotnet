namespace Hotel.Core.Modeles;

public static class InfosHotel
{
    public const string Nom = "Hôtel Atlas";
    public const string Adresse = "12 Avenue Mohammed V, Casablanca";
    public const string Telephone = "+212 5 22 00 00 00";
    public const string Email = "contact@hotel-atlas.ma";
    public const string Devise = "MAD";
}

public class RegleMetierException : Exception
{
    public RegleMetierException(string message) : base(message)
    {
    }
}
