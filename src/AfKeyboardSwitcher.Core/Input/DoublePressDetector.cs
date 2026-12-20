namespace AfKeyboardSwitcher.Core.Input;

public enum PressKind
{
    /// <summary>The first press: a second one may follow.</summary>
    First,

    /// <summary>The second press in time: the hotkey is complete.</summary>
    Second,

    /// <summary>The key is held down and repeats itself.</summary>
    AutoRepeat,
}

/// <summary>Tells a double press of one key from single presses and from the auto-repeat.</summary>
public sealed class DoublePressDetector
{
    private bool _isDown;
    private uint? _firstPressTime;

    /// <summary>The longest time between the two presses.</summary>
    public uint IntervalMs { get; set; } = 500;

    /// <param name="timeMs">System time of the event in milliseconds. It may wrap around.</param>
    public PressKind KeyDown(uint timeMs)
    {
        if (_isDown)
        {
            return PressKind.AutoRepeat;
        }

        _isDown = true;

        if (_firstPressTime is { } firstPressTime && unchecked(timeMs - firstPressTime) <= IntervalMs)
        {
            _firstPressTime = null;
            return PressKind.Second;
        }

        _firstPressTime = timeMs;
        return PressKind.First;
    }

    public void KeyUp() => _isDown = false;

    /// <summary>Forgets the first press: another key was pressed or the modifier was released.</summary>
    public void Cancel() => _firstPressTime = null;
}
