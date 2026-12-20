using System.IO;
using System.Windows;
using AfKeyboardSwitcher.Core.Settings;
using AfKeyboardSwitcher.Switching;
using AfKeyboardSwitcher.UI;

namespace AfKeyboardSwitcher;

public partial class App
{
    private const string InstanceName = @"Local\AfKeyboardSwitcher";

    private readonly SettingsStore _store = new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "af-keyboard-switcher", "settings.json"));

    private EventWaitHandle? _showSettingsRequest;
    private AppSettings _settings = new();
    private SwitchEngine? _engine;
    private TrayIcon? _trayIcon;
    private SettingsWindow? _settingsWindow;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _showSettingsRequest = new EventWaitHandle(
            false, EventResetMode.AutoReset, InstanceName + ".ShowSettings", out var isFirstInstance);

        if (!isFirstInstance)
        {
            // The application is already running: ask it to show itself instead.
            _showSettingsRequest.Set();
            Shutdown();
            return;
        }

        ThreadPool.RegisterWaitForSingleObject(
            _showSettingsRequest, (_, _) => Dispatcher.BeginInvoke(ShowSettings), null, Timeout.Infinite, false);

        _settings = _store.Load();
        _engine = new SwitchEngine(_settings);
        _trayIcon = new TrayIcon(ShowSettings, isEnabled => _engine.IsEnabled = isEnabled, Shutdown);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _trayIcon?.Dispose();
        _engine?.Dispose();
        _showSettingsRequest?.Dispose();
        base.OnExit(e);
    }

    private void ShowSettings()
    {
        if (_settingsWindow is null)
        {
            _settingsWindow = new SettingsWindow(_settings, SaveSettings);
            _settingsWindow.Closed += (_, _) => _settingsWindow = null;
            _settingsWindow.Show();
        }

        _settingsWindow.Activate();
    }

    private void SaveSettings(AppSettings settings)
    {
        _store.Save(settings);
        _settings = settings;
        _engine?.Apply(settings);
    }
}
