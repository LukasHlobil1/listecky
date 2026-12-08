using Listecky.Core;

namespace Listecky.Core.Tests;

public sealed class ChecklistProgressTests
{
    [Fact]
    public void Counts_done_and_total_items()
    {
        var progress = ChecklistProgress.Of("Nákup\n☑ mléko\n  ☐ chleba\n☑ máslo\npoznámka");

        Assert.Equal(new ChecklistProgress(2, 3), progress);
        Assert.True(progress.HasItems);
        Assert.False(progress.IsComplete);
        Assert.Equal("2/3", progress.ToString());
    }

    [Fact]
    public void Text_without_items_has_no_progress()
    {
        var progress = ChecklistProgress.Of("jen text");

        Assert.False(progress.HasItems);
        Assert.Equal(0.0, progress.Ratio);
    }

    [Fact]
    public void All_done_is_complete()
    {
        Assert.True(ChecklistProgress.Of("☑ a\n☑ b").IsComplete);
    }

    [Theory]
    [InlineData("☐ úkol", true)]
    [InlineData("  ☑ hotovo", true)]
    [InlineData("text ☐", false)]
    [InlineData("", false)]
    public void Recognizes_item_lines(string line, bool expected) =>
        Assert.Equal(expected, ChecklistProgress.IsItem(line));
}
