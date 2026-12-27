using System.Diagnostics;
using System.Globalization;
using AfKeyboardSwitcher.Core.Layouts;
using AfKeyboardSwitcher.Core.Replacements;
using AfKeyboardSwitcher.Core.Settings;
using AfKeyboardSwitcher.Native;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

namespace AfKeyboardSwitcher.Switching;

/// <summary>
/// Replaces the selected text when the hotkey is pressed. It is a hidden window because the clipboard needs an
/// owner while the new text is being pasted.
/// </summary>
internal sealed class SwitchWindow : System.Windows.Forms.NativeWindow
{
    private const uint HotkeyMessage = PInvoke.WM_APP;
    private const uint CloseMessage = PInvoke.WM_APP + 1;
    private const int SnapshotTimer = 1;

    private const int CopyTimeoutMs = 300;
    private const int SecondCopyDelayMs = 100;
    private const int PasteTimeoutMs = 1000;
    private const int UnconfirmedPasteDelayMs = 250;
    private const int AfterPasteDelayMs = 60;
    private const int AfterSelectionDelayMs = 60;

    /// <summary>A thread keeps up to 10 000 input messages, each character needs four of them.</summary>
    private const int MaxSelectionLength = 2000;

    private readonly KeyboardLayouts _layouts = new();
    private readonly ClipboardAccess _clipboard;
    private volatile AppSettings _settings = new();
    private ClipboardSnapshot? _snapshot;
    private uint _snapshotSequence;
    private string? _offeredText;
    private bool _isRendered;

    public SwitchWindow()
    {
        CreateHandle(new System.Windows.Forms.CreateParams { Parent = HWND.HWND_MESSAGE });
        _clipboard = new ClipboardAccess(Window);
        PInvoke.AddClipboardFormatListener(Window);
        TakeSnapshot();
    }

    public AppSettings Settings
    {
        set => _settings = value;
    }

    /// <summary>Called when the hotkey is processed, whatever the result is.</summary>
    public Action Completed { get; set; } = () => { };

    private HWND Window => new(Handle);

    public void PostHotkey(HotkeyPress press) =>
        PInvoke.PostMessage(Window, HotkeyMessage, press.SequenceBefore, press.WasSwallowed ? 1 : 0);

    public void PostClose() => PInvoke.PostMessage(Window, CloseMessage, 0, 0);

    protected override void WndProc(ref System.Windows.Forms.Message message)
    {
        switch ((uint)message.Msg)
        {
            case HotkeyMessage:
                OnHotkey(new HotkeyPress((uint)message.WParam, message.LParam != 0));
                break;
            case CloseMessage:
                PInvoke.RemoveClipboardFormatListener(Window);
                System.Windows.Forms.Application.ExitThread();
                break;
            case PInvoke.WM_CLIPBOARDUPDATE:
                ScheduleSnapshot();
                break;
            case PInvoke.WM_TIMER when message.WParam == SnapshotTimer:
                PInvoke.KillTimer(Window, SnapshotTimer);
                TakeSnapshot();
                break;
            case PInvoke.WM_RENDERFORMAT when _offeredText is not null:
                ClipboardAccess.RenderText(_offeredText);
                _isRendered = true;
                break;
            default:
                base.WndProc(ref message);
                break;
        }
    }

    /// <summary>
    /// Remembers the clipboard to restore it later. This waits longer than the two presses of the hotkey take:
    /// when they come, the snapshot still has the contents from before the first Ctrl+C.
    /// </summary>
    private void ScheduleSnapshot()
    {
        if (_offeredText is null)
        {
            PInvoke.SetTimer(Window, SnapshotTimer, (uint)(_settings.DoublePressIntervalMs + CopyTimeoutMs), null);
        }
    }

    private void TakeSnapshot()
    {
        var sequence = ClipboardAccess.SequenceNumber;

        if (sequence != _snapshotSequence)
        {
            _snapshot = _clipboard.Capture();
            _snapshotSequence = sequence;
        }
    }

    private void OnHotkey(HotkeyPress press)
    {
        try
        {
            if (WaitForCopy(press) && _clipboard.ReadSelectedText() is { Length: > 0 } text)
            {
                Replace(text, press.SequenceBefore);
            }
        }
        finally
        {
            _offeredText = null;
            Completed();
            ScheduleSnapshot();
        }
    }

    private static bool WaitForCopy(HotkeyPress press)
    {
        var isCopied = WaitUntil(() => ClipboardAccess.SequenceNumber != press.SequenceBefore, CopyTimeoutMs);

        if (isCopied && !press.WasSwallowed)
        {
            // The application is going to copy the text once more, our text has to come after that.
            Wait(SecondCopyDelayMs);
        }

        return isCopied;
    }

    private void Replace(string text, uint sequenceBefore)
    {
        if (KeyboardLayouts.GetInputTarget() is not { } target)
        {
            return;
        }

        string newText;
        uint? newLayout = null;

        if (ReplacementRules.Find(_settings.Replacements, text) is { } rule)
        {
            newText = rule.To;
        }
        else if (KeyboardLayouts.GetNext(target.Layout) is { } nextLayout)
        {
            newText = LayoutConverter.Convert(text, _layouts.GetMap(target.Layout), _layouts.GetMap(nextLayout));
            newLayout = nextLayout;
        }
        else
        {
            return;
        }

        // Taken now: the timer must not replace it with the selected text while we work.
        var previous = _snapshotSequence == sequenceBefore ? _snapshot : null;
        var selection = _clipboard.Capture();

        if (!Paste(newText))
        {
            // The text is read-only: the user has just copied it, so leave it in the clipboard.
            RestoreClipboard(selection ?? ClipboardAccess.CreateTextSnapshot(text));
            return;
        }

        if (newLayout is { } layout)
        {
            KeyboardLayouts.Switch(target, layout);

            // Selected for the next press of the hotkey. A combination is final: the caret just stays after it.
            SelectPasted(newText);
        }

        // When the previous contents are unknown, the clipboard keeps the new text.
        RestoreClipboard(previous ?? ClipboardAccess.CreateTextSnapshot(newText));
    }

    private bool Paste(string text)
    {
        _offeredText = text;
        _isRendered = false;

        if (!_clipboard.OfferText())
        {
            return false;
        }

        // A clipboard manager may ask for the text at once. Then there is no way to see when it is pasted.
        DispatchMessages();
        var isSignalLost = _isRendered;
        InputSender.Paste();

        if (isSignalLost)
        {
            Wait(UnconfirmedPasteDelayMs);
            return true;
        }

        if (!WaitUntil(() => _isRendered, PasteTimeoutMs))
        {
            return false;
        }

        Wait(AfterPasteDelayMs);
        return true;
    }

    private static void SelectPasted(string text)
    {
        // The caret passes a combined character or a line break in one step.
        var length = new StringInfo(text).LengthInTextElements;

        if (length is > 0 and <= MaxSelectionLength)
        {
            InputSender.SelectBeforeCaret(length);
            Wait(AfterSelectionDelayMs);
        }
    }

    private void RestoreClipboard(ClipboardSnapshot snapshot)
    {
        _offeredText = null;

        if (_clipboard.Restore(snapshot))
        {
            _snapshot = snapshot;
            _snapshotSequence = ClipboardAccess.SequenceNumber;
        }
    }

    private static void Wait(int timeoutMs) => WaitUntil(() => false, timeoutMs);

    /// <summary>Waits without blocking the window: it has to answer when the text is pasted.</summary>
    private static bool WaitUntil(Func<bool> condition, int timeoutMs)
    {
        const uint pollIntervalMs = 10;
        var watch = Stopwatch.StartNew();

        while (!condition())
        {
            var remaining = timeoutMs - watch.ElapsedMilliseconds;

            if (remaining <= 0)
            {
                return false;
            }

            PInvoke.MsgWaitForMultipleObjectsEx(
                [],
                (uint)Math.Min(remaining, pollIntervalMs),
                QUEUE_STATUS_FLAGS.QS_ALLINPUT,
                MSG_WAIT_FOR_MULTIPLE_OBJECTS_EX_FLAGS.MWMO_INPUTAVAILABLE);
            DispatchMessages();
        }

        return true;
    }

    private static void DispatchMessages() => System.Windows.Forms.Application.DoEvents();
}
