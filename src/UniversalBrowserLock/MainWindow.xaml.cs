using System.Security.Cryptography;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using UniversalBrowserLock.Security;
using UniversalBrowserLock.Services;

namespace UniversalBrowserLock;

public partial class MainWindow : Window
{
    private readonly ProtectedSettingsStore _store = new();
    private readonly DispatcherTimer _idleTimer = new() { Interval = TimeSpan.FromSeconds(5) };
    private AppSettings? _settings;
    private DateTime _lastInputUtc = DateTime.UtcNow;
    private bool _suppressStartupEvent;
    private bool _showingRecoveryCodes;
    private List<string> _pendingCodes = new();
    private int _failedAttempts;
    private DateTime _nextAttemptUtc = DateTime.MinValue;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += MainWindow_Loaded;
        InputManager.Current.PreProcessInput += OnPreProcessInput;
        _idleTimer.Tick += IdleTimer_Tick;
        _idleTimer.Start();
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            _settings = _store.Load();
            if (_settings is null) ShowPanel(SetupPanel);
            else
            {
                _suppressStartupEvent = true;
                StartupCheck.IsChecked = StartupManager.IsEnabled();
                _suppressStartupEvent = false;
                ShowPanel(UnlockPanel);
                UnlockPassword.Focus();
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message + Environment.NewLine + "The app will close without overwriting the file.", "Settings error", MessageBoxButton.OK, MessageBoxImage.Error);
            Close();
        }
    }

    private void CreateAccount_Click(object sender, RoutedEventArgs e)
    {
        string password = SetupPassword.Password;
        if (password.Length < 12) { SetupStatus.Text = "Use at least 12 characters. A longer unique passphrase is recommended."; return; }
        if (!string.Equals(password, ConfirmPassword.Password, StringComparison.Ordinal)) { SetupStatus.Text = "The passwords do not match."; return; }

        try
        {
            var pair = PasswordVerifier.Create(password);
            _settings = new AppSettings
            {
                PasswordSalt = pair.Salt,
                PasswordHash = pair.Hash,
                PasswordIterations = PasswordVerifier.Iterations,
                IdleLockMinutes = GetSelectedMinutes(IdleMinutes, 5)
            };
            _pendingCodes = GenerateRecoveryCodes(_settings);
            _store.Save(_settings);
            SetupPassword.Clear();
            ConfirmPassword.Clear();
            CodesOutput.Text = string.Join(Environment.NewLine, _pendingCodes);
            CodesSavedCheck.IsChecked = false;
            _showingRecoveryCodes = true;
            ShowPanel(CodesPanel);
        }
        catch (Exception ex) { SetupStatus.Text = "Could not save protected settings: " + ex.Message; }
    }

    private void Unlock_Click(object sender, RoutedEventArgs e)
    {
        if (DateTime.UtcNow < _nextAttemptUtc) { UnlockStatus.Text = $"Too many failed attempts. Try again after {_nextAttemptUtc.ToLocalTime():T}."; return; }
        if (_settings is null) return;
        bool valid = PasswordVerifier.Verify(UnlockPassword.Password, _settings.PasswordSalt, _settings.PasswordHash, _settings.PasswordIterations);
        UnlockPassword.Clear();
        if (!valid)
        {
            RegisterFailedAttempt();
            UnlockStatus.Text = "Password not accepted. Repeated failures trigger a temporary delay.";
            return;
        }
        _failedAttempts = 0;
        _nextAttemptUtc = DateTime.MinValue;
        RefreshDashboard();
        ShowPanel(DashboardPanel);
        ResetIdleClock();
    }

    private void ShowRecovery_Click(object sender, RoutedEventArgs e)
    {
        RecoveryEntryPanel.Visibility = RecoveryEntryPanel.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
        RecoveryEntry.Focus();
    }

    private void RedeemRecovery_Click(object sender, RoutedEventArgs e)
    {
        if (_settings is null) return;
        if (DateTime.UtcNow < _nextAttemptUtc) { UnlockStatus.Text = $"Too many failed attempts. Try again after {_nextAttemptUtc.ToLocalTime():T}."; return; }
        string code = NormalizeCode(RecoveryEntry.Text);
        int index = _settings.RecoveryCodes.FindIndex(c => PasswordVerifier.VerifyRecoveryCode(code, c));
        RecoveryEntry.Clear();
        if (index < 0)
        {
            RegisterFailedAttempt();
            UnlockStatus.Text = "Recovery code invalid or already used.";
            return;
        }
        _settings.RecoveryCodes[index].Used = true;
        try
        {
            _store.Save(_settings);
            _failedAttempts = 0;
            _nextAttemptUtc = DateTime.MinValue;
            RefreshDashboard();
            ShowPanel(DashboardPanel);
            DashboardStatus.Text = "Recovery code accepted and marked used. Change your password if it may have been exposed.";
        }
        catch (Exception ex) { UnlockStatus.Text = "Could not update recovery state: " + ex.Message; }
    }

    private void RegisterFailedAttempt()
    {
        _failedAttempts++;
        if (_failedAttempts >= 5)
        {
            _nextAttemptUtc = DateTime.UtcNow.AddSeconds(Math.Min(300, 15 * Math.Pow(2, Math.Min(4, _failedAttempts - 5))));
            _failedAttempts = 0;
        }
    }

    private void SaveSettings_Click(object sender, RoutedEventArgs e)
    {
        if (_settings is null) return;
        try
        {
            _settings.IdleLockMinutes = GetSelectedMinutes(DashboardIdleMinutes, _settings.IdleLockMinutes);
            StartupManager.SetEnabled(StartupCheck.IsChecked == true);
            _settings.StartWithWindows = StartupManager.IsEnabled();
            _store.Save(_settings);
            DashboardStatus.Text = "Settings saved.";
            ResetIdleClock();
        }
        catch (Exception ex) { DashboardStatus.Text = "Could not save settings: " + ex.Message; }
    }

    private void StartupCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressStartupEvent || !IsLoaded || _settings is null) return;
        try
        {
            StartupManager.SetEnabled(StartupCheck.IsChecked == true);
            _settings.StartWithWindows = StartupManager.IsEnabled();
            _store.Save(_settings);
            DashboardStatus.Text = _settings.StartWithWindows ? "Start with Windows enabled." : "Start with Windows disabled.";
        }
        catch (Exception ex)
        {
            _suppressStartupEvent = true;
            StartupCheck.IsChecked = StartupManager.IsEnabled();
            _suppressStartupEvent = false;
            DashboardStatus.Text = "Could not change startup setting: " + ex.Message;
        }
    }

    private void LockNow_Click(object sender, RoutedEventArgs e)
    {
        ShowPanel(UnlockPanel);
        UnlockStatus.Text = "Locked. Enter your password or a recovery code.";
        UnlockPassword.Focus();
    }

    private void RotateRecovery_Click(object sender, RoutedEventArgs e)
    {
        if (_settings is null) return;
        if (MessageBox.Show("This invalidates every previous recovery code. Continue only if you are ready to save the new codes offline.", "Rotate recovery codes", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        _pendingCodes = GenerateRecoveryCodes(_settings);
        try
        {
            _store.Save(_settings);
            CodesOutput.Text = string.Join(Environment.NewLine, _pendingCodes);
            CodesSavedCheck.IsChecked = false;
            _showingRecoveryCodes = true;
            ShowPanel(CodesPanel);
        }
        catch (Exception ex) { DashboardStatus.Text = "Could not save new codes: " + ex.Message; }
    }

    private void ChangePassword_Click(object sender, RoutedEventArgs e)
    {
        if (_settings is null) return;
        var dialog = new ChangePasswordWindow(_settings) { Owner = this };
        if (dialog.ShowDialog() == true)
        {
            _settings.PasswordSalt = dialog.NewSalt!;
            _settings.PasswordHash = dialog.NewHash!;
            _settings.PasswordIterations = PasswordVerifier.Iterations;
            try { _store.Save(_settings); DashboardStatus.Text = "Password changed."; }
            catch (Exception ex) { DashboardStatus.Text = "Could not save the new password: " + ex.Message; }
        }
    }

    private void CopyCodes_Click(object sender, RoutedEventArgs e)
    {
        try { Clipboard.SetText(CodesOutput.Text); CodesStatus.Text = "Copied. Clear the clipboard after storing the codes privately."; }
        catch (Exception ex) { CodesStatus.Text = "Copy failed: " + ex.Message; }
    }

    private void FinishCodes_Click(object sender, RoutedEventArgs e)
    {
        if (!_showingRecoveryCodes) return;
        if (CodesSavedCheck.IsChecked != true) { CodesStatus.Text = "Confirm that you saved the codes offline before continuing."; return; }
        _pendingCodes.Clear();
        CodesOutput.Clear();
        _showingRecoveryCodes = false;
        RefreshDashboard();
        ShowPanel(DashboardPanel);
        DashboardStatus.Text = "Setup complete. Email/SMS recovery is not configured in this version.";
        ResetIdleClock();
    }

    private void OnPreProcessInput(object? sender, PreProcessInputEventArgs e)
    {
        if (e.StagingItem.Input is KeyboardEventArgs || e.StagingItem.Input is MouseEventArgs)
            _lastInputUtc = DateTime.UtcNow;
    }

    private void IdleTimer_Tick(object? sender, EventArgs e)
    {
        if (_settings is null || DashboardPanel.Visibility != Visibility.Visible) return;
        if (DateTime.UtcNow - _lastInputUtc >= TimeSpan.FromMinutes(Math.Clamp(_settings.IdleLockMinutes, 1, 30)))
        {
            ShowPanel(UnlockPanel);
            UnlockStatus.Text = "Automatically locked after inactivity.";
            UnlockPassword.Focus();
        }
    }

    private void ResetIdleClock() => _lastInputUtc = DateTime.UtcNow;

    private void RefreshDashboard()
    {
        if (_settings is null) return;
        SelectMinutes(DashboardIdleMinutes, _settings.IdleLockMinutes);
        _suppressStartupEvent = true;
        StartupCheck.IsChecked = StartupManager.IsEnabled();
        _suppressStartupEvent = false;
    }

    private static List<string> GenerateRecoveryCodes(AppSettings settings)
    {
        var codes = Enumerable.Range(0, 10).Select(_ => PasswordVerifier.NewRecoveryCode()).ToList();
        settings.RecoveryCodes = codes.Select(PasswordVerifier.CreateRecoveryCodeRecord).ToList();
        return codes;
    }

    private static string NormalizeCode(string value) => new(value.Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant).ToArray());

    private static int GetSelectedMinutes(ComboBox combo, int fallback)
    {
        if (combo.SelectedItem is ComboBoxItem item && item.Content is string label)
        {
            if (label.StartsWith("1")) return 1;
            if (label.StartsWith("5")) return 5;
            if (label.StartsWith("10")) return 10;
            if (label.StartsWith("15")) return 15;
            if (label.StartsWith("30")) return 30;
        }
        return fallback;
    }

    private static void SelectMinutes(ComboBox combo, int minutes)
    {
        combo.SelectedIndex = minutes switch { 1 => 0, 5 => 1, 10 => 2, 15 => 3, 30 => 4, _ => 1 };
    }

    private void ShowPanel(UIElement panel)
    {
        SetupPanel.Visibility = Visibility.Collapsed;
        UnlockPanel.Visibility = Visibility.Collapsed;
        DashboardPanel.Visibility = Visibility.Collapsed;
        CodesPanel.Visibility = Visibility.Collapsed;
        panel.Visibility = Visibility.Visible;
    }

    private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (_showingRecoveryCodes && _pendingCodes.Count > 0)
        {
            var result = MessageBox.Show("Recovery codes have not been confirmed as saved. Close anyway? You can rotate codes after unlocking.", "Recovery codes not saved", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result != MessageBoxResult.Yes) { e.Cancel = true; return; }
        }
        InputManager.Current.PreProcessInput -= OnPreProcessInput;
        _idleTimer.Stop();
    }
}

internal sealed class ChangePasswordWindow : Window
{
    private readonly AppSettings _settings;
    private readonly PasswordBox _current = new();
    private readonly PasswordBox _new = new();
    private readonly PasswordBox _confirm = new();
    private readonly TextBlock _status = new();
    public string? NewSalt { get; private set; }
    public string? NewHash { get; private set; }

    public ChangePasswordWindow(AppSettings settings)
    {
        _settings = settings;
        Title = "Change password"; Width = 430; Height = 430; ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = System.Windows.Media.Brushes.White;
        Foreground = System.Windows.Media.Brushes.Black;
        var panel = new StackPanel { Margin = new Thickness(24) };
        panel.Children.Add(new TextBlock { Text = "Current password" }); panel.Children.Add(_current);
        panel.Children.Add(new TextBlock { Text = "New password (12+ characters)" }); panel.Children.Add(_new);
        panel.Children.Add(new TextBlock { Text = "Confirm new password" }); panel.Children.Add(_confirm);
        var button = new Button { Content = "Change password", Margin = new Thickness(0, 12, 0, 0), Padding = new Thickness(10) };
        button.Click += Save_Click; panel.Children.Add(button);
        _status.Margin = new Thickness(0, 10, 0, 0); panel.Children.Add(_status);
        Content = panel;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (!PasswordVerifier.Verify(_current.Password, _settings.PasswordSalt, _settings.PasswordHash, _settings.PasswordIterations)) { _status.Text = "Current password is incorrect."; return; }
        if (_new.Password.Length < 12) { _status.Text = "Use at least 12 characters."; return; }
        if (!string.Equals(_new.Password, _confirm.Password, StringComparison.Ordinal)) { _status.Text = "New passwords do not match."; return; }
        var pair = PasswordVerifier.Create(_new.Password);
        NewSalt = pair.Salt; NewHash = pair.Hash;
        _current.Clear(); _new.Clear(); _confirm.Clear();
        DialogResult = true;
    }
}
