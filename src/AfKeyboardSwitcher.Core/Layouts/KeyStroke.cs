namespace AfKeyboardSwitcher.Core.Layouts;

[Flags]
public enum KeyModifiers
{
    None = 0,
    Shift = 1,
    AltGr = 2,
}

/// <summary>A physical key together with the modifiers held while it is pressed.</summary>
public readonly record struct KeyStroke(ushort ScanCode, KeyModifiers Modifiers);
