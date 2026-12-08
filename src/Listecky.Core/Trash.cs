namespace Listecky.Core;

/// <summary>Koš: smazané lístečky se po <see cref="Retention"/> odstraní natrvalo.</summary>
public static class Trash
{
    public static readonly TimeSpan Retention = TimeSpan.FromDays(30);

    /// <summary>Odstraní z koše lístečky starší než <see cref="Retention"/>. Vrací jejich počet.</summary>
    public static int Purge(List<Note> notes, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(notes);
        return notes.RemoveAll(n => n.DeletedAt is { } deleted && now - deleted > Retention);
    }

    /// <summary>Kolik dní zbývá do trvalého smazání.</summary>
    public static int DaysLeft(Note note, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(note);
        if (note.DeletedAt is not { } deleted)
        {
            return 0;
        }

        var left = deleted + Retention - now;
        return Math.Max(0, (int)Math.Ceiling(left.TotalDays));
    }
}
