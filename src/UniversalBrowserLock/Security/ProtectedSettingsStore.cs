using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace UniversalBrowserLock.Security;

public sealed class ProtectedSettingsStore
{
    private readonly string _directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "UniversalBrowserLock");
    private string FilePath => Path.Combine(_directory, "settings.dat");
    public bool Exists => File.Exists(FilePath);

    public AppSettings? Load()
    {
        if (!File.Exists(FilePath)) return null;
        try
        {
            byte[] protectedBytes = File.ReadAllBytes(FilePath);
            byte[] clearBytes = ProtectedData.Unprotect(protectedBytes, Entropy(), DataProtectionScope.CurrentUser);
            try { return JsonSerializer.Deserialize<AppSettings>(clearBytes); }
            finally { CryptographicOperations.ZeroMemory(clearBytes); }
        }
        catch (CryptographicException) { throw new InvalidOperationException("Settings could not be decrypted for this Windows account. Do not delete the file if you need help recovering your configuration."); }
        catch (JsonException) { throw new InvalidOperationException("The local settings file is damaged or invalid."); }
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(_directory);
        byte[] clear = JsonSerializer.SerializeToUtf8Bytes(settings);
        byte[] protectedBytes = ProtectedData.Protect(clear, Entropy(), DataProtectionScope.CurrentUser);
        string temp = FilePath + ".tmp";
        try
        {
            File.WriteAllBytes(temp, protectedBytes);
            if (File.Exists(FilePath)) File.Replace(temp, FilePath, null);
            else File.Move(temp, FilePath);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(clear);
            CryptographicOperations.ZeroMemory(protectedBytes);
            if (File.Exists(temp)) File.Delete(temp);
        }
    }

    private static byte[] Entropy() => Encoding.UTF8.GetBytes("UniversalBrowserLock|settings|v1");
}

public sealed class AppSettings
{
    public int SchemaVersion { get; set; } = 1;
    public string PasswordSalt { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public int PasswordIterations { get; set; } = PasswordVerifier.Iterations;
    public List<RecoveryCodeRecord> RecoveryCodes { get; set; } = new();
    public int IdleLockMinutes { get; set; } = 5;
    public bool StartWithWindows { get; set; }
    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class RecoveryCodeRecord
{
    public string Salt { get; set; } = "";
    public string Hash { get; set; } = "";
    public bool Used { get; set; }
}
