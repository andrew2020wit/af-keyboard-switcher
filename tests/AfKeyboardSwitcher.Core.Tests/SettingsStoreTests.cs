using AfKeyboardSwitcher.Core.Replacements;
using AfKeyboardSwitcher.Core.Settings;

namespace AfKeyboardSwitcher.Core.Tests;

public sealed class SettingsStoreTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
    private readonly SettingsStore _store;

    public SettingsStoreTests() => _store = new SettingsStore(Path.Combine(_folder, "settings.json"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public void ReturnsDefaultsWithoutAFile()
    {
        var settings = _store.Load();

        Assert.Equal(500, settings.DoublePressIntervalMs);
        Assert.Equal([new("№№", "##"), new("=Ю", "=>")], settings.Replacements);
    }

    [Fact]
    public void LoadsWhatWasSaved()
    {
        _store.Save(new AppSettings { DoublePressIntervalMs = 700, Replacements = [new("№", "#")] });

        var settings = _store.Load();
        Assert.Equal(700, settings.DoublePressIntervalMs);
        Assert.Equal([new ReplacementRule("№", "#")], settings.Replacements);
        Assert.Contains("№", File.ReadAllText(_store.FilePath));
    }

    [Fact]
    public void KeepsAnEmptyListOfReplacements()
    {
        _store.Save(new AppSettings { Replacements = [] });

        Assert.Empty(_store.Load().Replacements);
    }

    [Fact]
    public void RepairsValuesEditedByHand()
    {
        WriteFile("""{ "doublePressIntervalMs": 5, "replacements": [null, { "from": "", "to": "a" }, { "from": "b" }, { "from": "c", "to": "" }] }""");

        var settings = _store.Load();
        Assert.Equal(AppSettings.MinDoublePressIntervalMs, settings.DoublePressIntervalMs);
        Assert.Equal([new ReplacementRule("c", "")], settings.Replacements);
    }

    [Fact]
    public void KeepsAnInvalidFileAside()
    {
        WriteFile("{ broken");

        Assert.Equal(500, _store.Load().DoublePressIntervalMs);
        Assert.Equal("{ broken", File.ReadAllText(_store.FilePath + ".invalid"));
    }

    private void WriteFile(string content)
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(_store.FilePath, content);
    }
}
