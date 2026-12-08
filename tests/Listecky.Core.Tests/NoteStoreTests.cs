using Listecky.Core;

namespace Listecky.Core.Tests;

public sealed class NoteStoreTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "listecky-tests-" + Guid.NewGuid().ToString("N"));

    private string FilePath => Path.Combine(_dir, "sub", "notes.json");

    public void Dispose()
    {
        if (Directory.Exists(_dir))
        {
            Directory.Delete(_dir, recursive: true);
        }
    }

    [Fact]
    public void Load_returns_empty_when_file_does_not_exist()
    {
        var store = new NoteStore(FilePath);

        Assert.Empty(store.Load());
    }

    [Fact]
    public void Save_creates_directory_and_roundtrips_all_fields()
    {
        var store = new NoteStore(FilePath);
        var original = new Note
        {
            Content = "<Section>ahoj</Section>",
            PlainText = "Nákup\nmléko, chleba",
            Color = NoteColor.Purple,
            IsOpen = false,
            IsPinned = true,
            Left = 120.5,
            Top = 80,
            Width = 350,
            Height = 400,
            FontScale = 1.25,
            DeletedAt = new DateTimeOffset(2026, 12, 7, 9, 0, 0, TimeSpan.FromHours(1)),
            ModifiedAt = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.FromHours(1)),
        };

        store.Save([original]);
        var loaded = Assert.Single(new NoteStore(FilePath).Load());

        Assert.Equal(original.Id, loaded.Id);
        Assert.Equal(original.Content, loaded.Content);
        Assert.Equal(original.PlainText, loaded.PlainText);
        Assert.Equal(NoteColor.Purple, loaded.Color);
        Assert.False(loaded.IsOpen);
        Assert.True(loaded.IsPinned);
        Assert.Equal(120.5, loaded.Left);
        Assert.Equal(80, loaded.Top);
        Assert.Equal(350, loaded.Width);
        Assert.Equal(400, loaded.Height);
        Assert.Equal(1.25, loaded.FontScale);
        Assert.Equal(original.DeletedAt, loaded.DeletedAt);
        Assert.Equal(original.CreatedAt, loaded.CreatedAt);
        Assert.Equal(original.ModifiedAt, loaded.ModifiedAt);
    }

    [Fact]
    public void Save_overwrites_previous_content_and_leaves_no_temp_file()
    {
        var store = new NoteStore(FilePath);
        store.Save([new Note(), new Note()]);
        store.Save([new Note { PlainText = "jediný" }]);

        var loaded = Assert.Single(store.Load());
        Assert.Equal("jediný", loaded.PlainText);
        Assert.False(File.Exists(FilePath + ".tmp"));
    }

    [Fact]
    public void Colors_are_stored_as_text()
    {
        var store = new NoteStore(FilePath);
        store.Save([new Note { Color = NoteColor.Charcoal }]);

        Assert.Contains("\"charcoal\"", File.ReadAllText(FilePath), StringComparison.Ordinal);
    }

    [Fact]
    public void Corrupt_file_is_backed_up_and_load_returns_empty()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, "{ tohle není json");
        var store = new NoteStore(FilePath);

        Assert.Empty(store.Load());
        Assert.NotNull(store.LastCorruptBackupPath);
        Assert.Equal("{ tohle není json", File.ReadAllText(store.LastCorruptBackupPath!));
    }

    [Fact]
    public void Missing_optional_fields_get_defaults()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, """{ "version": 1, "notes": [ { "plainText": "x" } ] }""");

        var note = Assert.Single(new NoteStore(FilePath).Load());

        Assert.Equal(NoteColor.Yellow, note.Color);
        Assert.Equal(Note.DefaultWidth, note.Width);
        Assert.Null(note.Left);
        Assert.Equal(1.0, note.FontScale);
        Assert.False(note.IsDeleted);
        Assert.NotEqual(Guid.Empty, note.Id);
    }
}
