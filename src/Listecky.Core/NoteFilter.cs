using System.Globalization;

namespace Listecky.Core;

/// <summary>Hledání v lístečcích – nezáleží na velikosti písmen ani na diakritice.</summary>
public static class NoteFilter
{
    private static readonly CompareInfo Compare = CultureInfo.GetCultureInfo("cs-CZ").CompareInfo;
    private const CompareOptions Options = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;

    public static bool Matches(Note note, string? query)
    {
        ArgumentNullException.ThrowIfNull(note);

        if (string.IsNullOrWhiteSpace(query))
        {
            return true;
        }

        return query
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .All(term => Compare.IndexOf(note.PlainText, term, Options) >= 0);
    }

    /// <summary>Vyfiltruje a seřadí lístečky od naposledy upravených.</summary>
    public static IEnumerable<Note> Apply(IEnumerable<Note> notes, string? query) =>
        notes.Where(n => Matches(n, query)).OrderByDescending(n => n.ModifiedAt);
}
