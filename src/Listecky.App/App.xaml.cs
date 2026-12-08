using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using Listecky.Core;

namespace Listecky;

public partial class App : Application
{
    private const string InstanceName = "Listecky-6d1f2b";

    private Mutex? _instanceMutex;
    private EventWaitHandle? _activateSignal;
    private NoteManager? _notes;
    private ShellIntegration? _shell;
    private MainWindow? _hub;
    private bool _trayHintShown;
    private bool _exiting;

    internal static new App Current => (App)Application.Current;

    internal NoteManager Notes => _notes ?? throw new InvalidOperationException("Aplikace ještě není spuštěná.");

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        if (!TryBecomeSingleInstance())
        {
            Shutdown();
            return;
        }

        DispatcherUnhandledException += OnUnhandledException;

        var store = new NoteStore(NoteStore.DefaultFilePath);
        _notes = new NoteManager(store);
        _shell = new ShellIntegration(this, _notes);

        if (store.LastCorruptBackupPath is { } backup)
        {
            MessageBox.Show(
                $"Soubor s lístečky se nepodařilo přečíst. Jeho kopie je uložena zde:\n{backup}",
                "Lístečky",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }

        _notes.RestoreOpenNotes();

        var startedWithWindows = e.Args.Contains(Autostart.Argument, StringComparer.OrdinalIgnoreCase);
        if (_notes.OpenCount == 0 && !startedWithWindows)
        {
            ShowHub();
        }

        if (!_shell.HotkeysRegistered)
        {
            _shell.ShowHint(
                "Klávesové zkratky nejsou k dispozici",
                "Ctrl+Alt+N nebo Ctrl+Alt+L už používá jiná aplikace.");
        }
    }

    /// <summary>Zobrazí (nebo přivede do popředí) přehled všech lístečků.</summary>
    internal void ShowHub()
    {
        if (_hub is null)
        {
            _hub = new MainWindow(Notes);
            _hub.Closed += (_, _) => OnHubClosed();
            _hub.Show();
        }

        if (_hub.WindowState == WindowState.Minimized)
        {
            _hub.WindowState = WindowState.Normal;
        }

        // Krátké Topmost obejde omezení Windows na krádež fokusu, když nás probudí druhá instance.
        _hub.Topmost = true;
        _hub.Activate();
        _hub.Topmost = false;
    }

    /// <summary>Ukončí aplikaci; otevřené lístečky se příště zase otevřou.</summary>
    internal void ExitApp()
    {
        _exiting = true;
        _notes?.BeginShutdown();
        Shutdown();
    }

    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        _exiting = true;
        _notes?.BeginShutdown();
        base.OnSessionEnding(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _notes?.BeginShutdown();
        _shell?.Dispose();
        _activateSignal?.Dispose();
        if (_instanceMutex is not null)
        {
            _instanceMutex.ReleaseMutex();
            _instanceMutex.Dispose();
        }

        base.OnExit(e);
    }

    private void OnHubClosed()
    {
        _hub = null;

        if (!_trayHintShown && !_exiting)
        {
            _trayHintShown = true;
            _shell?.ShowHint(
                "Lístečky běží dál",
                "Najdeš je v oznamovací oblasti vpravo dole. Nový lísteček odkudkoli: Ctrl+Alt+N.");
        }
    }

    /// <summary>
    /// Povolí jen jednu běžící instanci. Další spuštění jen probudí první instanci
    /// (otevře přehled lístečků) a samo se ukončí.
    /// </summary>
    private bool TryBecomeSingleInstance()
    {
        var name = $"{InstanceName}-{Environment.UserName}";
        var mutex = new Mutex(initiallyOwned: true, name + "-mutex", out var isFirst);

        if (!isFirst)
        {
            mutex.Dispose();
            try
            {
                using var signal = EventWaitHandle.OpenExisting(name + "-activate");
                signal.Set();
            }
            catch (WaitHandleCannotBeOpenedException)
            {
                // První instance se zrovna ukončuje – není koho budit.
            }

            return false;
        }

        _instanceMutex = mutex;
        _activateSignal = new EventWaitHandle(false, EventResetMode.AutoReset, name + "-activate");
        ThreadPool.RegisterWaitForSingleObject(
            _activateSignal,
            (_, _) => Dispatcher.InvokeAsync(ShowHub),
            state: null,
            Timeout.Infinite,
            executeOnlyOnce: false);
        return true;
    }

    private void OnUnhandledException(object? sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Trace.TraceError(e.Exception.ToString());

        try
        {
            _notes?.SaveNow();
        }
        catch (IOException)
        {
            // Uložení se nepovedlo; aspoň informujeme uživatele níže.
        }

        MessageBox.Show(
            $"Něco se pokazilo, ale lístečky zůstaly uložené.\n\n{e.Exception.Message}",
            "Lístečky",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        e.Handled = true;
    }
}
