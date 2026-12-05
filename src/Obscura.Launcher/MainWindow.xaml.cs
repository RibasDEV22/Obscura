using System.ComponentModel;
using System.Windows;
using System.Windows.Threading;
using Obscura.Launcher.Runtime;

namespace Obscura.Launcher;

public partial class MainWindow : Window
{
    private readonly VmRuntime _vm = new();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private bool _wasRunning;
    private bool _checked;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => { CheckEnvironment(); _timer.Start(); };
        _timer.Tick += (_, _) => RefreshState();
        Closing += OnClosing;
        Closed += (_, _) => { _timer.Stop(); _vm.Dispose(); };
    }

    private void Log(string message)
    {
        if (LogText.Text.Length > 16000) LogText.Clear();
        LogText.AppendText(message + Environment.NewLine);
        LogText.ScrollToEnd();
    }

    private void CheckEnvironment()
    {
        var check = _vm.Check();
        _checked = true;
        StatusText.Text = _vm.IsRunning ? "Offline guest running." : check.Message;
        StartButton.IsEnabled = check.Ready && !_vm.IsRunning;
        StopButton.IsEnabled = _vm.IsRunning;
        InstallButton.IsEnabled = !_vm.IsRunning && _vm.Check(install: true).Ready;
        Log(check.Details);
    }

    private void RefreshState()
    {
        if (!_checked) return;
        bool running = _vm.IsRunning;
        if (_wasRunning && !running)
        {
            var code = _vm.ExitCode;
            Log("VM exited with code " + (code?.ToString() ?? "unknown"));
            CheckEnvironment();
            StatusText.Text = code == 0 ? "Guest shut down." : "Guest exited unexpectedly. Review the guest disk before restarting.";
        }
        _wasRunning = running;
    }

    private void Check_Click(object sender, RoutedEventArgs e) => CheckEnvironment();

    private void Start_Click(object sender, RoutedEventArgs e) => Launch(false);
    private void Install_Click(object sender, RoutedEventArgs e) => Launch(true);

    private void Launch(bool install)
    {
        if (MessageBox.Show(this, install ? "Boot the Debian installer? Installation may overwrite the existing virtual disk. Back up your guest disk first." : "Launch the existing Debian disk in offline test mode? Changes made inside the guest may persist on its disk.", "Start offline VM", MessageBoxButton.OKCancel, MessageBoxImage.Information) != MessageBoxResult.OK) return;
        try
        {
            _vm.Start(install);
            _wasRunning = true;
            StatusText.Text = install ? "Debian installer started (offline)." : "Offline VM started. No browser privacy guarantees.";
            Log("VM process started.");
            StartButton.IsEnabled = false;
            InstallButton.IsEnabled = false;
            StopButton.IsEnabled = true;
        }
        catch (Exception ex)
        {
            StatusText.Text = "VM could not be started.";
            Log(ex.Message);
            CheckEnvironment();
            StatusText.Text = "VM could not be started. Review the diagnostic messages.";
        }
    }

    private void Stop_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show(this, "Shut down Debian from inside its desktop or console. Wait until the QEMU window closes. Forced shutdown can damage the guest disk.", "Guest shutdown", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (!_vm.IsRunning) return;
        e.Cancel = true;
        Stop_Click(this, new RoutedEventArgs());
    }
}
