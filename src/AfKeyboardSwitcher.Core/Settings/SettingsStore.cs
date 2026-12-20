using System.Text.Encodings.Web;
using System.Text.Json;

namespace AfKeyboardSwitcher.Core.Settings;

/// <summary>Keeps the settings in a JSON file.</summary>
public sealed class SettingsStore(string filePath)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        // Keeps "№" and "=>" readable in the file.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public string FilePath { get; } = filePath;

    /// <summary>
    /// Returns the defaults when there is no file. A file that is not valid JSON is kept aside as
    /// <c>*.invalid</c>, so that the next save does not destroy it.
    /// </summary>
    public AppSettings Load()
    {
        if (!File.Exists(FilePath))
        {
            return new AppSettings();
        }

        try
        {
            var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath), JsonOptions);
            return (settings ?? new AppSettings()).Normalize();
        }
        catch (JsonException)
        {
            File.Move(FilePath, FilePath + ".invalid", overwrite: true);
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(FilePath))!);

        // Written to a temporary file first: a crash must not leave a half-written settings file.
        var temporaryPath = FilePath + ".tmp";
        File.WriteAllText(temporaryPath, JsonSerializer.Serialize(settings.Normalize(), JsonOptions));
        File.Move(temporaryPath, FilePath, overwrite: true);
    }
}
