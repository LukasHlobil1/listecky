using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Security;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Listecky.Core;

namespace Listecky;

/// <summary>Karta lístečku v přehledu.</summary>
public sealed record NoteCard(
    Note Note,
    Brush Background,
    Brush Foreground,
    Brush Accent,
    string Title,
    string Preview,
    string When,
    bool IsPinned,
    bool IsOpen,
    bool IsTrashed,
    string Progress,
    bool HasProgress,
    double ProgressWidth)
{
    private const double ProgressTrackWidth = 204;

    public bool IsActive => !IsTrashed;

    public string PinMenuText => IsPinned ? "Odepnout" : "Připnout";

    internal static NoteCard From(Note note, bool isOpen, DateTimeOffset now)
    {
        var palette = Palettes.For(note.Color);
        var checklist = note.Checklist;
        var when = note.IsDeleted
            ? $"v koši ještě {Czech.Plural(Trash.DaysLeft(note, now), "den", "dny", "dní")}"
            : RelativeTime.Format(note.ModifiedAt, now);

        return new NoteCard(
            note,
            palette.Surface,
            palette.Foreground,
            palette.Accent,
            note.Title,
            note.Preview,
            when,
            note.IsPinned,
            isOpen,
            note.IsDeleted,
            checklist.HasItems ? $"☑ {checklist}" : string.Empty,
            checklist.HasItems,
            ProgressTrackWidth * checklist.Ratio);
    }
}

/// <summary>Přehled všech lístečků: mřížka karet, hledání, filtry a koš.</summary>
public partial class MainWindow : Window
{
    private static readonly CultureInfo CzechCulture = CultureInfo.GetCultureInfo("cs-CZ");

    private readonly NoteManager _manager;
    private readonly DispatcherTimer _clock = new() { Interval = TimeSpan.FromMinutes(1) };
    private readonly TextBlock _trashLabel = new() { Text = "Koš" };
    private NoteColor? _colorFilter;
    private bool _inTrash;

    internal MainWindow(NoteManager manager)
    {
        _manager = manager;
        InitializeComponent();
        BuildFilters();

        _manager.Changed += OnNotesChanged;
        _clock.Tick += (_, _) => Refresh();
        _clock.Start();

        Root.Opacity = 0;
        Loaded += (_, _) => PlayEntrance();
        Closed += (_, _) =>
        {
            _manager.Changed -= OnNotesChanged;
            _clock.Stop();
        };
        PreviewKeyDown += OnPreviewKeyDown;

        Refresh();
    }

    // ── Vykreslení ──────────────────────────────────────────────────────

    private void Refresh(bool animate = false)
    {
        var now = DateTimeOffset.Now;
        var query = new NoteQuery(SearchBox.Text, _colorFilter, _inTrash);
        var cards = NoteFilter.Apply(_manager.Notes, query)
            .Select(n => NoteCard.From(n, _manager.IsOpen(n), now))
            .ToList();

        // Překreslení nesmí uživateli posunout seznam ani zrušit výběr.
        var scroll = FindDescendant<ScrollViewer>(NotesList);
        var offset = scroll?.VerticalOffset ?? 0;
        var selectedId = (NotesList.SelectedItem as NoteCard)?.Note.Id;

        NotesList.ItemsSource = cards;
        NotesList.SelectedItem = cards.FirstOrDefault(c => c.Note.Id == selectedId);

        if (animate)
        {
            NotesList.BeginAnimation(OpacityProperty, new DoubleAnimation(0.2, 1, TimeSpan.FromMilliseconds(220)));
        }
        else if (scroll is not null)
        {
            Dispatcher.InvokeAsync(() => scroll.ScrollToVerticalOffset(offset), DispatcherPriority.Loaded);
        }

        UpdateHeader(now);
        UpdateEmptyState(cards.Count);
    }

    private void UpdateHeader(DateTimeOffset now)
    {
        var local = now.LocalDateTime;
        Greeting.Text = $"{Czech.Greeting(TimeOnly.FromDateTime(local))}  ·  {local.ToString("dddd d. MMMM", CzechCulture)}";

        var active = _manager.Notes.Where(n => !n.IsDeleted).ToList();
        var pinned = active.Count(n => n.IsPinned);
        var openTasks = active.Sum(n => n.Checklist.Total - n.Checklist.Done);
        var trashed = _manager.Notes.Count - active.Count;

        var parts = new List<string> { Czech.Notes(active.Count) };
        if (pinned > 0)
        {
            parts.Add(Czech.Plural(pinned, "připnutý", "připnuté", "připnutých"));
        }

        if (_manager.OpenCount > 0)
        {
            parts.Add($"{_manager.OpenCount} na ploše");
        }

        if (openTasks > 0)
        {
            parts.Add(Czech.Plural(openTasks, "úkol čeká", "úkoly čekají", "úkolů čeká"));
        }

        Stats.Text = string.Join("  ·  ", parts);
        _trashLabel.Text = trashed > 0 ? $"Koš  {trashed}" : "Koš";
        EmptyTrashButton.Visibility = _inTrash && trashed > 0 ? Visibility.Visible : Visibility.Collapsed;
        SearchPlaceholder.Visibility = SearchBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;

        HideButton.Content = _manager.AreHidden ? "" : "";
        HideButton.ToolTip = _manager.AreHidden ? "Zobrazit lístečky na ploše" : "Skrýt všechny lístečky";
    }

    private void UpdateEmptyState(int count)
    {
        EmptyState.Visibility = count == 0 ? Visibility.Visible : Visibility.Collapsed;
        if (count > 0)
        {
            return;
        }

        var hasFilter = SearchBox.Text.Length > 0 || _colorFilter is not null;
        (EmptyIcon.Text, EmptyTitle.Text, EmptyText.Text) = (_inTrash, hasFilter, _manager.Notes.Count) switch
        {
            (_, true, _) => ("", "Nic nenalezeno", "Zkus jiné slovo nebo jiný filtr."),
            (true, _, _) => ("", "Koš je prázdný", "Smazané lístečky tu vydrží 30 dní, pak zmizí natrvalo."),
            (false, _, 0) => ("", "Zatím tu nic není", "Vytvoř první lísteček tlačítkem „Nový lísteček“ – nebo odkudkoli zkratkou Ctrl+Alt+N."),
            _ => ("", "Všechno je v koši", "Nový lísteček založíš tlačítkem nahoře."),
        };
    }

    private void BuildFilters()
    {
        AddChip("Vše", "Všechny lístečky", color: null, trash: false).IsChecked = true;

        foreach (var color in Palettes.All)
        {
            var palette = Palettes.For(color);
            var dot = new System.Windows.Shapes.Ellipse
            {
                Width = 12,
                Height = 12,
                Fill = palette.Accent,
                VerticalAlignment = VerticalAlignment.Center,
            };
            AddChip(dot, palette.Name, color, trash: false);
        }

        Filters.Children.Add(new Border
        {
            Width = 1,
            Height = 18,
            Margin = new Thickness(4, 0, 10, 0),
            Background = (Brush)FindResource("ActiveBrush"),
        });

        var trashContent = new StackPanel { Orientation = Orientation.Horizontal };
        trashContent.Children.Add(new TextBlock
        {
            Text = "",
            FontFamily = (FontFamily)FindResource("IconFont"),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 6, 0),
        });
        trashContent.Children.Add(_trashLabel);
        AddChip(trashContent, "Smazané lístečky", color: null, trash: true);
    }

    private RadioButton AddChip(object content, string tooltip, NoteColor? color, bool trash)
    {
        var chip = new RadioButton
        {
            Style = (Style)FindResource("FilterChip"),
            Content = content,
            GroupName = "Filter",
            ToolTip = tooltip,
        };
        chip.Checked += (_, _) =>
        {
            _colorFilter = color;
            _inTrash = trash;
            Refresh(animate: true);
        };
        Filters.Children.Add(chip);
        return chip;
    }

    private void PlayEntrance()
    {
        Root.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(260)));
        RootShift.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(14, 0, TimeSpan.FromMilliseconds(360))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        });
    }

    private static T? FindDescendant<T>(DependencyObject root)
        where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match)
            {
                return match;
            }

            if (FindDescendant<T>(child) is { } nested)
            {
                return nested;
            }
        }

        return null;
    }

    private void OnNotesChanged(object? sender, EventArgs e) => Refresh();

    // ── Akce ────────────────────────────────────────────────────────────

    private static NoteCard? CardOf(object sender) => (sender as FrameworkElement)?.DataContext as NoteCard;

    private NoteCard? Selected => NotesList.SelectedItem as NoteCard;

    private void Open(NoteCard? card)
    {
        if (card is { IsActive: true })
        {
            _manager.Show(card.Note);
        }
    }

    private void MoveToTrash(NoteCard? card)
    {
        if (card is { IsActive: true })
        {
            _manager.MoveToTrash(card.Note);
        }
    }

    private void DeleteForever(NoteCard? card)
    {
        if (card is not { IsTrashed: true })
        {
            return;
        }

        if (Confirm($"Smazat lísteček „{card.Title}“ natrvalo? Tohle už nepůjde vrátit."))
        {
            _manager.DeleteForever(card.Note);
        }
    }

    private bool Confirm(string question) =>
        MessageBox.Show(this, question, "Lístečky", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No)
            == MessageBoxResult.Yes;

    private void OnPreviewKeyDown(object? sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.N)
        {
            _manager.Create();
        }
        else if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.F)
        {
            SearchBox.Focus();
            SearchBox.SelectAll();
        }
        else if (e.Key == Key.Escape && SearchBox.Text.Length > 0)
        {
            SearchBox.Clear();
        }
        else
        {
            return;
        }

        e.Handled = true;
    }

    private void NotesList_KeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Enter:
                Open(Selected);
                break;
            case Key.Delete when _inTrash:
                DeleteForever(Selected);
                break;
            case Key.Delete:
                MoveToTrash(Selected);
                break;
            default:
                return;
        }

        e.Handled = true;
    }

    private void NotesList_MouseDoubleClick(object sender, MouseButtonEventArgs e) => Open(Selected);

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => Refresh();

    private void New_Click(object sender, RoutedEventArgs e) => _manager.Create();

    private void Hide_Click(object sender, RoutedEventArgs e) => _manager.ToggleHidden();

    private void Arrange_Click(object sender, RoutedEventArgs e) => _manager.Arrange();

    private void More_Click(object sender, RoutedEventArgs e)
    {
        AutostartItem.IsChecked = Autostart.IsEnabled;
        MoreMenu.PlacementTarget = MoreButton;
        MoreMenu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
        MoreMenu.IsOpen = true;
    }

    private void Autostart_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Autostart.Set(AutostartItem.IsChecked);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or SecurityException or IOException)
        {
            AutostartItem.IsChecked = Autostart.IsEnabled;
            MessageBox.Show(this, $"Nastavení se nepodařilo uložit: {ex.Message}", "Lístečky", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void OpenDataFolder_Click(object sender, RoutedEventArgs e)
    {
        var folder = Path.GetDirectoryName(NoteStore.DefaultFilePath)!;
        Directory.CreateDirectory(folder);
        Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true })?.Dispose();
    }

    private void Exit_Click(object sender, RoutedEventArgs e) => App.Current.ExitApp();

    private void EmptyTrash_Click(object sender, RoutedEventArgs e)
    {
        if (Confirm("Vysypat koš? Všechny lístečky v něm zmizí natrvalo."))
        {
            _manager.EmptyTrash();
        }
    }

    private void OpenMenu_Click(object sender, RoutedEventArgs e) => Open(CardOf(sender));

    private void PinMenu_Click(object sender, RoutedEventArgs e)
    {
        if (CardOf(sender) is { } card)
        {
            _manager.TogglePinned(card.Note);
        }
    }

    private void TrashMenu_Click(object sender, RoutedEventArgs e) => MoveToTrash(CardOf(sender));

    private void RestoreMenu_Click(object sender, RoutedEventArgs e)
    {
        if (CardOf(sender) is { } card)
        {
            _manager.Restore(card.Note);
        }
    }

    private void DeleteForeverMenu_Click(object sender, RoutedEventArgs e) => DeleteForever(CardOf(sender));
}
