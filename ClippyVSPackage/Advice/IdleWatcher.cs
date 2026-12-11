using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Threading;

namespace Recoding.ClippyVSPackage.Advice
{
    /// <summary>
    /// Notices when the user has stopped typing and clicking in Visual Studio, once per quiet spell.
    /// Only the input that reaches the IDE counts: a hook on the UI thread sees the keyboard and mouse
    /// messages of VS itself, not the ones of the other applications.
    /// </summary>
    internal sealed class IdleWatcher : IDisposable
    {
        public static readonly TimeSpan IdleAfter = TimeSpan.FromMinutes(4);

        // Past this, the user has probably left the desk: nobody is there to read the balloon
        private static readonly TimeSpan GaveUpAfter = TimeSpan.FromMinutes(30);

        private const int WH_GETMESSAGE = 3;
        private const uint WM_KEYFIRST = 0x0100;
        private const uint WM_KEYLAST = 0x0109;
        private const uint WM_MOUSEFIRST = 0x0200;
        private const uint WM_MOUSELAST = 0x020E;
        private const uint WM_NCMOUSEFIRST = 0x00A0; // non-client mouse move/buttons (title bar, borders)
        private const uint WM_NCMOUSELAST = 0x00A9;

        private readonly DispatcherTimer _timer;
        private readonly Stopwatch _sinceInput = Stopwatch.StartNew();
        private readonly HookProc _hookProc; // kept in a field so the delegate is not collected
        private IntPtr _hook;
        private bool _reported;

        public IdleWatcher()
        {
            _hookProc = OnMessage;
            _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
            _timer.Tick += (s, e) => Check();
        }

        /// <summary>
        /// Raised on the UI thread, once each time the user goes quiet
        /// </summary>
        public event Action Idle;

        /// <summary>
        /// Must be called on the UI thread: the hook watches the messages of the thread that installs it
        /// </summary>
        public void Start()
        {
            if (_hook == IntPtr.Zero)
                _hook = SetWindowsHookEx(WH_GETMESSAGE, _hookProc, IntPtr.Zero, GetCurrentThreadId());

            _sinceInput.Restart();
            _timer.Start();
        }

        public void Dispose()
        {
            _timer.Stop();

            if (_hook != IntPtr.Zero)
            {
                UnhookWindowsHookEx(_hook);
                _hook = IntPtr.Zero;
            }
        }

        private IntPtr OnMessage(int code, IntPtr wParam, IntPtr lParam)
        {
            // Keep this cheap: it runs for every message of the UI thread
            if (code >= 0)
            {
                uint message = (uint)Marshal.ReadInt32(lParam, IntPtr.Size);
                if ((message >= WM_KEYFIRST && message <= WM_KEYLAST)
                    || (message >= WM_MOUSEFIRST && message <= WM_MOUSELAST)
                    || (message >= WM_NCMOUSEFIRST && message <= WM_NCMOUSELAST))
                    _sinceInput.Restart();
            }

            return CallNextHookEx(_hook, code, wParam, lParam);
        }

        private void Check()
        {
            TimeSpan idle = _sinceInput.Elapsed;

            if (idle < IdleAfter)
            {
                _reported = false;
                return;
            }

            if (_reported || idle > GaveUpAfter)
                return;

            _reported = true;
            Idle?.Invoke();
        }

        private delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, HookProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll")]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentThreadId();
    }
}
