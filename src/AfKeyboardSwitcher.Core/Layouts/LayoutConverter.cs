namespace AfKeyboardSwitcher.Core.Layouts;

/// <summary>Retypes a text: the same keys are pressed, but in another keyboard layout.</summary>
public static class LayoutConverter
{
    /// <summary>Characters that the source layout cannot type are kept as they are.</summary>
    public static string Convert(string text, LayoutMap source, LayoutMap target) =>
        string.Create(text.Length, (text, source, target), static (result, state) =>
        {
            for (var i = 0; i < result.Length; i++)
            {
                result[i] = ConvertChar(state.text[i], state.source, state.target);
            }
        });

    private static char ConvertChar(char character, LayoutMap source, LayoutMap target)
    {
        if (!source.TryGetStroke(character, out var stroke))
        {
            return character;
        }

        if (target.TryGetChar(stroke, out var converted))
        {
            return converted;
        }

        // A letter typed with AltGr (Ukrainian "ґ") has no pair in layouts without AltGr: use the plain key.
        var plainStroke = stroke with { Modifiers = stroke.Modifiers & ~KeyModifiers.AltGr };
        return char.IsLetter(character) && target.TryGetChar(plainStroke, out converted) ? converted : character;
    }
}
