using AfKeyboardSwitcher.Core.Settings;
using AfKeyboardSwitcher.Native;

namespace AfKeyboardSwitcher.Switching;

/// <summary>Connects the keyboard hook with the window that replaces the selected text, each on its own thread.</summary>
internal sealed class SwitchEngine : IDisposable
{
    private readonly TaskCompletionSource<SwitchWindow> _started = new();
    private readonly Thread _thread;
    private readonly SwitchWindow _window;
    private readonly KeyboardHook _hook;

    public SwitchEngine(AppSettings settings)
    {
        _thread = new Thread(Run) { IsBackground = true, Name = "Switch window" };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();

        _window = _started.Task.GetAwaiter().GetResult();
        _hook = new KeyboardHook(_window.PostHotkey);
        _window.Completed = _hook.Resume;
        Apply(settings);
    }

    public bool IsEnabled
    {
        get => _hook.IsEnabled;
        set => _hook.IsEnabled = value;
    }

    public void Apply(AppSettings settings)
    {
        _hook.IntervalMs = (uint)settings.DoublePressIntervalMs;
        _window.Settings = settings;
    }

    public void Dispose()
    {
        _hook.Dispose();
        _window.PostClose();
        _thread.Join();
    }

    private void Run()
    {
        var window = new SwitchWindow();
        _started.SetResult(window);
        System.Windows.Forms.Application.Run();
        window.DestroyHandle();
    }
}
