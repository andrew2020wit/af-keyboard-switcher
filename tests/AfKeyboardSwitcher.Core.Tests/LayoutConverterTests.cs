using AfKeyboardSwitcher.Core.Layouts;

namespace AfKeyboardSwitcher.Core.Tests;

public class LayoutConverterTests
{
    [Theory]
    [InlineData("Yfghbvth", "Например")]
    [InlineData("Ghbdtn? rfr ltkf&", "Привет, как дела?")]
    [InlineData("", "")]
    public void ConvertsEnglishToRussian(string text, string expected) =>
        Assert.Equal(expected, LayoutConverter.Convert(text, TestLayouts.English, TestLayouts.Russian));

    [Theory]
    [InlineData("руддщ", "hello")]
    [InlineData("№", "#")]
    public void ConvertsRussianToEnglish(string text, string expected) =>
        Assert.Equal(expected, LayoutConverter.Convert(text, TestLayouts.Russian, TestLayouts.English));

    [Fact]
    public void ConvertsThroughAllLayoutsAndBack()
    {
        var russian = LayoutConverter.Convert("Gsd]' 12", TestLayouts.English, TestLayouts.Russian);
        var ukrainian = LayoutConverter.Convert(russian, TestLayouts.Russian, TestLayouts.Ukrainian);
        var english = LayoutConverter.Convert(ukrainian, TestLayouts.Ukrainian, TestLayouts.English);

        Assert.Equal("Пывъэ 12", russian);
        Assert.Equal("Півїє 12", ukrainian);
        Assert.Equal("Gsd]' 12", english);
    }

    [Fact]
    public void KeepsCharactersTheSourceLayoutCannotType() =>
        Assert.Equal("Привет\r\n\t😀 Например", LayoutConverter.Convert(
            "Привет\r\n\t😀 Yfghbvth", TestLayouts.English, TestLayouts.Russian));

    [Fact]
    public void UsesThePlainKeyForAnAltGrLetterMissingInTheTarget() =>
        Assert.Equal("ufyjr", LayoutConverter.Convert("ґанок", TestLayouts.Ukrainian, TestLayouts.English));

    [Fact]
    public void UsesTheFirstStrokeWhenSeveralTypeTheSameCharacter()
    {
        var first = new KeyStroke(1, KeyModifiers.None);
        var map = new LayoutMap([(first, '\\'), (new KeyStroke(2, KeyModifiers.None), '\\')]);

        Assert.True(map.TryGetStroke('\\', out var stroke));
        Assert.Equal(first, stroke);
    }
}
