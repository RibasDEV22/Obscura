using System.Windows;
using Obscura.Launcher.Runtime;

namespace Obscura.Launcher;

public partial class MainWindow : Window
{
    private readonly VmRuntime _vm = new();
    public MainWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => CheckEnvironment();
        Closed += (_, _) => _vm.Dispose();
    }
    private void CheckEnvironment()
    {
        var check = _vm.Check();
        StatusText.Text = check.Message;
        StartButton.IsEnabled = check.Ready && !_vm.IsRunning;
        StopButton.IsEnabled = _vm.IsRunning;
        LogText.AppendText(check.Details + Environment.NewLine);
        LogText.ScrollToEnd();
    }
    private void Check_Click(object sender, RoutedEventArgs e) => CheckEnvironment();
    private void Start_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            _vm.Start();
            StatusText.Text = "Linux VM started. This prototype does not configure Tor automatically.";
            LogText.AppendText("Started VM using the configured Debian image." + Environment.NewLine);
        }
        catch (Exception ex)
        {
            StatusText.Text = "Cannot start VM: " + ex.Message;
            LogText.AppendText(ex.Message + Environment.NewLine);
        }
        CheckButtons();
    }
    private void Stop_Click(object sender, RoutedEventArgs e)
    {
        _vm.RequestStop();
        StatusText.Text = "Stop requested. Verify the guest has shut down cleanly.";
        CheckButtons();
    }
    private void CheckButtons()
    {
        StartButton.IsEnabled = !_vm.IsRunning && _vm.Check().Ready;
        StopButton.IsEnabled = _vm.IsRunning;
    }
}
