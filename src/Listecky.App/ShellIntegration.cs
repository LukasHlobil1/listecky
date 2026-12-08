using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using Forms = System.Windows.Forms;

namespace Listecky;

/// <summary>
/// Napojení na Windows: ikona v oznamovací oblasti s menu a globální klávesové zkratky
/// (Win+Alt+N nový lísteček, Win+Alt+L přehled), které fungují odkudkoli.
/// </summary>
internal sealed class ShellIntegration : IDisposable
{
    private const int HotkeyNewNote = 1;
    private const int HotkeyShowHub = 2;
    private const uint VirtualKeyN = 0x4E;
    private const uint VirtualKeyL = 0x4C;

    private readonly App _app;
    private readonly NoteManager _notes;
    private readonly Window _host;
    private readonly HwndSource _source;
    private readonly Forms.NotifyIcon _tray;
    private readonly ContextMenu _menu;
    private readonly MenuItem _hideItem;
    private readonly MenuItem _autostartItem;
    private bool _disposed;

    public ShellIntegration(App app, NoteManager notes)
    {
        _app = app;
        _notes = notes;

        // Neviditelné pomocné okno: přijímá zprávy o zkratkách a dává menu z oznamovací
        // oblasti fokus, aby se po kliknutí vedle zavřelo.
        _host = new Window
        {
            Width = 0,
            Height = 0,
            Left = -32000,
            Top = -32000,
            WindowStyle = WindowStyle.None,
            ShowInTaskbar = false,
            ShowActivated = false,
            ResizeMode = ResizeMode.NoResize,
            Title = "Lístečky – pomocné okno",
        };
        var handle = new WindowInteropHelper(_host).EnsureHandle();
        _source = HwndSource.FromHwnd(handle);
        _source.AddHook(WndProc);

        // Win+Alt: Ctrl+Alt je na české klávesnici AltGr a blokoval by psaní znaků jako „}“.
        const uint modifiers = NativeMethods.ModWin | NativeMethods.ModAlt | NativeMethods.ModNoRepeat;
        HotkeysRegistered =
            NativeMethods.RegisterHotKey(handle, HotkeyNewNote, modifiers, VirtualKeyN)
            & NativeMethods.RegisterHotKey(handle, HotkeyShowHub, modifiers, VirtualKeyL);

        _hideItem = new MenuItem();
        _hideItem.Click += (_, _) => _notes.ToggleHidden();
        _autostartItem = new MenuItem { Header = "Spouštět s Windows", IsCheckable = true };
        _autostartItem.Click += (_, _) => ToggleAutostart();

        _menu = BuildMenu();
        _menu.Opened += (_, _) =>
        {
            _hideItem.Header = _notes.AreHidden ? "Zobrazit lístečky" : "Skrýt lístečky";
            _autostartItem.IsChecked = Autostart.IsEnabled;
        };
        _menu.Closed += (_, _) => _host.Hide();

        _tray = new Forms.NotifyIcon
        {
            Icon = LoadIcon(),
            Text = "Lístečky",
            Visible = true,
        };
        _tray.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left)
            {
                _app.ShowHub();
            }
            else if (e.Button == Forms.MouseButtons.Right)
            {
                ShowMenu();
            }
        };
    }

    /// <summary>False, pokud zkratky už používá jiná aplikace.</summary>
    public bool HotkeysRegistered { get; }

    public void ShowHint(string title, string text) =>
        _tray.ShowBalloonTip(4000, title, text, Forms.ToolTipIcon.Info);

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _ = NativeMethods.UnregisterHotKey(_source.Handle, HotkeyNewNote);
        _ = NativeMethods.UnregisterHotKey(_source.Handle, HotkeyShowHub);
        _source.RemoveHook(WndProc);
        _tray.Visible = false;
        _tray.Icon?.Dispose();
        _tray.Dispose();
        _host.Close();
    }

    private static System.Drawing.Icon LoadIcon()
    {
        var resource = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/Listecky.ico"));
        using var stream = resource.Stream;
        return new System.Drawing.Icon(stream, Forms.SystemInformation.SmallIconSize);
    }

    private ContextMenu BuildMenu()
    {
        var menu = new ContextMenu();
        menu.Items.Add(Item("Nový lísteček", "Win+Alt+N", () => _notes.Create()));
        menu.Items.Add(Item("Všechny lístečky", "Win+Alt+L", _app.ShowHub));
        menu.Items.Add(new Separator());
        menu.Items.Add(_hideItem);
        menu.Items.Add(Item("Uspořádat lístečky", null, _notes.Arrange));
        menu.Items.Add(new Separator());
        menu.Items.Add(_autostartItem);
        menu.Items.Add(new Separator());
        menu.Items.Add(Item("Ukončit", null, _app.ExitApp));
        return menu;
    }

    private static MenuItem Item(string header, string? gesture, Action action)
    {
        var item = new MenuItem { Header = header, InputGestureText = gesture ?? string.Empty };
        item.Click += (_, _) => action();
        return item;
    }

    private void ShowMenu()
    {
        _host.Show();
        _host.Activate();
        _menu.Placement = PlacementMode.MousePoint;
        _menu.IsOpen = true;
    }

    private void ToggleAutostart()
    {
        try
        {
            Autostart.Set(_autostartItem.IsChecked);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or System.IO.IOException)
        {
            ShowHint("Spouštění s Windows", $"Nastavení se nepodařilo uložit: {ex.Message}");
        }
    }

    private nint WndProc(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
    {
        if (message != NativeMethods.WmHotkey)
        {
            return 0;
        }

        switch ((int)wParam)
        {
            case HotkeyNewNote:
                _notes.Create();
                handled = true;
                break;
            case HotkeyShowHub:
                _app.ShowHub();
                handled = true;
                break;
        }

        return 0;
    }
}
