using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using Listecky.Core;

namespace Listecky;

/// <summary>Plovoucí okno jednoho lístečku.</summary>
public partial class NoteWindow : Window
{
    private const string CheckGlyph = "";
    private const string PinGlyph = "";
    private const string UnpinGlyph = "";

    private readonly NoteManager _manager;
    private bool _loading;
    private bool _dirty;

    internal NoteWindow(NoteManager manager, Note note)
    {
        _manager = manager;
        Note = note;

        InitializeComponent();
        Editor.Document.PagePadding = new Thickness(0);

        _loading = true;
        LoadContent();
        _loading = false;

        Title = note.IsEmpty ? "Lísteček" : note.Title;
        BuildSwatches();
        ApplyBounds();
        ApplyPalette();
        ApplyPinned();

        SourceInitialized += (_, _) => NativeMethods.StyleNoteWindow(this, Palettes.For(Note.Color).AccentColor);
        Loaded += (_, _) =>
        {
            if (Note.IsEmpty)
            {
                Editor.Focus();
            }
        };
        LocationChanged += (_, _) => RememberBounds();
        SizeChanged += (_, _) => RememberBounds();
        Activated += (_, _) => Toolbar.Visibility = Visibility.Visible;
        Deactivated += (_, _) =>
        {
            Toolbar.Visibility = Visibility.Collapsed;
            MenuPanel.Visibility = Visibility.Collapsed;
        };
        PreviewKeyDown += OnPreviewKeyDown;
    }

    public Note Note { get; }

    /// <summary>Přepíše obsah editoru do modelu (volá se těsně před uložením).</summary>
    internal void FlushToNote()
    {
        if (!_dirty)
        {
            return;
        }

        var range = new TextRange(Editor.Document.ContentStart, Editor.Document.ContentEnd);
        using (var stream = new MemoryStream())
        {
            range.Save(stream, DataFormats.Xaml);
            Note.Content = Encoding.UTF8.GetString(stream.ToArray());
        }

        Note.PlainText = range.Text.Replace("\r\n", "\n", StringComparison.Ordinal).Trim();
        Note.Touch();
        Title = Note.IsEmpty ? "Lísteček" : Note.Title;
        _dirty = false;
    }

    private void LoadContent()
    {
        var document = Editor.Document;
        document.Blocks.Clear();

        if (!string.IsNullOrEmpty(Note.Content))
        {
            try
            {
                var range = new TextRange(document.ContentStart, document.ContentEnd);
                using var stream = new MemoryStream(Encoding.UTF8.GetBytes(Note.Content));
                range.Load(stream, DataFormats.Xaml);
                return;
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.Windows.Markup.XamlParseException)
            {
                // Formátování je poškozené – zobrazíme aspoň čistý text.
                document.Blocks.Clear();
            }
        }

        document.Blocks.Add(new Paragraph(new Run(Note.PlainText)));
    }

    private void ApplyBounds()
    {
        Width = Math.Max(MinWidth, Note.Width);
        Height = Math.Max(MinHeight, Note.Height);

        if (Note.Left is double left && Note.Top is double top && IsOnScreen(left, top))
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = left;
            Top = top;
        }
        else
        {
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }
    }

    /// <summary>Hlídá, aby se lísteček po odpojení monitoru neobjevil mimo obrazovku.</summary>
    private static bool IsOnScreen(double left, double top)
    {
        const double margin = 60;
        var screenLeft = SystemParameters.VirtualScreenLeft;
        var screenTop = SystemParameters.VirtualScreenTop;

        return left > screenLeft - margin
            && left < screenLeft + SystemParameters.VirtualScreenWidth - margin
            && top >= screenTop - 10
            && top < screenTop + SystemParameters.VirtualScreenHeight - margin;
    }

    private void RememberBounds()
    {
        if (!IsLoaded || WindowState != WindowState.Normal || double.IsNaN(Left) || double.IsNaN(Top))
        {
            return;
        }

        Note.Left = Left;
        Note.Top = Top;
        Note.Width = ActualWidth;
        Note.Height = ActualHeight;
        _manager.ScheduleSave();
    }

    private void BuildSwatches()
    {
        foreach (var color in Palettes.All)
        {
            var palette = Palettes.For(color);
            var swatch = new Button
            {
                Style = (Style)FindResource("NoteSwatch"),
                Background = palette.Header,
                BorderBrush = palette.Accent,
                Foreground = palette.Foreground,
                ToolTip = palette.Name,
                Tag = color,
            };
            swatch.Click += (_, _) => SetColor(color);
            Swatches.Children.Add(swatch);
        }
    }

    private void SetColor(NoteColor color)
    {
        Note.Color = color;
        Note.Touch();
        ApplyPalette();
        _manager.ScheduleSave();
    }

    private void ApplyPalette()
    {
        var palette = Palettes.For(Note.Color);

        Background = palette.Background;
        Foreground = palette.Foreground;
        Header.Background = palette.Header;
        MenuPanel.Background = palette.Header;
        Editor.Foreground = palette.Foreground;
        Editor.CaretBrush = palette.Foreground;
        Editor.SelectionBrush = palette.Accent;

        // Uložený i vložený text si nese vlastní barvu písma; sjednotíme ji s lístečkem,
        // jinak by po přepnutí na tmavou barvu zůstal černý text na tmavém pozadí.
        var wasLoading = _loading;
        _loading = true;
        new TextRange(Editor.Document.ContentStart, Editor.Document.ContentEnd)
            .ApplyPropertyValue(TextElement.ForegroundProperty, palette.Foreground);
        _loading = wasLoading;

        foreach (var swatch in Swatches.Children.OfType<Button>())
        {
            swatch.Content = swatch.Tag is NoteColor c && c == Note.Color ? CheckGlyph : null;
        }

        NativeMethods.StyleNoteWindow(this, palette.AccentColor);
    }

    private void ApplyPinned()
    {
        Topmost = Note.IsPinned;
        PinButton.Content = Note.IsPinned ? UnpinGlyph : PinGlyph;
        PinButton.ToolTip = Note.IsPinned ? "Odepnout" : "Připnout navrch";
        PinButton.Background = Note.IsPinned ? (Brush)FindResource("ActiveBrush") : Brushes.Transparent;
    }

    private void ToggleStrikethrough()
    {
        var selection = Editor.Selection;
        var current = selection.GetPropertyValue(Inline.TextDecorationsProperty) as TextDecorationCollection;
        var isStruck = current?.Any(d => d.Location == TextDecorationLocation.Strikethrough) == true;

        selection.ApplyPropertyValue(
            Inline.TextDecorationsProperty,
            isStruck ? new TextDecorationCollection() : TextDecorations.Strikethrough);
        Editor.Focus();
    }

    private void ConfirmDelete()
    {
        FlushToNote();

        if (!Note.IsEmpty)
        {
            var answer = MessageBox.Show(
                this,
                "Opravdu smazat tento lísteček?",
                "Lístečky",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question,
                MessageBoxResult.No);

            if (answer != MessageBoxResult.Yes)
            {
                return;
            }
        }

        _manager.Delete(Note);
    }

    private void OnPreviewKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && MenuPanel.Visibility == Visibility.Visible)
        {
            MenuPanel.Visibility = Visibility.Collapsed;
            e.Handled = true;
            return;
        }

        if (Keyboard.Modifiers != ModifierKeys.Control)
        {
            return;
        }

        switch (e.Key)
        {
            case Key.N:
                _manager.Create(Note.Color, this);
                break;
            case Key.W:
                Close();
                break;
            case Key.D:
                ConfirmDelete();
                break;
            case Key.T:
                ToggleStrikethrough();
                break;
            default:
                return;
        }

        e.Handled = true;
    }

    private void Editor_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_loading)
        {
            return;
        }

        _dirty = true;
        _manager.ScheduleSave();
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private void New_Click(object sender, RoutedEventArgs e) => _manager.Create(Note.Color, this);

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void Menu_Click(object sender, RoutedEventArgs e) =>
        MenuPanel.Visibility = MenuPanel.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;

    private void Pin_Click(object sender, RoutedEventArgs e)
    {
        Note.IsPinned = !Note.IsPinned;
        ApplyPinned();
        _manager.ScheduleSave();
    }

    private void Strikethrough_Click(object sender, RoutedEventArgs e) => ToggleStrikethrough();

    private void ShowAll_Click(object sender, RoutedEventArgs e)
    {
        MenuPanel.Visibility = Visibility.Collapsed;
        App.Current.ShowHub();
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        MenuPanel.Visibility = Visibility.Collapsed;
        ConfirmDelete();
    }
}
