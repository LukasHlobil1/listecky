using System.Globalization;
using System.Text;

namespace Listecky.Core;

/// <summary>Co se má v přehledu zobrazit.</summary>
public sealed record NoteQuery(string? Text = null, NoteColor? Color = null, bool InTrash = false);

/// <summary>Hledání v lístečcích – nezáleží na velikosti písmen ani na diakritice.</summary>
public static class NoteFilter
{
    public static bool Matches(Note note, string? query)
    {
        ArgumentNullException.ThrowIfNull(note);

        if (string.IsNullOrWhiteSpace(query))
        {
            return true;
        }

        var text = Fold(note.PlainText);
        return query
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .All(term => text.Contains(Fold(term), StringComparison.Ordinal));
    }

    /// <summary>
    /// Odstraní diakritiku a převede na malá písmena („Žluté“ → „zlute“).
    /// Porovnání přes CompareOptions.IgnoreNonSpace nestačí: v české kolaci jsou
    /// č, ř, š, ž samostatná písmena, takže by „zlute“ nenašlo „Žluté“.
    /// </summary>
    internal static string Fold(string text)
    {
        var decomposed = text.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var ch in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(char.ToLowerInvariant(ch));
            }
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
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
