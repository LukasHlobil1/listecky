using Listecky.Core;

namespace Listecky.Core.Tests;

public sealed class TrashTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 12, 0, 0, TimeSpan.FromHours(1));

    [Fact]
    public void Purge_removes_only_expired_trash()
    {
        var active = new Note();
        var fresh = new Note { DeletedAt = Now.AddDays(-2) };
        var expired = new Note { DeletedAt = Now.AddDays(-31) };
        var notes = new List<Note> { active, fresh, expired };

        var removed = Trash.Purge(notes, Now);

        Assert.Equal(1, removed);
        Assert.Equal(new[] { active, fresh }, notes);
    }

    [Fact]
    public void Days_left_counts_down_from_retention()
    {
        Assert.Equal(28, Trash.DaysLeft(new Note { DeletedAt = Now.AddDays(-2) }, Now));
        Assert.Equal(0, Trash.DaysLeft(new Note { DeletedAt = Now.AddDays(-40) }, Now));
        Assert.Equal(0, Trash.DaysLeft(new Note(), Now));
    }

    [Fact]
    public void Font_scale_is_clamped()
    {
        var note = new Note();

        note.SetFontScale(5);
        Assert.Equal(Note.MaxFontScale, note.FontScale);

        note.SetFontScale(0.1);
        Assert.Equal(Note.MinFontScale, note.FontScale);
    }
}
