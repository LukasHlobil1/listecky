using Listecky.Core;

namespace Listecky.Core.Tests;

public sealed class NoteFilterTests
{
    private static readonly Note Shopping = new() { PlainText = "Nákup\nŽluté papriky a mléko" };

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Empty_query_matches_everything(string? query) =>
        Assert.True(NoteFilter.Matches(Shopping, query));

    [Theory]
    [InlineData("nákup")]
    [InlineData("NAKUP")]
    [InlineData("zlute")]
    [InlineData("mleko papriky")]
    [InlineData("ŽLUTÉ")]
    [InlineData("zlUTE")]
    public void Matches_ignoring_case_and_diacritics(string query) =>
        Assert.True(NoteFilter.Matches(Shopping, query));

    [Theory]
    [InlineData("rohlík")]
    [InlineData("mléko rohlík")]
    public void All_terms_must_match(string query) =>
        Assert.False(NoteFilter.Matches(Shopping, query));

    [Fact]
    public void Apply_puts_pinned_first_then_most_recently_modified()
    {
        var older = new Note { PlainText = "a" };
        older.Touch(DateTimeOffset.Now.AddDays(-1));
        var newer = new Note { PlainText = "b" };
        var pinnedOld = new Note { PlainText = "c", IsPinned = true };
        pinnedOld.Touch(DateTimeOffset.Now.AddDays(-5));

        var result = NoteFilter.Apply([older, newer, pinnedOld], new NoteQuery()).ToList();

        Assert.Equal(new[] { pinnedOld, newer, older }, result);
    }

    [Fact]
    public void Apply_separates_trash_from_active_notes()
    {
        var active = new Note { PlainText = "a" };
        var trashed = new Note { PlainText = "b", DeletedAt = DateTimeOffset.Now };

        Assert.Equal(new[] { active }, NoteFilter.Apply([active, trashed], new NoteQuery()));
        Assert.Equal(new[] { trashed }, NoteFilter.Apply([active, trashed], new NoteQuery(InTrash: true)));
    }

    [Fact]
    public void Apply_filters_by_color_and_text()
    {
        var yellowShop = new Note { PlainText = "nákup", Color = NoteColor.Yellow };
        var blueShop = new Note { PlainText = "nákup", Color = NoteColor.Blue };
        var blueWork = new Note { PlainText = "práce", Color = NoteColor.Blue };

        var result = NoteFilter.Apply([yellowShop, blueShop, blueWork], new NoteQuery("nakup", NoteColor.Blue));

        Assert.Equal(new[] { blueShop }, result);
    }
}
