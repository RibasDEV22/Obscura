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
        StatusText.Text = _vm.IsRunning ? "Offline guest running." : check.Message;
        StartButton.IsEnabled = check.Ready && !_vm.IsRunning;
        StopButton.IsEnabled = _vm.IsRunning;
        Log(check.Details);
    }

    private void RefreshState()
    {
        bool running = _vm.IsRunning;
        if (_wasRunning && !running)
        {
            StatusText.Text = "Guest exited. Review its state before restarting.";
            Log("VM exited with code " + (_vm.ExitCode?.ToString() ?? "unknown"));
            CheckEnvironment();
        }
        _wasRunning = running;
    }

    private void Check_Click(object sender, RoutedEventArgs e) => CheckEnvironment();

    private void Start_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show(this, "Launch the existing Debian disk in offline test mode? Changes made inside the guest may persist on its disk.", "Start offline VM", MessageBoxButton.OKCancel, MessageBoxImage.Information) != MessageBoxResult.OK) return;
        try
        {
            _vm.Start();
            _wasRunning = true;
            StatusText.Text = "Offline VM started. No browser privacy guarantees.";
            Log("VM process started.");
            StartButton.IsEnabled = false;
            StopButton.IsEnabled = true;
        }
        catch (Exception ex)
        {
            StatusText.Text = "VM could not be started.";
            Log(ex.Message);
            CheckEnvironment();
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
