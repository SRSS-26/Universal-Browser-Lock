using System.Security.Cryptography;

namespace UniversalBrowserLock.Security;

public static class PasswordVerifier
{
    public const int Iterations = 600_000;
    private const int SaltBytes = 16;
    private const int HashBytes = 32;

    public static (string Salt, string Hash) Create(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(SaltBytes);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashBytes);
        try { return (Convert.ToBase64String(salt), Convert.ToBase64String(hash)); }
        finally { CryptographicOperations.ZeroMemory(hash); }
    }

    public static bool Verify(string password, string saltBase64, string expectedHashBase64, int iterations)
    {
        try
        {
            if (iterations < 100_000 || iterations > 5_000_000) return false;
            byte[] salt = Convert.FromBase64String(saltBase64);
            byte[] expected = Convert.FromBase64String(expectedHashBase64);
            if (salt.Length < 16 || expected.Length is < 16 or > 64) return false;
            byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
            try { return CryptographicOperations.FixedTimeEquals(actual, expected); }
            finally { CryptographicOperations.ZeroMemory(actual); CryptographicOperations.ZeroMemory(expected); }
        }
        catch (FormatException) { return false; }
        catch (ArgumentException) { return false; }
    }

    private static string Normalize(string code) => new(code.Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant).ToArray());

    public static RecoveryCodeRecord CreateRecoveryCodeRecord(string code)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(SaltBytes);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(Normalize(code), salt, Iterations, HashAlgorithmName.SHA256, HashBytes);
        try { return new RecoveryCodeRecord { Salt = Convert.ToBase64String(salt), Hash = Convert.ToBase64String(hash), Used = false }; }
        finally { CryptographicOperations.ZeroMemory(hash); }
    }

    public static bool VerifyRecoveryCode(string code, RecoveryCodeRecord record)
        => !record.Used && Verify(Normalize(code), record.Salt, record.Hash, Iterations);

    public static string NewRecoveryCode()
    {
        byte[] bytes = RandomNumberGenerator.GetBytes(12);
        try
        {
            string value = Convert.ToBase64String(bytes).Replace("+", "").Replace("/", "").Replace("=", "").ToUpperInvariant();
            return string.Join("-", Enumerable.Range(0, 3).Select(i => value.Substring(i * 4, 4)));
        }
        finally { CryptographicOperations.ZeroMemory(bytes); }
    }
}
