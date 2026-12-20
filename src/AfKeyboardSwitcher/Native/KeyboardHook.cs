using System.Runtime.InteropServices;
using AfKeyboardSwitcher.Core.Input;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using Windows.Win32.UI.WindowsAndMessaging;

namespace AfKeyboardSwitcher.Native;

/// <param name="SequenceBefore">The clipboard sequence number before the first Ctrl+C.</param>
/// <param name="WasSwallowed">False when the application got the second Ctrl+C as well.</param>
internal readonly record struct HotkeyPress(uint SequenceBefore, bool WasSwallowed);

/// <summary>
/// Watches the keyboard for Ctrl+C+C. All keys of the system wait for the hook, so it has a thread of its own and
/// never does anything slow there.
/// </summary>
internal sealed class KeyboardHook : IDisposable
{
    private readonly DoublePressDetector _detector = new();
    private readonly HOOKPROC _procedure;
    private readonly Action<HotkeyPress> _onHotkey;
    private readonly Thread _thread;
    private readonly TaskCompletionSource<System.Windows.Forms.ApplicationContext> _started = new();

    private volatile bool _isEnabled = true;
    private volatile bool _isBusy;
    private volatile bool _isLeftControlHeld;
    private volatile bool _isRightControlHeld;
    private uint _sequenceBefore;
    private bool _isSwallowingKey;

    /// <param name="onHotkey">Called on the hook thread, has to return at once.</param>
    public KeyboardHook(Action<HotkeyPress> onHotkey)
    {
        _onHotkey = onHotkey;
        _procedure = OnKeyboardEvent;
        _thread = new Thread(Run) { IsBackground = true, Name = "Keyboard hook", Priority = ThreadPriority.Highest };
        _thread.Start();
        _started.Task.GetAwaiter().GetResult();
    }

    public uint IntervalMs
    {
        set => _detector.IntervalMs = value;
    }

    public bool IsEnabled
    {
        get => _isEnabled;
        set => _isEnabled = value;
    }

    public void Dispose()
    {
        _started.Task.Result.ExitThread();
        _thread.Join();
    }

    /// <summary>
    /// Has to be called when the hotkey is processed: until then Ctrl and C are kept from the application.
    /// Brings the Ctrl keys back to the state they have on the real keyboard.
    /// </summary>
    public void Resume()
    {
        Sync(VIRTUAL_KEY.VK_LCONTROL, () => _isLeftControlHeld);
        Sync(VIRTUAL_KEY.VK_RCONTROL, () => _isRightControlHeld);
        _isBusy = false;

        static void Sync(VIRTUAL_KEY key, Func<bool> isHeld)
        {
            if (!isHeld() || IsDown(key))
            {
                return;
            }

            InputSender.SetKey(key, isDown: true);

            // The user might have released the key just before we pressed it: do not leave it stuck.
            if (!isHeld())
            {
                InputSender.SetKey(key, isDown: false);
            }
        }
    }

    private void Run()
    {
        using var context = new System.Windows.Forms.ApplicationContext();
        using var module = PInvoke.GetModuleHandle((string?)null);
        using var hook = PInvoke.SetWindowsHookEx(WINDOWS_HOOK_ID.WH_KEYBOARD_LL, _procedure, module, 0);

        if (hook.IsInvalid)
        {
            _started.SetException(new System.ComponentModel.Win32Exception());
            return;
        }

        _started.SetResult(context);
        System.Windows.Forms.Application.Run(context);
    }

    private LRESULT OnKeyboardEvent(int code, WPARAM message, LPARAM data)
    {
        if (code == PInvoke.HC_ACTION)
        {
            var info = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(data);
            var isDown = (uint)message.Value is PInvoke.WM_KEYDOWN or PInvoke.WM_SYSKEYDOWN;

            if (info.dwExtraInfo != InputSender.Signature && HandleKey((VIRTUAL_KEY)info.vkCode, isDown, info.time))
            {
                return new LRESULT(1);
            }
        }

        return PInvoke.CallNextHookEx(null, code, message, data);
    }

    /// <returns>True to keep the event from the application.</returns>
    private bool HandleKey(VIRTUAL_KEY key, bool isDown, uint time)
    {
        switch (key)
        {
            case VIRTUAL_KEY.VK_LCONTROL:
                _isLeftControlHeld = isDown;
                return HandleControl(isDown);
            case VIRTUAL_KEY.VK_RCONTROL:
                _isRightControlHeld = isDown;
                return HandleControl(isDown);
            case VIRTUAL_KEY.VK_C when isDown:
                return HandleHotkeyDown(time);
            case VIRTUAL_KEY.VK_C:
                _detector.KeyUp();
                var wasSwallowed = _isSwallowingKey;
                _isSwallowingKey = false;
                return wasSwallowed;
            default:
                if (isDown)
                {
                    _detector.Cancel();
                }

                return false;
        }
    }

    private bool HandleControl(bool isDown)
    {
        if (!isDown)
        {
            _detector.Cancel();
        }

        return isDown && _isBusy;
    }

    private bool HandleHotkeyDown(uint time)
    {
        var kind = _detector.KeyDown(time);

        if (kind == PressKind.AutoRepeat)
        {
            return _isSwallowingKey;
        }

        if (_isBusy)
        {
            _detector.Cancel();
            _isSwallowingKey = _isLeftControlHeld || _isRightControlHeld;
            return _isSwallowingKey;
        }

        if (!_isEnabled || !IsOnlyControlDown())
        {
            _detector.Cancel();
            return false;
        }

        if (kind == PressKind.First)
        {
            _sequenceBefore = PInvoke.GetClipboardSequenceNumber();
            return false;
        }

        // Nothing has been copied yet: most likely there is no selection. The application has to get the second
        // Ctrl+C too, it may mean something there (a console program may wait for two of them to exit).
        _isSwallowingKey = PInvoke.GetClipboardSequenceNumber() != _sequenceBefore;
        _isBusy = true;
        _onHotkey(new HotkeyPress(_sequenceBefore, _isSwallowingKey));
        return _isSwallowingKey;
    }

    private static bool IsOnlyControlDown() =>
        IsDown(VIRTUAL_KEY.VK_CONTROL) && !IsDown(VIRTUAL_KEY.VK_SHIFT) && !IsDown(VIRTUAL_KEY.VK_MENU) &&
        !IsDown(VIRTUAL_KEY.VK_LWIN) && !IsDown(VIRTUAL_KEY.VK_RWIN);

    private static bool IsDown(VIRTUAL_KEY key) => PInvoke.GetAsyncKeyState((int)key) < 0;
}
