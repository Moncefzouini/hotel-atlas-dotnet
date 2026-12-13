namespace Hotel.Core.Services;

public static class MotDePasse
{
    public static string Hacher(string motDePasse) => BCrypt.Net.BCrypt.HashPassword(motDePasse);

    public static bool Verifier(string motDePasse, string hash) => BCrypt.Net.BCrypt.Verify(motDePasse, hash);

    public static bool EstAssezLong(string motDePasse) => motDePasse.Length >= 8;
}
