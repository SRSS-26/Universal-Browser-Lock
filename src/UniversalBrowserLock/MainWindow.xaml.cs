using System.Windows;

namespace UniversalBrowserLock;

public partial class MainWindow : Window
{
    public MainWindow() => InitializeComponent();

    private void PreviewUnlock_Click(object sender, RoutedEventArgs e)
    {
        // Deliberately no credential handling in this UI-only prototype.
        DemoPassword.Clear();
        StatusText.Text = "Preview interaction complete. No password was stored, transmitted, or verified.";
    }
}
