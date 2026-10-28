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
            byte[] salt = Convert.FromBase64String(saltBase64);
            byte[] expected = Convert.FromBase64String(expectedHashBase64);
            byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
            try { return CryptographicOperations.FixedTimeEquals(actual, expected); }
            finally { CryptographicOperations.ZeroMemory(actual); CryptographicOperations.ZeroMemory(expected); }
        }
        catch (FormatException) { return false; }
        catch (ArgumentException) { return false; }
    }

    public static RecoveryCodeRecord CreateRecoveryCodeRecord(string code)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(SaltBytes);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(code, salt, Iterations, HashAlgorithmName.SHA256, HashBytes);
        try { return new RecoveryCodeRecord { Salt = Convert.ToBase64String(salt), Hash = Convert.ToBase64String(hash), Used = false }; }
        finally { CryptographicOperations.ZeroMemory(hash); }
    }

    public static bool VerifyRecoveryCode(string code, RecoveryCodeRecord record) => !record.Used && Verify(code, record.Salt, record.Hash, Iterations);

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
