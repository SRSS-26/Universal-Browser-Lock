using Microsoft.Win32;

namespace UniversalBrowserLock.Services;

public static class StartupManager
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "UniversalBrowserLock";

    public static bool IsEnabled()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKey, false);
        return key?.GetValue(ValueName) is string;
    }

    public static void SetEnabled(bool enabled)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKey, true);
        if (!enabled) { key.DeleteValue(ValueName, false); return; }
        string executable = Environment.ProcessPath ?? throw new InvalidOperationException("Could not determine application path.");
        key.SetValue(ValueName, $"\"{executable}\"");
    }
}
