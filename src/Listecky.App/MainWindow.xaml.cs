using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Listecky.Core;

namespace Listecky;

/// <summary>Karta lístečku v přehledu.</summary>
public sealed record NoteCard(Note Note, Brush Background, Brush Foreground, Brush Accent, string Title, string Preview, string When)
{
    internal static NoteCard From(Note note, DateTimeOffset now)
    {
        var palette = Palettes.For(note.Color);
        return new NoteCard(
            note,
            palette.Header,
            palette.Foreground,
            palette.Accent,
            note.Title,
            note.Preview,
            RelativeTime.Format(note.ModifiedAt, now));
    }
}

/// <summary>Přehled všech lístečků s hledáním.</summary>
public partial class MainWindow : Window
{
    private readonly NoteManager _manager;
    private readonly DispatcherTimer _clock = new() { Interval = TimeSpan.FromMinutes(1) };

    internal MainWindow(NoteManager manager)
    {
        _manager = manager;
        InitializeComponent();

        _manager.Changed += OnNotesChanged;
        _clock.Tick += (_, _) => Refresh();
        _clock.Start();

        Closed += (_, _) =>
        {
            _manager.Changed -= OnNotesChanged;
            _clock.Stop();
        };
        PreviewKeyDown += OnPreviewKeyDown;

        Refresh();
    }

    private void Refresh()
    {
        var selectedId = (NotesList.SelectedItem as NoteCard)?.Note.Id;
        var now = DateTimeOffset.Now;
        var cards = NoteFilter.Apply(_manager.Notes, SearchBox.Text)
            .Select(n => NoteCard.From(n, now))
            .ToList();

        NotesList.ItemsSource = cards;
        NotesList.SelectedItem = cards.FirstOrDefault(c => c.Note.Id == selectedId);

        SearchPlaceholder.Visibility = SearchBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        EmptyState.Visibility = cards.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        EmptyText.Text = _manager.Notes.Count == 0
            ? "Zatím žádné lístečky.\nVytvoř první tlačítkem „Nový“."
            : "Nic takového tu není.";
    }

    private void OnNotesChanged(object? sender, EventArgs e) => Refresh();

    private void Open(NoteCard? card)
    {
        if (card is not null)
        {
            _manager.Show(card.Note);
        }
    }

    private void Delete(NoteCard? card)
    {
        if (card is null)
        {
            return;
        }

        var answer = MessageBox.Show(
            this,
            $"Smazat lísteček „{card.Title}“?",
            "Lístečky",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question,
            MessageBoxResult.No);

        if (answer == MessageBoxResult.Yes)
        {
            _manager.Delete(card.Note);
            _manager.SaveNow();
        }
    }

    private void OnPreviewKeyDown(object? sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.N)
        {
            _manager.Create();
            e.Handled = true;
        }
        else if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.F)
        {
            SearchBox.Focus();
            SearchBox.SelectAll();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape && SearchBox.Text.Length > 0)
        {
            SearchBox.Clear();
            e.Handled = true;
        }
    }

    private void New_Click(object sender, RoutedEventArgs e) => _manager.Create();

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => Refresh();

    private void NotesList_MouseDoubleClick(object sender, MouseButtonEventArgs e) =>
        Open(NotesList.SelectedItem as NoteCard);

    private void NotesList_KeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Enter:
                Open(NotesList.SelectedItem as NoteCard);
                e.Handled = true;
                break;
            case Key.Delete:
                Delete(NotesList.SelectedItem as NoteCard);
                e.Handled = true;
                break;
        }
    }

    private void OpenMenu_Click(object sender, RoutedEventArgs e) =>
        Open((sender as FrameworkElement)?.DataContext as NoteCard);

    private void DeleteMenu_Click(object sender, RoutedEventArgs e) =>
        Delete((sender as FrameworkElement)?.DataContext as NoteCard);
}
