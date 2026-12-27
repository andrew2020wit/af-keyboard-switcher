using System.Runtime.InteropServices;

namespace AfKeyboardSwitcher.EndToEnd;

/// <summary>Presses keys the way a user does: the events go through the whole system, the hook included.</summary>
internal static partial class Keyboard
{
    public const byte Control = 0xA2;
    public const byte C = 0x43;
    public const byte Shift = 0xA0;
    public const byte Left = 0x25;

    private const byte Alt = 0xA4;
    private const byte F24 = 0x87;
    private const uint Extended = 1;
    private const uint KeyUp = 2;

    public static void Down(byte key) => Send(key, 0);

    public static void Up(byte key) => Send(key, KeyUp);

    public static bool IsDown(byte key) => GetAsyncKeyState(key) < 0;

    public static bool IsForeground(nint window) => GetForegroundWindow() == window;

    public static void BringToForeground(nint window)
    {
        // Windows lets a background process do this while Alt is down. Alt alone would open the window menu, which
        // takes the next key, so it is pressed together with a key that does nothing.
        Send(Alt, 0);
        SetForegroundWindow(window);
        Send(F24, 0);
        Send(F24, KeyUp);
        Send(Alt, KeyUp);
    }

    private static void Send(byte key, uint flags)
    {
        // Otherwise it is the arrow of the numeric keypad, and Shift with it does not select.
        var extended = key == Left ? Extended : 0;
        keybd_event(key, (byte)MapVirtualKeyW(key, 0), flags | extended, 0);
    }

    [LibraryImport("user32.dll")]
    private static partial void keybd_event(byte key, byte scanCode, uint flags, nuint extraInfo);

    [LibraryImport("user32.dll")]
    private static partial uint MapVirtualKeyW(uint code, uint mapType);

    [LibraryImport("user32.dll")]
    private static partial short GetAsyncKeyState(int key);

    [LibraryImport("user32.dll")]
    private static partial nint GetForegroundWindow();

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetForegroundWindow(nint window);
}
