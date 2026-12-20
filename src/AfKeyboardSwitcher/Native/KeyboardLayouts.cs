using AfKeyboardSwitcher.Core.Layouts;
using Microsoft.Win32;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using Windows.Win32.UI.WindowsAndMessaging;

namespace AfKeyboardSwitcher.Native;

/// <summary>The window that gets the keyboard input and its layout (the low 32 bits of the handle).</summary>
internal readonly record struct InputTarget(HWND Window, uint Layout);

/// <summary>The keyboard layouts installed in the system.</summary>
internal sealed class KeyboardLayouts
{
    private readonly Dictionary<uint, LayoutMap> _maps = [];

    public static unsafe InputTarget? GetInputTarget()
    {
        var window = PInvoke.GetForegroundWindow();
        var thread = window.IsNull ? 0 : PInvoke.GetWindowThreadProcessId(window, null);

        if (thread == 0)
        {
            return null;
        }

        // The focused control may belong to another thread than the top-level window.
        var info = new GUITHREADINFO { cbSize = (uint)sizeof(GUITHREADINFO) };

        if (PInvoke.GetGUIThreadInfo(thread, ref info) && !info.hwndFocus.IsNull)
        {
            window = info.hwndFocus;
            thread = PInvoke.GetWindowThreadProcessId(window, null);
        }

        return new InputTarget(window, ToId(PInvoke.GetKeyboardLayout(thread)));
    }

    /// <summary>Returns the layout that follows in the order of Windows, or null when there is only one.</summary>
    public static uint? GetNext(uint layout)
    {
        var layouts = LayoutOrder.Sort(GetInstalled().Select(ToId), GetPreferredOrder()).ToList();

        if (layouts.Count == 0)
        {
            return null;
        }

        var next = layouts[(layouts.IndexOf(layout) + 1) % layouts.Count];
        return next == layout ? null : next;
    }

    public static void Switch(InputTarget target, uint layout) =>
        PInvoke.PostMessage(target.Window, PInvoke.WM_INPUTLANGCHANGEREQUEST, 0, (nint)ToHandle(layout));

    public LayoutMap GetMap(uint layout)
    {
        if (!_maps.TryGetValue(layout, out var map))
        {
            map = new LayoutMap(ReadEntries(ToHandle(layout)));
            _maps.Add(layout, map);
        }

        return map;
    }

    private static uint ToId(HKL layout) => unchecked((uint)(nint)layout);

    // The handles are sign-extended to 64 bits.
    private static HKL ToHandle(uint layout) => (HKL)(nint)unchecked((int)layout);

    private static HKL[] GetInstalled()
    {
        var layouts = new HKL[PInvoke.GetKeyboardLayoutList([])];
        var count = PInvoke.GetKeyboardLayoutList(layouts);
        return layouts[..count];
    }

    private static List<uint> GetPreferredOrder()
    {
        using var preload = Registry.CurrentUser.OpenSubKey(@"Keyboard Layout\Preload");
        using var substitutes = Registry.CurrentUser.OpenSubKey(@"Keyboard Layout\Substitutes");

        return preload is null ? [] :
        [
            .. preload.GetValueNames()
                .Where(name => int.TryParse(name, out _))
                .OrderBy(int.Parse)
                .Select(name => preload.GetValue(name))
                .OfType<string>()
                .Select(id => LayoutOrder.GetHandle(id, substitutes?.GetValue(id) as string, GetVariantId))
                .OfType<uint>(),
        ];
    }

    private static string? GetVariantId(string layoutId)
    {
        using var key = Registry.LocalMachine.OpenSubKey(
            $@"SYSTEM\CurrentControlSet\Control\Keyboard Layouts\{layoutId}");
        return key?.GetValue("Layout Id") as string;
    }

    private static List<(KeyStroke Stroke, char Character)> ReadEntries(HKL layout)
    {
        KeyModifiers[] levels =
            [KeyModifiers.None, KeyModifiers.Shift, KeyModifiers.AltGr, KeyModifiers.Shift | KeyModifiers.AltGr];
        var entries = new List<(KeyStroke, char)>();

        foreach (var modifiers in levels)
        {
            foreach (var scanCode in GetCharacterKeys())
            {
                if (ReadCharacter(scanCode, modifiers, layout) is { } character)
                {
                    entries.Add((new KeyStroke(scanCode, modifiers), character));
                }
            }
        }

        return entries;
    }

    /// <summary>
    /// The scan codes of the main block without Space and the control keys. 0x56 is the extra key next to the left
    /// Shift; it repeats characters of other keys, so it goes last.
    /// </summary>
    private static IEnumerable<ushort> GetCharacterKeys() =>
        new (int First, int Last)[] { (0x02, 0x0D), (0x10, 0x1B), (0x1E, 0x29), (0x2B, 0x35), (0x56, 0x56) }
            .SelectMany(range => Enumerable.Range(range.First, range.Last - range.First + 1))
            .Select(scanCode => (ushort)scanCode);

    private static unsafe char? ReadCharacter(ushort scanCode, KeyModifiers modifiers, HKL layout)
    {
        // Do not change the keyboard state: otherwise dead keys would affect what the user types.
        const uint keepKeyboardState = 1 << 2;
        const byte pressed = 0x80;
        const int bufferLength = 8;

        var state = stackalloc byte[256];
        new Span<byte>(state, 256).Clear();

        if (modifiers.HasFlag(KeyModifiers.Shift))
        {
            state[(int)VIRTUAL_KEY.VK_SHIFT] = pressed;
        }

        if (modifiers.HasFlag(KeyModifiers.AltGr))
        {
            state[(int)VIRTUAL_KEY.VK_CONTROL] = pressed;
            state[(int)VIRTUAL_KEY.VK_MENU] = pressed;
        }

        var key = PInvoke.MapVirtualKeyEx(scanCode, MAP_VIRTUAL_KEY_TYPE.MAPVK_VSC_TO_VK_EX, layout);
        var buffer = stackalloc char[bufferLength];
        var length = PInvoke.ToUnicodeEx(key, scanCode, state, buffer, bufferLength, keepKeyboardState, layout);

        // -1 is a dead key, its own character is in the buffer. Ligatures (2 and more) are not supported.
        return length is 1 or -1 && !char.IsControl(buffer[0]) ? buffer[0] : null;
    }
}
