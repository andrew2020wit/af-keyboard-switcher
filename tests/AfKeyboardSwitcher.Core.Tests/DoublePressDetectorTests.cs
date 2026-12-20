using AfKeyboardSwitcher.Core.Input;

namespace AfKeyboardSwitcher.Core.Tests;

public class DoublePressDetectorTests
{
    private readonly DoublePressDetector _detector = new() { IntervalMs = 500 };

    [Theory]
    [InlineData(1000u, 1500u, PressKind.Second)]
    [InlineData(1000u, 1501u, PressKind.First)]
    [InlineData(uint.MaxValue - 100, 100u, PressKind.Second)]
    public void ComparesTheTimeBetweenPresses(uint first, uint second, PressKind expected)
    {
        Assert.Equal(PressKind.First, Press(first));
        Assert.Equal(expected, Press(second));
    }

    [Fact]
    public void AHeldKeyIsNotADoublePress()
    {
        Assert.Equal(PressKind.First, _detector.KeyDown(1000));
        Assert.Equal(PressKind.AutoRepeat, _detector.KeyDown(1100));
        Assert.Equal(PressKind.AutoRepeat, _detector.KeyDown(1200));
    }

    [Fact]
    public void FourPressesAreTwoDoublePresses() =>
        Assert.Equal(
            [PressKind.First, PressKind.Second, PressKind.First, PressKind.Second],
            new[] { Press(1000), Press(1100), Press(1200), Press(1300) });

    [Fact]
    public void CancelForgetsTheFirstPress()
    {
        Press(1000);
        _detector.Cancel();

        Assert.Equal(PressKind.First, Press(1100));
    }

    private PressKind Press(uint timeMs)
    {
        var kind = _detector.KeyDown(timeMs);
        _detector.KeyUp();
        return kind;
    }
}
