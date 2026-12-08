using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Listecky.Core;

/// <summary>
/// Ukládá lístečky do jednoho JSON souboru. Zápis je atomický (přes dočasný soubor),
/// takže pád aplikace uprostřed ukládání nepoškodí data. Poškozený soubor se
/// při načtení odloží stranou, aby o něj uživatel nepřišel.
/// </summary>
public sealed class NoteStore
{
    public const int CurrentVersion = 1;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
    };

    public NoteStore(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        FilePath = filePath;
    }

    public string FilePath { get; }

    public static string DefaultFilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Listecky",
        "notes.json");

    /// <summary>Kam byl naposledy odložen poškozený soubor (pokud vůbec).</summary>
    public string? LastCorruptBackupPath { get; private set; }

    public IReadOnlyList<Note> Load()
    {
        if (!File.Exists(FilePath))
        {
            return [];
        }

        try
        {
            using var stream = File.OpenRead(FilePath);
            var file = JsonSerializer.Deserialize<NotesFile>(stream, JsonOptions);
            return file?.Notes?.Where(n => n is not null).ToList() ?? [];
        }
        catch (JsonException)
        {
            BackUpCorruptFile();
            return [];
        }
    }

    public void Save(IEnumerable<Note> notes)
    {
        ArgumentNullException.ThrowIfNull(notes);

        var directory = Path.GetDirectoryName(Path.GetFullPath(FilePath))!;
        Directory.CreateDirectory(directory);

        var tempPath = FilePath + ".tmp";
        using (var stream = File.Create(tempPath))
        {
            JsonSerializer.Serialize(stream, new NotesFile(CurrentVersion, notes.ToList()), JsonOptions);
        }

        File.Move(tempPath, FilePath, overwrite: true);
    }

    private void BackUpCorruptFile()
    {
        var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        var backup = Path.ChangeExtension(FilePath, $".corrupt-{stamp}.json");
        File.Copy(FilePath, backup, overwrite: true);
        LastCorruptBackupPath = backup;
    }

    private sealed record NotesFile(int Version, List<Note> Notes);
}
