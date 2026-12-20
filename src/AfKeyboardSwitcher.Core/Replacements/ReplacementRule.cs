namespace AfKeyboardSwitcher.Core.Replacements;

/// <summary>A user-defined combination: the text <paramref name="From"/> is replaced with <paramref name="To"/>.</summary>
public sealed record ReplacementRule(string From, string To);

public static class ReplacementRules
{
    /// <summary>Finds the rule for a text. The whole text has to match, the case is significant.</summary>
    public static ReplacementRule? Find(IEnumerable<ReplacementRule> rules, string text) =>
        rules.FirstOrDefault(rule => string.Equals(rule.From, text, StringComparison.Ordinal));
}
