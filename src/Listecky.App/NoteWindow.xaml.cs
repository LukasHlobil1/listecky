using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Listecky.Core;

namespace Listecky;

/// <summary>Plovoucí okno jednoho lístečku.</summary>
public partial class NoteWindow : Window
{
    private const string CheckGlyph = "";
    private const string PinGlyph = "";
    private const string UnpinGlyph = "";
    private const double BaseFontSize = 15;
    private const double ZoomStep = 0.1;

    private static readonly CultureInfo CzechCulture = CultureInfo.GetCultureInfo("cs-CZ");

    private readonly NoteManager _manager;
    private readonly DispatcherTimer _statusTimer = new() { Interval = TimeSpan.FromSeconds(1.5) };
    private bool _loading;
    private bool _dirty;

    internal NoteWindow(NoteManager manager, Note note)
    {
        _manager = manager;
        Note = note;

        InitializeComponent();
        Editor.Document.PagePadding = new Thickness(0);
        DataObject.AddPastingHandler(Editor, OnPasting);

        _loading = true;
        LoadContent();
        _loading = false;

        Title = note.IsEmpty ? "Lísteček" : note.Title;
        BuildSwatches();
        ApplyBounds();
        ApplyPalette();
        ApplyTypography();
        ApplyPinned();
        UpdateStatus();

        Root.Opacity = 0;
        _statusTimer.Tick += (_, _) =>
        {
            _statusTimer.Stop();
            UpdateStatus();
        };

        SourceInitialized += (_, _) => NativeMethods.StyleNoteWindow(this, Palettes.For(Note.Color).AccentColor);
        Loaded += (_, _) => PlayEntrance();
        LocationChanged += (_, _) => RememberBounds();
        SizeChanged += (_, _) => RememberBounds();
        Activated += (_, _) => UpdateChrome();
        Deactivated += (_, _) =>
        {
            HideMenu();
            UpdateChrome();
        };
        MouseEnter += (_, _) => UpdateChrome();
        MouseLeave += (_, _) => UpdateChrome();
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
        UpdateStatus();
    }

    internal void ApplyPinned()
    {
        var palette = Palettes.For(Note.Color);
        Topmost = Note.IsPinned;
        PinButton.Content = Note.IsPinned ? UnpinGlyph : PinGlyph;
        PinButton.ToolTip = Note.IsPinned ? "Odepnout" : "Připnout navrch";
        PinButton.Background = Note.IsPinned ? (Brush)FindResource("ActiveBrush") : Brushes.Transparent;
        Grip.Background = Note.IsPinned ? palette.Accent : (Brush)FindResource("ActiveBrush");
    }

    // ── Obsah ────────────────────────────────────────────────────────────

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

    /// <summary>Vkládá se jen čistý text – cizí písma a barvy z webu do lístečku nepatří.</summary>
    private static void OnPasting(object sender, DataObjectPastingEventArgs e)
    {
        var data = e.DataObject;
        if (!data.GetDataPresent(DataFormats.Xaml) && data.GetDataPresent(DataFormats.UnicodeText))
        {
            e.FormatToApply = DataFormats.UnicodeText;
        }
    }

    private void UpdateStatus()
    {
        var text = Czech.Words(Note.WordCount);
        var checklist = Note.Checklist;
        if (checklist.HasItems)
        {
            text += $"  ·  ☑ {checklist}";
        }

        WordCount.Text = text;
    }

    private void ShowStatus(string text)
    {
        WordCount.Text = text;
        _statusTimer.Stop();
        _statusTimer.Start();
    }

    // ── Vzhled ──────────────────────────────────────────────────────────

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
        ApplyPinned();
        _manager.ScheduleSave();
    }

    private void ApplyPalette()
    {
        var palette = Palettes.For(Note.Color);

        Background = palette.Surface;
        Foreground = palette.Foreground;
        MenuPanel.Background = palette.Background;
        FoldCorner.Fill = palette.Header;
        HighlightSample.Background = palette.Highlight;
        Editor.Foreground = palette.Foreground;
        Editor.CaretBrush = palette.Foreground;
        Editor.SelectionBrush = palette.Accent;

        // Uložený text si nese vlastní barvu písma; sjednotíme ji s lístečkem,
        // jinak by po přepnutí na tmavou barvu zůstal černý text na tmavém pozadí.
        WithoutDirtying(() => WholeDocument().ApplyPropertyValue(TextElement.ForegroundProperty, palette.Foreground));

        foreach (var swatch in Swatches.Children.OfType<Button>())
        {
            swatch.Content = swatch.Tag is NoteColor c && c == Note.Color ? CheckGlyph : null;
        }

        NativeMethods.StyleNoteWindow(this, palette.AccentColor);
    }

    private void ApplyTypography()
    {
        var size = BaseFontSize * Note.FontScale;
        Editor.FontSize = size;
        WithoutDirtying(() => WholeDocument().ApplyPropertyValue(TextElement.FontSizeProperty, size));
    }

    private void Zoom(double delta)
    {
        Note.SetFontScale(delta == 0 ? 1 : Note.FontScale + delta);
        ApplyTypography();
        ShowStatus(Note.FontScale.ToString("P0", CzechCulture));
        _manager.ScheduleSave();
    }

    private TextRange WholeDocument() => new(Editor.Document.ContentStart, Editor.Document.ContentEnd);

    private void WithoutDirtying(Action action)
    {
        var wasLoading = _loading;
        _loading = true;
        try
        {
            action();
        }
        finally
        {
            _loading = wasLoading;
        }
    }

    // ── Animace ─────────────────────────────────────────────────────────

    private void PlayEntrance()
    {
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        Root.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220)));
        RootShift.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(10, 0, TimeSpan.FromMilliseconds(280)) { EasingFunction = ease });

        if (Note.IsEmpty)
        {
            Editor.Focus();
        }

        UpdateChrome();
    }

    /// <summary>Ovládání ukážeme jen tehdy, když s lístečkem uživatel pracuje.</summary>
    private void UpdateChrome()
    {
        var show = IsActive || IsMouseOver || MenuPanel.IsVisible;
        Fade(HeaderControls, show ? 1 : 0);
        Fade(Footer, show ? 1 : 0);
        Fade(Grip, show ? 0 : 1);
    }

    private static void Fade(UIElement element, double to) =>
        element.BeginAnimation(OpacityProperty, new DoubleAnimation(to, TimeSpan.FromMilliseconds(160))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut },
        });

    private void ShowMenu()
    {
        MenuPanel.Visibility = Visibility.Visible;
        MenuPanel.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(140)));
        MenuShift.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(-8, 0, TimeSpan.FromMilliseconds(200))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        });
    }

    private void HideMenu() => MenuPanel.Visibility = Visibility.Collapsed;

    // ── Formátování ─────────────────────────────────────────────────────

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

    private void ToggleHighlight()
    {
        var selection = Editor.Selection;
        if (selection.IsEmpty)
        {
            ShowStatus("Nejdřív označ text");
            return;
        }

        var isHighlighted = selection.GetPropertyValue(TextElement.BackgroundProperty) is SolidColorBrush { Color.A: > 0 };
        selection.ApplyPropertyValue(
            TextElement.BackgroundProperty,
            isHighlighted ? Brushes.Transparent : Palettes.For(Note.Color).Highlight);
        Editor.Focus();
    }

    // ── Zaškrtávací seznam ──────────────────────────────────────────────

    /// <summary>Přidá nebo odebere ☐ u všech označených odstavců.</summary>
    private void ToggleChecklist()
    {
        var paragraphs = SelectedParagraphs();
        if (paragraphs.Count == 0)
        {
            return;
        }

        var allItems = paragraphs.All(p => MarkerOf(p) is not null);
        foreach (var paragraph in paragraphs)
        {
            if (allItems)
            {
                RemoveMarker(paragraph);
            }
            else if (MarkerOf(paragraph) is null)
            {
                AddMarker(paragraph);
            }
        }

        Editor.Focus();
    }

    /// <summary>Enter na úkolu založí další úkol; Enter na prázdném úkolu seznam ukončí.</summary>
    private bool ContinueChecklist()
    {
        var paragraph = Editor.CaretPosition.Paragraph;
        if (paragraph is null || MarkerOf(paragraph) is null)
        {
            return false;
        }

        if (ParagraphText(paragraph).Trim().Length <= 1)
        {
            RemoveMarker(paragraph);
            return true;
        }

        if (!Editor.Selection.IsEmpty)
        {
            Editor.Selection.Text = string.Empty;
        }

        var next = Editor.CaretPosition.InsertParagraphBreak().Paragraph;
        if (next is null)
        {
            return true;
        }

        new TextRange(next.ContentStart, next.ContentEnd)
            .ApplyPropertyValue(Inline.TextDecorationsProperty, new TextDecorationCollection());
        AddMarker(next);
        Editor.CaretPosition = CharPosition(next, 2) ?? next.ContentEnd;
        return true;
    }

    private void SetChecked(Paragraph paragraph, bool isChecked)
    {
        if (CharPosition(paragraph, 0) is not { } start || CharPosition(paragraph, 1) is not { } end)
        {
            return;
        }

        new TextRange(start, end).Text = (isChecked ? ChecklistProgress.Checked : ChecklistProgress.Unchecked).ToString();

        var restStart = CharPosition(paragraph, 1) ?? paragraph.ContentEnd;
        new TextRange(restStart, paragraph.ContentEnd).ApplyPropertyValue(
            Inline.TextDecorationsProperty,
            isChecked ? TextDecorations.Strikethrough : new TextDecorationCollection());
    }

    private static void AddMarker(Paragraph paragraph)
    {
        var at = CharPosition(paragraph, 0) ?? paragraph.ContentStart;
        at.InsertTextInRun($"{ChecklistProgress.Unchecked} ");
    }

    private static void RemoveMarker(Paragraph paragraph)
    {
        var text = ParagraphText(paragraph);
        var length = text.Length > 1 && text[1] == ' ' ? 2 : 1;
        if (CharPosition(paragraph, 0) is { } start && CharPosition(paragraph, length) is { } end)
        {
            new TextRange(start, end).Text = string.Empty;
        }
    }

    private static char? MarkerOf(Paragraph paragraph)
    {
        var text = ParagraphText(paragraph);
        return text.Length > 0 && text[0] is ChecklistProgress.Unchecked or ChecklistProgress.Checked ? text[0] : null;
    }

    private static string ParagraphText(Paragraph paragraph) =>
        new TextRange(paragraph.ContentStart, paragraph.ContentEnd).Text;

    /// <summary>Pozice před znakem s daným pořadím v odstavci (nebo <c>null</c>, pokud tam není).</summary>
    private static TextPointer? CharPosition(Paragraph paragraph, int offset)
    {
        var navigator = paragraph.ContentStart;
        var remaining = offset;

        while (navigator is not null && navigator.CompareTo(paragraph.ContentEnd) <= 0)
        {
            if (navigator.GetPointerContext(LogicalDirection.Forward) == TextPointerContext.Text)
            {
                var run = navigator.GetTextRunLength(LogicalDirection.Forward);
                if (remaining <= run)
                {
                    return navigator.GetPositionAtOffset(remaining);
                }

                remaining -= run;
                navigator = navigator.GetPositionAtOffset(run);
            }
            else
            {
                navigator = navigator.GetNextContextPosition(LogicalDirection.Forward);
            }
        }

        return null;
    }

    private List<Paragraph> SelectedParagraphs()
    {
        var start = Editor.Selection.Start;
        var end = Editor.Selection.End;
        return AllParagraphs(Editor.Document.Blocks)
            .Where(p => p.ContentEnd.CompareTo(start) >= 0 && p.ContentStart.CompareTo(end) <= 0)
            .ToList();
    }

    private static IEnumerable<Paragraph> AllParagraphs(BlockCollection blocks)
    {
        foreach (var block in blocks)
        {
            switch (block)
            {
                case Paragraph paragraph:
                    yield return paragraph;
                    break;
                case Section section:
                    foreach (var inner in AllParagraphs(section.Blocks))
                    {
                        yield return inner;
                    }

                    break;
                case System.Windows.Documents.List list:
                    foreach (var item in list.ListItems)
                    {
                        foreach (var inner in AllParagraphs(item.Blocks))
                        {
                            yield return inner;
                        }
                    }

                    break;
            }
        }
    }

    // ── Akce ────────────────────────────────────────────────────────────

    private void OnPreviewKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && MenuPanel.IsVisible)
        {
            HideMenu();
            UpdateChrome();
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.None && Editor.IsKeyboardFocusWithin)
        {
            e.Handled = ContinueChecklist();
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
                _manager.MoveToTrash(Note);
                break;
            case Key.T:
                ToggleStrikethrough();
                break;
            case Key.H:
                ToggleHighlight();
                break;
            case Key.L:
                ToggleChecklist();
                break;
            case Key.OemPlus or Key.Add:
                Zoom(ZoomStep);
                break;
            case Key.OemMinus or Key.Subtract:
                Zoom(-ZoomStep);
                break;
            case Key.D0 or Key.NumPad0:
                Zoom(0);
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

    /// <summary>Kliknutí na ☐/☑ úkol odškrtne nebo vrátí.</summary>
    private void Editor_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        var position = Editor.GetPositionFromPoint(e.GetPosition(Editor), snapToText: false);
        if (position?.Paragraph is not { } paragraph || MarkerOf(paragraph) is not { } marker)
        {
            return;
        }

        if (CharPosition(paragraph, 0) is not { } start || CharPosition(paragraph, 1) is not { } end)
        {
            return;
        }

        if (position.CompareTo(start) < 0 || position.CompareTo(end) > 0)
        {
            return;
        }

        SetChecked(paragraph, marker == ChecklistProgress.Unchecked);
        e.Handled = true;
    }

    private void Editor_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (Keyboard.Modifiers == ModifierKeys.Control)
        {
            Zoom(e.Delta > 0 ? ZoomStep : -ZoomStep);
            e.Handled = true;
        }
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

    private void Menu_Click(object sender, RoutedEventArgs e)
    {
        if (MenuPanel.IsVisible)
        {
            HideMenu();
        }
        else
        {
            ShowMenu();
        }

        UpdateChrome();
    }

    private void Pin_Click(object sender, RoutedEventArgs e) => _manager.TogglePinned(Note);

    private void Strikethrough_Click(object sender, RoutedEventArgs e) => ToggleStrikethrough();

    private void Highlight_Click(object sender, RoutedEventArgs e) => ToggleHighlight();

    private void Checklist_Click(object sender, RoutedEventArgs e) => ToggleChecklist();

    private void ShowAll_Click(object sender, RoutedEventArgs e)
    {
        HideMenu();
        App.Current.ShowHub();
    }

    private void Trash_Click(object sender, RoutedEventArgs e)
    {
        HideMenu();
        _manager.MoveToTrash(Note);
    }
}
