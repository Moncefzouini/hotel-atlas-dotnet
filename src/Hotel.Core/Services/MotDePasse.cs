namespace Hotel.Core.Services;

public static class MotDePasse
{
    public static string Hacher(string motDePasse)
    {
        return BCrypt.Net.BCrypt.HashPassword(motDePasse);
    }

    public static bool Verifier(string motDePasse, string hash)
    {
        return BCrypt.Net.BCrypt.Verify(motDePasse, hash);
    }

    public static bool EstAssezLong(string motDePasse)
    {
        return motDePasse.Length >= 8;
    }
}
