using AfKeyboardSwitcher.Core.Layouts;

namespace AfKeyboardSwitcher.Core.Tests;

public class LayoutOrderTests
{
    [Theory]
    [InlineData("00000409", null, null, 0x04090409u)]
    [InlineData("00000422", "00020422", "00a8", 0xF0A80422u)]
    [InlineData("d0010419", "00000409", null, 0x04090419u)]
    [InlineData("E0010411", null, null, 0xE0010411u)]
    public void FindsTheHandle(string preloadId, string? substituteId, string? variantId, uint expected) =>
        Assert.Equal(expected, LayoutOrder.GetHandle(preloadId, substituteId, _ => variantId));

    [Fact]
    public void IgnoresAnInvalidId() => Assert.Null(LayoutOrder.GetHandle("layout", null, _ => null));

    [Fact]
    public void SortsByThePreferredOrder() =>
        Assert.Equal([2u, 1u, 3u, 4u], LayoutOrder.Sort([1, 2, 3, 4], [2, 5, 1, 2]));
}
