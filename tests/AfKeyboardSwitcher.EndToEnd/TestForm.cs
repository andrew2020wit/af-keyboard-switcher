using System.Diagnostics;

namespace AfKeyboardSwitcher.EndToEnd;

/// <summary>Runs the scenarios in its own text boxes and prints the results to the console.</summary>
internal sealed class TestForm : Form
{
    private const int English = 0x0409;
    private const int Russian = 0x0419;
    private const int Ukrainian = 0x0422;
    private const string OldClipboard = "old clipboard";

    private readonly TextBox _textBox = new() { Multiline = true, Dock = DockStyle.Fill };
    private readonly RichTextBox _richTextBox = new() { Dock = DockStyle.Bottom, Height = 120 };
    private TextBoxBase _target;

    public TestForm()
    {
        Text = "End-to-end test: do not touch the keyboard";
        TopMost = true;
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(500, 320);
        Controls.AddRange(_textBox, _richTextBox);
        _target = _textBox;
        Shown += async (_, _) =>
        {
            await RunAll();
            Close();
        };
    }

    public int FailureCount { get; private set; }

    private static int Language => InputLanguage.CurrentInputLanguage.Culture.LCID & 0xFFFF;

    private async Task RunAll()
    {
        (string Name, Func<Task> Run)[] scenarios =
        [
            ("cycles through the three layouts", CycleLayouts),
            ("cycles while Ctrl is held", CycleWithHeldControl),
            ("replaces a part of the text", ReplacePart),
            ("selects several lines", ReplaceLines),
            ("leaves the caret at the end of the selection", KeepCaretAtEnd),
            ("replaces a combination and keeps the layout", ReplaceCombinations),
            ("does nothing without a selection", IgnoreNoSelection),
            ("does nothing after a single Ctrl+C", IgnoreSinglePress),
            ("leaves a read-only text in the clipboard", KeepReadOnly),
            ("restores an image in the clipboard", RestoreImage),
        ];

        foreach (var box in new TextBoxBase[] { _textBox, _richTextBox })
        {
            _target = box;

            foreach (var (name, run) in scenarios)
            {
                try
                {
                    await run();
                    Console.WriteLine($"ok    {box.GetType().Name}: {name}");
                }
                catch (InvalidOperationException error)
                {
                    FailureCount++;
                    Console.WriteLine($"FAIL  {box.GetType().Name}: {name}: {error.Message}");
                }
                finally
                {
                    Keyboard.Up(Keyboard.C);
                    Keyboard.Up(Keyboard.Control);
                    _target.ReadOnly = false;
                }
            }
        }
    }

    private async Task CycleLayouts()
    {
        await Prepare("Ghbdsn", English);
        await PressHotkey();
        await Expect("Привыт", "Привыт", Russian);
        // The hotkey works again after the clipboard is restored.
        await ExpectClipboard(OldClipboard);
        await PressHotkey();
        await Expect("Привіт", "Привіт", Ukrainian);
        await ExpectClipboard(OldClipboard);
        await PressHotkey();
        await Expect("Ghbdsn", "Ghbdsn", English);
        await ExpectClipboard(OldClipboard);
    }

    private async Task CycleWithHeldControl()
    {
        await Prepare("Ghbdsn", English);
        Keyboard.Down(Keyboard.Control);
        await PressKeyTwice();
        await Expect("Привыт", "Привыт", Russian);
        await ExpectClipboard(OldClipboard);
        await Until(() => Keyboard.IsDown(Keyboard.Control), "Ctrl is not held any more");
        await PressKeyTwice();
        await Expect("Привіт", "Привіт", Ukrainian);
        await ExpectClipboard(OldClipboard);
        Keyboard.Up(Keyboard.Control);
        await Until(() => !Keyboard.IsDown(Keyboard.Control), "Ctrl is stuck");
    }

    private async Task ReplacePart()
    {
        await Prepare("abc Yfghbvth def", English, 4, 8);
        await PressHotkey();
        await Expect("abc Например def", "Например", Russian);
    }

    private async Task KeepCaretAtEnd()
    {
        await Prepare("abc Yfghbvth def", English, 4, 8);
        await PressHotkey();
        await Expect("abc Например def", "Например", Russian);
        await ExpectClipboard(OldClipboard);

        // Shift+Left moves the end of the selection where the caret is.
        Keyboard.Down(Keyboard.Shift);
        Keyboard.Down(Keyboard.Left);
        Keyboard.Up(Keyboard.Left);
        Keyboard.Up(Keyboard.Shift);
        await Expect("abc Например def", "Наприме", Russian);
    }

    private async Task ReplaceLines()
    {
        await Prepare("Ghbdtn/\r\nRfr ltkf&", English);
        await PressHotkey();
        await Expect("Привет.\nКак дела?", "Привет.\nКак дела?", Russian);
    }

    private async Task ReplaceCombinations()
    {
        await Prepare("№№", Russian);
        await PressHotkey();
        await Expect("##", "", Russian);
        await ExpectClipboard(OldClipboard);
        await ExpectCaret(2);

        await Prepare("a =Ю b", Russian, 2, 2);
        await PressHotkey();
        await Expect("a => b", "", Russian);
        await ExpectClipboard(OldClipboard);
        await ExpectCaret(4);
    }

    private async Task IgnoreNoSelection()
    {
        await Prepare("Yfghbvth", English, 3, 0);
        await PressHotkey();
        await Task.Delay(700);
        await Expect("Yfghbvth", "", English);
        await ExpectClipboard(OldClipboard);
    }

    private async Task IgnoreSinglePress()
    {
        await Prepare("Yfghbvth", English);
        Keyboard.Down(Keyboard.Control);
        await PressKey();
        Keyboard.Up(Keyboard.Control);
        await Task.Delay(700);
        await Expect("Yfghbvth", "Yfghbvth", English);
        await ExpectClipboard("Yfghbvth");
    }

    private async Task KeepReadOnly()
    {
        await Prepare("Yfghbvth", English);
        _target.ReadOnly = true;
        await PressHotkey();
        await Task.Delay(1700);
        await Expect("Yfghbvth", "Yfghbvth", English);
        await ExpectClipboard("Yfghbvth");
    }

    private async Task RestoreImage()
    {
        using var image = new Bitmap(40, 30);
        await Prepare("Yfghbvth", English, setClipboard: () => Clipboard.SetImage(image));
        await PressHotkey();
        await Expect("Например", "Например", Russian);
        await Until(() => Clipboard.GetImage() is { Width: 40, Height: 30 }, "the image is not restored");
    }

    private async Task Prepare(string text, int language, int start = 0, int? length = null, Action? setClipboard = null)
    {
        (setClipboard ?? (() => Clipboard.SetText(OldClipboard)))();

        // The application remembers the clipboard a moment after it changes.
        await Task.Delay(1000);

        await EnsureForeground();
        InputLanguage.CurrentInputLanguage = InputLanguage.InstalledInputLanguages.Cast<InputLanguage>()
            .First(item => (item.Culture.LCID & 0xFFFF) == language);
        _target.Text = text;
        _target.Focus();
        _target.Select(start, length ?? _target.TextLength);
    }

    private async Task EnsureForeground()
    {
        for (var attempt = 0; attempt < 10 && !Keyboard.IsForeground(Handle); attempt++)
        {
            Keyboard.BringToForeground(Handle);
            await Task.Delay(100);
        }
    }

    private async Task PressHotkey()
    {
        Keyboard.Down(Keyboard.Control);
        await PressKeyTwice();
        Keyboard.Up(Keyboard.Control);
    }

    private async Task PressKeyTwice()
    {
        await PressKey();
        await Task.Delay(70);
        await PressKey();
    }

    private async Task PressKey()
    {
        if (!Keyboard.IsForeground(Handle))
        {
            throw new InvalidOperationException("the window is not active");
        }

        Keyboard.Down(Keyboard.C);
        await Task.Delay(40);
        Keyboard.Up(Keyboard.C);
    }

    private async Task Expect(string text, string selection, int language)
    {
        string Actual() =>
            $"text \"{Normalize(_target.Text)}\", selected \"{Normalize(_target.SelectedText)}\", layout {Language:X4}";

        var expected = $"text \"{text}\", selected \"{selection}\", layout {language:X4}";
        await Until(() => Actual() == expected, () => $"expected {expected}; got {Actual()}");
    }

    /// <summary>Only for a text without a selection.</summary>
    private Task ExpectCaret(int position) =>
        Until(() => _target.SelectionStart == position, () => $"the caret is at {_target.SelectionStart}");

    private static Task ExpectClipboard(string text) =>
        Until(() => Clipboard.GetText() == text, () => $"the clipboard has \"{Clipboard.GetText()}\"");

    private static string Normalize(string text) => text.ReplaceLineEndings("\n");

    private static Task Until(Func<bool> condition, string error) => Until(condition, () => error);

    private static async Task Until(Func<bool> condition, Func<string> error)
    {
        var watch = Stopwatch.StartNew();

        while (!condition())
        {
            if (watch.ElapsedMilliseconds > 2000)
            {
                throw new InvalidOperationException(error());
            }

            await Task.Delay(20);
        }
    }
}
