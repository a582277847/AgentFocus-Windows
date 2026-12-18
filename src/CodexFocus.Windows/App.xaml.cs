using System.Threading;
using System.Windows;

namespace CodexFocus.Windows;

public partial class App : System.Windows.Application
{
    private const string SingleInstanceMutexName = "Local\\AgentFocusWindows_SingleInstance_Mutex";
    private const string ShowWindowEventName = "Local\\AgentFocusWindows_ShowWindow_Event";

    private Mutex? singleInstanceMutex;
    private EventWaitHandle? showWindowEvent;
    private RegisteredWaitHandle? waitRegistration;

    protected override void OnStartup(StartupEventArgs e)
    {
        singleInstanceMutex = new Mutex(initiallyOwned: true, SingleInstanceMutexName, out var createdNew);
        if (!createdNew)
        {
            // Signal the already-running instance to restore & focus its window, then exit immediately.
            try
            {
                using var existingEvent = EventWaitHandle.OpenExisting(ShowWindowEventName);
                existingEvent.Set();
            }
            catch
            {
            }

            singleInstanceMutex.Dispose();
            Environment.Exit(0);
            return;
        }

        showWindowEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowWindowEventName);
        waitRegistration = ThreadPool.RegisterWaitForSingleObject(
            showWindowEvent,
            (_, _) => Dispatcher.BeginInvoke(() =>
            {
                if (MainWindow is MainWindow main)
                {
                    main.BringToFront();
                }
            }),
            state: null,
            millisecondsTimeOutInterval: -1,
            executeOnlyOnce: false);

        base.OnStartup(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try
        {
            waitRegistration?.Unregister(null);
            showWindowEvent?.Dispose();
            singleInstanceMutex?.ReleaseMutex();
            singleInstanceMutex?.Dispose();
        }
        catch
        {
        }

        base.OnExit(e);
    }
}
