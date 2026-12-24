using System.Runtime.InteropServices;

namespace TR.Export.Addin.Cancellation;

/// <summary>
/// Provides a <see cref="CancellationToken"/> that is cancelled when the user presses Esc while AutoCAD has focus.
/// <para>
/// Commands run synchronously on AutoCAD's main thread, so no window messages are processed while an export runs
/// and AutoCAD's own Esc handling cannot see the key. A timer on a thread-pool thread therefore polls the keyboard
/// state instead. This keeps the headless services layer free of UI code: it only sees the token.
/// </para>
/// <para>Only the token is touched from the timer thread; it never calls the AutoCAD API.</para>
/// </summary>
internal sealed class EscapeCancellation : IDisposable
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(50);

    private readonly CancellationTokenSource _cancellation = new();
    private readonly Timer _timer;

    public EscapeCancellation()
    {
        _timer = new Timer(_ => Poll(), null, PollInterval, PollInterval);
    }

    public CancellationToken Token => _cancellation.Token;

    public void Dispose()
    {
        // Wait for a running Poll to finish, so it cannot touch the disposed token source.
        using var timerStopped = new ManualResetEvent(false);
        if (_timer.Dispose(timerStopped))
        {
            timerStopped.WaitOne();
        }

        _cancellation.Dispose();
    }

    private void Poll()
    {
        var escapePressedInAutoCad = NativeMethods.IsEscapeDown() && NativeMethods.IsCurrentProcessInForeground();
        if (!escapePressedInAutoCad)
        {
            return;
        }

        _timer.Change(Timeout.Infinite, Timeout.Infinite);
        try
        {
            _cancellation.Cancel();
        }
        catch (AggregateException)
        {
            // A registered token callback threw. Swallow it: an exception on this thread-pool thread
            // would terminate AutoCAD. The token is cancelled regardless.
        }
    }

    private static class NativeMethods
    {
        private const int VkEscape = 0x1B;
        private const short KeyDownMask = unchecked((short)0x8000);

        public static bool IsEscapeDown() => (GetAsyncKeyState(VkEscape) & KeyDownMask) != 0;

        /// <summary>True when the foreground window (AutoCAD, or one of its palettes or dialogs) is in this process.</summary>
        public static bool IsCurrentProcessInForeground()
        {
            var window = GetForegroundWindow();
            if (window == IntPtr.Zero)
            {
                return false;
            }

            GetWindowThreadProcessId(window, out var processId);
            return processId == (uint)Environment.ProcessId;
        }

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int virtualKey);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
    }
}
