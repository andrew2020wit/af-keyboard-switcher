using AfKeyboardSwitcher.Core.Layouts;

namespace AfKeyboardSwitcher.Core.Tests;

/// <summary>Layouts written down by hand: the keys are numbered in the order of the characters.</summary>
internal static class TestLayouts
{
    public static readonly LayoutMap English = Create(
        "`1234567890-=qwertyuiop[]asdfghjkl;'zxcvbnm,./",
        "~!@#$%^&*()_+QWERTYUIOP{}ASDFGHJKL:\"ZXCVBNM<>?");

    public static readonly LayoutMap Russian = Create(
        "ё1234567890-=йцукенгшщзхъфывапролджэячсмитьбю.",
        "Ё!\"№;%:?*()_+ЙЦУКЕНГШЩЗХЪФЫВАПРОЛДЖЭЯЧСМИТЬБЮ,");

    public static readonly LayoutMap Ukrainian = Create(
        "'1234567890-=йцукенгшщзхїфівапролджєячсмитьбю.",
        "₴!\"№;%:?*()_+ЙЦУКЕНГШЩЗХЇФІВАПРОЛДЖЄЯЧСМИТЬБЮ,",
        ('г', 'ґ'));

    private static LayoutMap Create(string plain, string shifted, params (char Key, char Character)[] altGr)
    {
        Assert.Equal(plain.Length, shifted.Length);

        return new LayoutMap(
        [
            .. plain.Select((character, key) => (new KeyStroke((ushort)key, KeyModifiers.None), character)),
            .. shifted.Select((character, key) => (new KeyStroke((ushort)key, KeyModifiers.Shift), character)),
            .. altGr.Select(pair => (new KeyStroke((ushort)plain.IndexOf(pair.Key), KeyModifiers.AltGr), pair.Character)),
        ]);
    }
}
