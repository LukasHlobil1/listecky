using Listecky.Core;

namespace Listecky.Core.Tests;

public sealed class NoteTests
{
    [Fact]
    public void Title_is_first_non_empty_line()
    {
        var note = new Note { PlainText = "\n   \n  Nákup  \nmléko\r\nchleba" };

        Assert.Equal("Nákup", note.Title);
        Assert.Equal("mléko chleba", note.Preview);
    }

    [Fact]
    public void Empty_note_has_placeholder_title()
    {
        var note = new Note { PlainText = "  \n " };

        Assert.True(note.IsEmpty);
        Assert.Equal(Note.EmptyTitle, note.Title);
        Assert.Equal(string.Empty, note.Preview);
    }

    [Fact]
    public void Long_preview_is_truncated_with_ellipsis()
    {
        var note = new Note { PlainText = "Titulek\n" + new string('a', 500) };

        Assert.EndsWith("…", note.Preview, StringComparison.Ordinal);
        Assert.True(note.Preview.Length <= 141);
    }

    [Fact]
    public void Touch_updates_modified_time()
    {
        var note = new Note();
        var when = new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);

        note.Touch(when);

        Assert.Equal(when, note.ModifiedAt);
    }
}
