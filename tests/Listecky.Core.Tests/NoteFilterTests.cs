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
    public void Matches_ignoring_case_and_diacritics(string query) =>
        Assert.True(NoteFilter.Matches(Shopping, query));

    [Theory]
    [InlineData("rohlík")]
    [InlineData("mléko rohlík")]
    public void All_terms_must_match(string query) =>
        Assert.False(NoteFilter.Matches(Shopping, query));

    [Fact]
    public void Apply_orders_by_most_recently_modified()
    {
        var older = new Note { PlainText = "a" };
        older.Touch(DateTimeOffset.Now.AddDays(-1));
        var newer = new Note { PlainText = "b" };

        var result = NoteFilter.Apply([older, newer], null).ToList();

        Assert.Equal(new[] { newer, older }, result);
    }
}
