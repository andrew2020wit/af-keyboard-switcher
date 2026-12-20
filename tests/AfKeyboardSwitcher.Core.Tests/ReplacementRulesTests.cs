using AfKeyboardSwitcher.Core.Replacements;

namespace AfKeyboardSwitcher.Core.Tests;

public class ReplacementRulesTests
{
    private static readonly ReplacementRule[] Rules = [new("№№", "##"), new("=Ю", "=>"), new("№№", "second")];

    [Theory]
    [InlineData("№№", "##")]
    [InlineData("=Ю", "=>")]
    public void FindsTheFirstRuleForTheWholeText(string text, string expected) =>
        Assert.Equal(expected, ReplacementRules.Find(Rules, text)?.To);

    [Theory]
    [InlineData("")]
    [InlineData("№")]
    [InlineData("№№№")]
    [InlineData("№№ ")]
    [InlineData("=ю")]
    public void IgnoresOtherTexts(string text) => Assert.Null(ReplacementRules.Find(Rules, text));
}
