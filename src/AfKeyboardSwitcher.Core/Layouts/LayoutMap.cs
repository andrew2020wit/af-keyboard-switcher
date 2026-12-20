namespace AfKeyboardSwitcher.Core.Layouts;

/// <summary>Two-way mapping between key strokes and the characters they type in one keyboard layout.</summary>
public sealed class LayoutMap
{
    private readonly Dictionary<KeyStroke, char> _charByStroke = [];
    private readonly Dictionary<char, KeyStroke> _strokeByChar = [];

    /// <param name="entries">
    /// The order matters: when several strokes type the same character, the first one is used to look it up.
    /// </param>
    public LayoutMap(IEnumerable<(KeyStroke Stroke, char Character)> entries)
    {
        foreach (var (stroke, character) in entries)
        {
            _charByStroke[stroke] = character;
            _strokeByChar.TryAdd(character, stroke);
        }
    }

    public bool TryGetChar(KeyStroke stroke, out char character) => _charByStroke.TryGetValue(stroke, out character);

    public bool TryGetStroke(char character, out KeyStroke stroke) => _strokeByChar.TryGetValue(character, out stroke);
}
