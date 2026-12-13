// ============================================================================================
//  Fichier      : Hotel.Core/Services/PasswordHasher.cs
//  Responsable  : Moncef Zouini
//  Rôle         : Hachage des mots de passe avec BCrypt.
//  À retenir    : On ne stocke jamais un mot de passe : seulement son hachage, vérifié avec Verify().
// ============================================================================================
namespace Hotel.Core.Services;

/// <summary>Hachage des mots de passe avec BCrypt (sel intégré, facteur de coût 11).</summary>
public static class PasswordHasher
{
    public static string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password, workFactor: 11);

    public static bool Verify(string password, string? hash)
    {
        if (string.IsNullOrEmpty(hash)) return false;
        try { return BCrypt.Net.BCrypt.Verify(password, hash); }
        catch { return false; }
    }
}
