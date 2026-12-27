using Windows.Win32;
using Windows.Win32.UI.Input.KeyboardAndMouse;

namespace AfKeyboardSwitcher.Native;

/// <summary>Presses keys on behalf of the user.</summary>
internal static class InputSender
{
    /// <summary>Marks our own events, so that the keyboard hook can tell them from the others.</summary>
    public const nuint Signature = 0x41464B53;

    /// <summary>Presses Ctrl+V and leaves both Ctrl keys released.</summary>
    public static void Paste() => Send(
    [
        .. ReleaseControls(),
        Key(VIRTUAL_KEY.VK_LCONTROL, isDown: true),
        Key(VIRTUAL_KEY.VK_V, isDown: true),
        Key(VIRTUAL_KEY.VK_V, isDown: false),
        Key(VIRTUAL_KEY.VK_LCONTROL, isDown: false),
    ]);

    /// <summary>Selects a number of characters before the caret and leaves the caret at the end of them.</summary>
    public static void SelectBeforeCaret(int count) => Send(
    [
        .. Press(VIRTUAL_KEY.VK_LEFT, count),
        Key(VIRTUAL_KEY.VK_LSHIFT, isDown: true),
        .. Press(VIRTUAL_KEY.VK_RIGHT, count),
        Key(VIRTUAL_KEY.VK_LSHIFT, isDown: false),
    ]);

    public static void SetKey(VIRTUAL_KEY key, bool isDown) => Send([Key(key, isDown)]);

    private static IEnumerable<INPUT> ReleaseControls() =>
        new[] { VIRTUAL_KEY.VK_LCONTROL, VIRTUAL_KEY.VK_RCONTROL }
            .Where(key => PInvoke.GetAsyncKeyState((int)key) < 0)
            .Select(key => Key(key, isDown: false));

    private static IEnumerable<INPUT> Press(VIRTUAL_KEY key, int count) =>
        Enumerable.Range(0, count).SelectMany(_ => new[] { Key(key, isDown: true), Key(key, isDown: false) });

    private static INPUT Key(VIRTUAL_KEY key, bool isDown)
    {
        var flags = isDown ? 0 : KEYBD_EVENT_FLAGS.KEYEVENTF_KEYUP;

        // Without this flag the arrow is the numeric keypad one, and Shift+arrow does not select.
        if (key is VIRTUAL_KEY.VK_LEFT or VIRTUAL_KEY.VK_RIGHT or VIRTUAL_KEY.VK_RCONTROL)
        {
            flags |= KEYBD_EVENT_FLAGS.KEYEVENTF_EXTENDEDKEY;
        }

        var input = new INPUT { type = INPUT_TYPE.INPUT_KEYBOARD };
        input.Anonymous.ki = new KEYBDINPUT
        {
            wVk = key,
            wScan = key switch
            {
                VIRTUAL_KEY.VK_LCONTROL or VIRTUAL_KEY.VK_RCONTROL => 0x1D,
                VIRTUAL_KEY.VK_LSHIFT => 0x2A,
                VIRTUAL_KEY.VK_LEFT => 0x4B,
                VIRTUAL_KEY.VK_RIGHT => 0x4D,
                VIRTUAL_KEY.VK_V => 0x2F,
                _ => 0,
            },
            dwFlags = flags,
            dwExtraInfo = Signature,
        };
        return input;
    }

    private static unsafe void Send(INPUT[] inputs) => PInvoke.SendInput(inputs, sizeof(INPUT));
}
