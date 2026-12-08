using Listecky.Core;

namespace Listecky.Core.Tests;

public sealed class TextAndCzechTests
{
    [Theory]
    [InlineData(null, 0)]
    [InlineData("", 0)]
    [InlineData("   \n ", 0)]
    [InlineData("jedno", 1)]
    [InlineData("Nákup: mléko, chleba", 3)]
    [InlineData("☐ úkol\n☑ hotovo – ok", 3)]
    [InlineData("2026 je rok", 3)]
    public void Counts_words(string? text, int expected) =>
        Assert.Equal(expected, TextStats.CountWords(text));

    [Theory]
    [InlineData(0, "0 lístečků")]
    [InlineData(1, "1 lísteček")]
    [InlineData(3, "3 lístečky")]
    [InlineData(5, "5 lístečků")]
    [InlineData(22, "22 lístečků")]
    public void Plural_of_notes(int count, string expected) =>
        Assert.Equal(expected, Czech.Notes(count));

    [Theory]
    [InlineData(1, "1 slovo")]
    [InlineData(4, "4 slova")]
    [InlineData(11, "11 slov")]
    public void Plural_of_words(int count, string expected) =>
        Assert.Equal(expected, Czech.Words(count));

    [Theory]
    [InlineData(6, "Dobré ráno")]
    [InlineData(10, "Dobré dopoledne")]
    [InlineData(15, "Dobré odpoledne")]
    [InlineData(20, "Dobrý večer")]
    [InlineData(23, "Dobrou noc")]
    [InlineData(2, "Dobrou noc")]
    public void Greeting_depends_on_time(int hour, string expected) =>
        Assert.Equal(expected, Czech.Greeting(new TimeOnly(hour, 0)));
}
