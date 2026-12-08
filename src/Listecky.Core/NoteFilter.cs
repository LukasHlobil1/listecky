using System.Globalization;

namespace Listecky.Core;

/// <summary>Co se má v přehledu zobrazit.</summary>
public sealed record NoteQuery(string? Text = null, NoteColor? Color = null, bool InTrash = false);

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

    /// <summary>
    /// Vyfiltruje lístečky podle dotazu. Běžné lístečky řadí připnuté napřed a pak
    /// od naposledy upravených, koš od naposledy smazaných.
    /// </summary>
    public static IEnumerable<Note> Apply(IEnumerable<Note> notes, NoteQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);

        var filtered = notes.Where(n =>
            n.IsDeleted == query.InTrash
            && (query.Color is null || n.Color == query.Color)
            && Matches(n, query.Text));

        return query.InTrash
            ? filtered.OrderByDescending(n => n.DeletedAt)
            : filtered.OrderByDescending(n => n.IsPinned).ThenByDescending(n => n.ModifiedAt);
    }
}
