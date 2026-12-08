using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media.Animation;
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
    private const double ArrangeGap = 16;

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

        // Lístečky v koši starší než 30 dní zmizí natrvalo.
        if (Trash.Purge(_notes, DateTimeOffset.Now) > 0)
        {
            ScheduleSave();
        }
    }

    /// <summary>Vyvolá se po každém uložení – přehled se podle toho překreslí.</summary>
    public event EventHandler? Changed;

    public IReadOnlyList<Note> Notes => _notes;

    public int OpenCount => _windows.Count;

    /// <summary>Lístečky jsou dočasně schované (tlačítko „Skrýt vše“).</summary>
    public bool AreHidden { get; private set; }

    public bool IsOpen(Note note) => _windows.ContainsKey(note.Id);

    public void RestoreOpenNotes()
    {
        foreach (var note in _notes.Where(n => n.IsOpen && !n.IsDeleted).ToList())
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
        if (note.IsDeleted)
        {
            return;
        }

        if (_windows.TryGetValue(note.Id, out var existing))
        {
            if (!existing.IsVisible)
            {
                existing.Show();
            }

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
        window.Activate();
        ScheduleSave();
    }

    /// <summary>Přesune lísteček do koše (prázdný rovnou smaže).</summary>
    public void MoveToTrash(Note note)
    {
        if (_windows.TryGetValue(note.Id, out var window))
        {
            window.FlushToNote();
        }

        if (note.IsEmpty)
        {
            _notes.Remove(note);
        }
        else
        {
            note.DeletedAt = DateTimeOffset.Now;
        }

        window?.Close();
        SaveNow();
    }

    public void Restore(Note note)
    {
        note.DeletedAt = null;
        note.IsOpen = false;
        SaveNow();
    }

    public void DeleteForever(Note note)
    {
        _notes.Remove(note);
        SaveNow();
    }

    public void EmptyTrash()
    {
        _notes.RemoveAll(n => n.IsDeleted);
        SaveNow();
    }

    public void TogglePinned(Note note)
    {
        note.IsPinned = !note.IsPinned;
        if (_windows.TryGetValue(note.Id, out var window))
        {
            window.ApplyPinned();
        }

        SaveNow();
    }

    /// <summary>Schová všechny lístečky, nebo je zase ukáže.</summary>
    public void ToggleHidden()
    {
        AreHidden = !AreHidden;
        foreach (var window in _windows.Values)
        {
            if (AreHidden)
            {
                window.Hide();
            }
            else
            {
                window.Show();
            }
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Srovná otevřené lístečky do mřížky od pravého horního rohu obrazovky.</summary>
    public void Arrange()
    {
        if (AreHidden)
        {
            ToggleHidden();
        }

        var windows = _windows.Values.OrderBy(w => w.Note.CreatedAt).ToList();
        if (windows.Count == 0)
        {
            return;
        }

        var area = SystemParameters.WorkArea;
        var width = Note.DefaultWidth;
        var height = Note.DefaultHeight;
        var columns = Math.Max(1, (int)((area.Width - ArrangeGap) / (width + ArrangeGap)));
        var rows = Math.Max(1, (int)((area.Height - ArrangeGap) / (height + ArrangeGap)));

        for (var i = 0; i < windows.Count; i++)
        {
            var slot = i % (columns * rows);
            var layer = i / (columns * rows);
            var column = slot % columns;
            var row = slot / columns;

            var left = area.Right - ArrangeGap - ((column + 1) * width) - (column * ArrangeGap) - (layer * CascadeStep);
            var top = area.Top + ArrangeGap + (row * (height + ArrangeGap)) + (layer * CascadeStep);

            var window = windows[i];
            window.WindowState = WindowState.Normal;
            window.Width = width;
            window.Height = height;
            Glide(window, Window.LeftProperty, window.Left, left);
            Glide(window, Window.TopProperty, window.Top, top);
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

    /// <summary>Okno plynule dojede na nové místo. Hodnota se nastaví hned, animace jen dohrává.</summary>
    private static void Glide(Window window, DependencyProperty property, double from, double to)
    {
        if (double.IsNaN(from))
        {
            window.SetValue(property, to);
            return;
        }

        window.SetValue(property, to);
        window.BeginAnimation(property, new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(380))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
            FillBehavior = FillBehavior.Stop,
        });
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
