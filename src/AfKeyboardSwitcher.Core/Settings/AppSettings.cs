using AfKeyboardSwitcher.Core.Replacements;

namespace AfKeyboardSwitcher.Core.Settings;

public sealed record AppSettings
{
    public const int MinDoublePressIntervalMs = 200;
    public const int MaxDoublePressIntervalMs = 1500;

    public int DoublePressIntervalMs { get; init; } = 500;

    public IReadOnlyList<ReplacementRule> Replacements { get; init; } =
    [
        new("№№", "##"),
        new("=Ю", "=>"),
    ];

    /// <summary>Repairs values that may come from a file edited by hand.</summary>
    public AppSettings Normalize() => this with
    {
        DoublePressIntervalMs = Math.Clamp(DoublePressIntervalMs, MinDoublePressIntervalMs, MaxDoublePressIntervalMs),
        Replacements = [.. (Replacements ?? []).Where(rule => rule is { To: not null } && !string.IsNullOrEmpty(rule.From))],
    };
}
