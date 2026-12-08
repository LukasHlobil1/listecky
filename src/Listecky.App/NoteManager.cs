using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using Listecky.Core;

namespace Listecky;

/// <summary>
/// Drží seznam lístečků a jejich otevřená okna. Změny ukládá s krátkým zpožděním,
/// aby se při psaní nezapisovalo na disk po každém písmenku.
/// </summary>
internal sealed class NoteManager
{
    private static readonly TimeSpan SaveDelay = TimeSpan.FromMilliseconds(600);
    private const double CascadeStep = 28;

    private readonly NoteStore _store;
    private readonly List<Note> _notes;
    private readonly Dictionary<Guid, NoteWindow> _windows = [];
    private readonly DispatcherTimer _saveTimer;
    private bool _shuttingDown;

    public NoteManager(NoteStore store)
    {
        _store = store;
        _notes = [.. store.Load()];
        _saveTimer = new DispatcherTimer { Interval = SaveDelay };
        _saveTimer.Tick += (_, _) => SaveNow();
    }

    /// <summary>Vyvolá se po každém uložení – přehled se podle toho překreslí.</summary>
    public event EventHandler? Changed;

    public IReadOnlyList<Note> Notes => _notes;

    public int OpenCount => _windows.Count;

    public void RestoreOpenNotes()
    {
        foreach (var note in _notes.Where(n => n.IsOpen).ToList())
        {
            Show(note);
        }
    }

    public Note Create(NoteColor color = NoteColor.Yellow, Window? near = null)
    {
        var note = new Note { Color = color };

        if (near is not null)
        {
            note.Left = near.Left + CascadeStep;
            note.Top = near.Top + CascadeStep;
        }
        else
        {
            var area = SystemParameters.WorkArea;
            var offset = _windows.Count % 8 * CascadeStep;
            note.Left = area.Right - Note.DefaultWidth - 80 - offset;
            note.Top = area.Top + 80 + offset;
        }

        _notes.Add(note);
        Show(note);
        ScheduleSave();
        return note;
    }

    public void Show(Note note)
    {
        if (_windows.TryGetValue(note.Id, out var existing))
        {
            if (existing.WindowState == WindowState.Minimized)
            {
                existing.WindowState = WindowState.Normal;
            }

            existing.Activate();
            return;
        }

        note.IsOpen = true;
        var window = new NoteWindow(this, note);
        _windows[note.Id] = window;
        window.Closed += (_, _) => OnWindowClosed(note, window);
        window.Show();
        ScheduleSave();
    }

    public void Delete(Note note)
    {
        _notes.Remove(note);
        if (_windows.TryGetValue(note.Id, out var window))
        {
            window.Close();
        }

        ScheduleSave();
    }

    public void ScheduleSave()
    {
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    public void SaveNow()
    {
        _saveTimer.Stop();

        foreach (var window in _windows.Values)
        {
            window.FlushToNote();
        }

        try
        {
            _store.Save(_notes);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Nejčastěji soubor na chvíli zamkne antivir nebo synchronizace. Zkusíme to znovu.
            Trace.TraceWarning($"Uložení lístečků selhalo: {ex.Message}");
            if (!_shuttingDown)
            {
                ScheduleSave();
            }

            return;
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Volá se při odhlášení nebo ukončení aplikace: okna zavřená od teď
    /// zůstanou označená jako otevřená, aby se příště zase objevila.
    /// </summary>
    public void BeginShutdown()
    {
        _shuttingDown = true;
        SaveNow();
    }

    private void OnWindowClosed(Note note, NoteWindow window)
    {
        window.FlushToNote();
        _windows.Remove(note.Id);

        if (_shuttingDown)
        {
            return;
        }

        note.IsOpen = false;

        // Zavřený prázdný lísteček nemá smysl držet.
        if (note.IsEmpty)
        {
            _notes.Remove(note);
        }

        ScheduleSave();
    }
}
