using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Forms;
using Microsoft.Win32;

internal sealed class BadgeConfig
{
    public string Corner = "top-right";       // "top-right" | "top-left"
    public string Theme = "google";           // "google" | "green" | "red" | "blue"
    public bool Border = false;               // true | false
    public int Size = 18;                     // logical px at 96 DPI (12..32)
    public bool Sound = false;                // play Windows notification sound
    public bool FlashTaskbar = false;         // also call FlashWindowEx on Antigravity window
    public bool Force = false;                // show even while Antigravity is foreground (for previews)
    public double TimeoutSeconds = 0;         // 0 = stay until Antigravity regains focus

    public static BadgeConfig Load(string[] args)
    {
        var cfg = new BadgeConfig();
        LoadFromFile(cfg);
        ApplyCliOverrides(cfg, args);
        Normalize(cfg);
        return cfg;
    }

    private static void LoadFromFile(BadgeConfig cfg)
    {
        try
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string[] candidates =
            {
                Path.GetFullPath(Path.Combine(baseDir, "..", "config.json")),
                Path.Combine(baseDir, "config.json")
            };

            string configPath = null;
            foreach (string c in candidates)
            {
                if (File.Exists(c))
                {
                    configPath = c;
                    break;
                }
            }

            if (configPath == null) return;

            string json = File.ReadAllText(configPath, Encoding.UTF8);
            var serializer = new JavaScriptSerializer();
            var map = serializer.Deserialize<Dictionary<string, object>>(json);
            if (map == null) return;

            object val;
            if (map.TryGetValue("corner", out val) && val != null)
            {
                cfg.Corner = val.ToString();
            }
            if (map.TryGetValue("theme", out val) && val != null)
            {
                cfg.Theme = val.ToString();
            }
            if (map.TryGetValue("border", out val) && val != null)
            {
                bool b;
                if (TryToBool(val, out b)) cfg.Border = b;
            }
            if (map.TryGetValue("size", out val) && val != null)
            {
                int sz;
                if (int.TryParse(val.ToString(), out sz)) cfg.Size = sz;
            }
            if (map.TryGetValue("sound", out val) && val != null)
            {
                bool b;
                if (TryToBool(val, out b)) cfg.Sound = b;
            }
            if (map.TryGetValue("flashTaskbar", out val) && val != null)
            {
                bool b;
                if (TryToBool(val, out b)) cfg.FlashTaskbar = b;
            }
        }
        catch
        {
            // Keep safe defaults if config.json is malformed.
        }
    }

    private static void ApplyCliOverrides(BadgeConfig cfg, string[] args)
    {
        if (args == null) return;

        for (int i = 0; i < args.Length; i++)
        {
            string a = args[i] ?? string.Empty;
            if (string.Equals(a, "--force", StringComparison.OrdinalIgnoreCase))
            {
                cfg.Force = true;
            }
            else if (string.Equals(a, "--sound", StringComparison.OrdinalIgnoreCase))
            {
                cfg.Sound = true;
            }
            else if (string.Equals(a, "--no-sound", StringComparison.OrdinalIgnoreCase))
            {
                cfg.Sound = false;
            }
            else if (string.Equals(a, "--flash", StringComparison.OrdinalIgnoreCase))
            {
                cfg.FlashTaskbar = true;
            }
            else if (string.Equals(a, "--no-flash", StringComparison.OrdinalIgnoreCase))
            {
                cfg.FlashTaskbar = false;
            }
            else if (a.StartsWith("--corner=", StringComparison.OrdinalIgnoreCase))
            {
                cfg.Corner = a.Substring("--corner=".Length);
            }
            else if (string.Equals(a, "--corner", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                cfg.Corner = args[++i];
            }
            else if (a.StartsWith("--theme=", StringComparison.OrdinalIgnoreCase))
            {
                cfg.Theme = a.Substring("--theme=".Length);
            }
            else if (string.Equals(a, "--theme", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                cfg.Theme = args[++i];
            }
            else if (a.StartsWith("--border=", StringComparison.OrdinalIgnoreCase))
            {
                bool b;
                if (bool.TryParse(a.Substring("--border=".Length), out b)) cfg.Border = b;
            }
            else if (a.StartsWith("--size=", StringComparison.OrdinalIgnoreCase))
            {
                int sz;
                if (int.TryParse(a.Substring("--size=".Length), out sz)) cfg.Size = sz;
            }
            else if (a.StartsWith("--timeout=", StringComparison.OrdinalIgnoreCase))
            {
                double.TryParse(a.Substring("--timeout=".Length), out cfg.TimeoutSeconds);
            }
            else if (string.Equals(a, "--timeout", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                double.TryParse(args[++i], out cfg.TimeoutSeconds);
            }
        }
    }

    private static void Normalize(BadgeConfig cfg)
    {
        cfg.Corner = (cfg.Corner ?? "top-right").Trim().ToLowerInvariant();
        if (cfg.Corner != "top-left") cfg.Corner = "top-right";

        cfg.Theme = (cfg.Theme ?? "google").Trim().ToLowerInvariant();
        if (cfg.Theme != "google" && cfg.Theme != "green" && cfg.Theme != "red" && cfg.Theme != "blue")
        {
            cfg.Theme = "google";
        }

        if (cfg.Size < 12) cfg.Size = 12;
        if (cfg.Size > 32) cfg.Size = 32;
        if (cfg.TimeoutSeconds < 0) cfg.TimeoutSeconds = 0;
    }

    private static bool TryToBool(object val, out bool result)
    {
        if (val is bool)
        {
            result = (bool)val;
            return true;
        }
        return bool.TryParse(val.ToString(), out result);
    }
}

internal static class Program
{
    private const string MutexName = @"Local\AntigravityTaskbarDoneBadgeOverlay";

    [DllImport("user32.dll")]
    private static extern bool SetProcessDpiAwarenessContext(IntPtr dpiContext);

    [DllImport("user32.dll")]
    private static extern bool SetProcessDPIAware();

    [STAThread]
    private static void Main(string[] args)
    {
        EnablePerMonitorDpiAwareness();
        BadgeConfig cfg = BadgeConfig.Load(args);

        bool createdNew;
        using (var mutex = new Mutex(true, MutexName, out createdNew))
        {
            if (!createdNew)
            {
                // Overlay is already displayed; replay sound/flash if configured, then exit cleanly.
                if (cfg.FlashTaskbar && !cfg.Force)
                {
                    NativeHelper.FlashAntigravityTaskbar();
                }
                if (cfg.Sound)
                {
                    SoundHelper.PlaySystemNotificationSound(sync: true);
                }
                return;
            }

            if (cfg.FlashTaskbar && !cfg.Force)
            {
                NativeHelper.FlashAntigravityTaskbar();
            }

            if (cfg.Sound)
            {
                SoundHelper.PlaySystemNotificationSound(sync: false);
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MultiTaskbarBadgeContext(cfg));
        }
    }

    private static void EnablePerMonitorDpiAwareness()
    {
        try
        {
            // DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = -4
            SetProcessDpiAwarenessContext(new IntPtr(-4));
        }
        catch
        {
            try
            {
                SetProcessDPIAware();
            }
            catch
            {
                // Ignore on legacy systems.
            }
        }
    }
}

internal static class SoundHelper
{
    public static void PlaySystemNotificationSound(bool sync)
    {
        try
        {
            string wavPath = ResolveNotificationWavPath();
            if (!string.IsNullOrEmpty(wavPath) && File.Exists(wavPath))
            {
                using (var player = new SoundPlayer(wavPath))
                {
                    if (sync) player.PlaySync();
                    else player.Play();
                    return;
                }
            }

            SystemSounds.Asterisk.Play();
        }
        catch
        {
            try { SystemSounds.Asterisk.Play(); } catch { }
        }
    }

    private static string ResolveNotificationWavPath()
    {
        try
        {
            object regVal = Registry.GetValue(
                @"HKEY_CURRENT_USER\AppEvents\Schemes\Apps\.Default\Notification.Default\.Current",
                string.Empty,
                null);
            if (regVal != null)
            {
                string expanded = Environment.ExpandEnvironmentVariables(regVal.ToString().Trim());
                if (!string.IsNullOrEmpty(expanded) && File.Exists(expanded))
                {
                    return expanded;
                }
            }
        }
        catch
        {
            // Fall through to defaults.
        }

        string[] fallbacks =
        {
            @"C:\Windows\Media\Windows Notify System Generic.wav",
            @"C:\Windows\Media\Windows Notify.wav",
            @"C:\Windows\Media\notify.wav"
        };

        foreach (string path in fallbacks)
        {
            if (File.Exists(path)) return path;
        }

        return null;
    }
}

internal static class NativeHelper
{
    public const int WS_POPUP = unchecked((int)0x80000000);
    public const int WS_EX_LAYERED = 0x00080000;
    public const int WS_EX_TRANSPARENT = 0x00000020;
    public const int WS_EX_TOPMOST = 0x00000008;
    public const int WS_EX_TOOLWINDOW = 0x00000080;
    public const int WS_EX_NOACTIVATE = 0x08000000;

    public const int WM_NCHITTEST = 0x0084;
    public const int HTTRANSPARENT = -1;
    public const int WM_MOUSEACTIVATE = 0x0021;
    public const int MA_NOACTIVATE = 3;

    public const int SW_HIDE = 0;
    public const int SW_SHOWNOACTIVATE = 4;

    public const uint SWP_NOACTIVATE = 0x0010;
    public const uint SWP_SHOWWINDOW = 0x0040;
    public const uint SWP_NOSENDCHANGING = 0x0400;
    public const uint ULW_ALPHA = 0x00000002;
    public const byte AC_SRC_OVER = 0x00;
    public const byte AC_SRC_ALPHA = 0x01;
    public const uint MONITOR_DEFAULTTONEAREST = 0x00000002;

    private const uint FLASHW_TRAY = 0x00000002;
    private const uint FLASHW_TIMERNOFG = 0x0000000C;

    public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);

    [StructLayout(LayoutKind.Sequential)]
    public struct POINT { public int x; public int y; }

    [StructLayout(LayoutKind.Sequential)]
    public struct SIZE { public int cx; public int cy; }

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left; public int Top; public int Right; public int Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    public struct MONITORINFO
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct BLENDFUNCTION
    {
        public byte BlendOp;
        public byte BlendFlags;
        public byte SourceConstantAlpha;
        public byte AlphaFormat;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FLASHWINFO
    {
        public uint cbSize;
        public IntPtr hwnd;
        public uint dwFlags;
        public uint uCount;
        public uint dwTimeout;
    }

    [DllImport("user32.dll", SetLastError = true)]
    public static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern IntPtr FindWindowEx(IntPtr hwndParent, IntPtr hwndChildAfter, string lpszClass, string lpszWindow);

    [DllImport("user32.dll")]
    public static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("user32.dll")]
    public static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DllImport("user32.dll")]
    public static extern bool IsIconic(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    [DllImport("user32.dll")]
    public static extern uint GetDpiForWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

    [DllImport("user32.dll")]
    public static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool FlashWindowEx(ref FLASHWINFO pwfi);

    [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
    public static extern bool UpdateLayeredWindow(
        IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize,
        IntPtr hdcSrc, ref POINT pptSrc, int crKey, ref BLENDFUNCTION pblend, uint dwFlags);

    [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
    public static extern IntPtr GetDC(IntPtr hWnd);

    [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
    public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

    [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
    public static extern IntPtr CreateCompatibleDC(IntPtr hDC);

    [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
    public static extern bool DeleteDC(IntPtr hdc);

    [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
    public static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);

    [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
    public static extern bool DeleteObject(IntPtr hObject);

    public static List<IntPtr> FindTaskbarWindows()
    {
        var list = new List<IntPtr>();
        IntPtr primary = FindWindow("Shell_TrayWnd", null);
        if (primary != IntPtr.Zero) list.Add(primary);

        IntPtr sec = IntPtr.Zero;
        while (true)
        {
            sec = FindWindowEx(IntPtr.Zero, sec, "Shell_SecondaryTrayWnd", null);
            if (sec == IntPtr.Zero) break;
            list.Add(sec);
        }

        return list;
    }

    public static bool IsAntigravityForeground()
    {
        try
        {
            IntPtr fg = GetForegroundWindow();
            if (fg == IntPtr.Zero || IsIconic(fg)) return false;

            uint pid;
            GetWindowThreadProcessId(fg, out pid);
            if (pid == 0) return false;

            using (Process proc = Process.GetProcessById((int)pid))
            {
                return string.Equals(proc.ProcessName, "Antigravity", StringComparison.OrdinalIgnoreCase);
            }
        }
        catch
        {
            return false;
        }
    }

    public static bool IsAntigravityRunning()
    {
        try
        {
            return Process.GetProcessesByName("Antigravity").Length > 0;
        }
        catch
        {
            return true;
        }
    }

    public static void FlashAntigravityTaskbar()
    {
        try
        {
            foreach (Process proc in Process.GetProcessesByName("Antigravity"))
            {
                using (proc)
                {
                    IntPtr hwnd = proc.MainWindowHandle;
                    if (hwnd != IntPtr.Zero)
                    {
                        var fwi = new FLASHWINFO
                        {
                            cbSize = (uint)Marshal.SizeOf(typeof(FLASHWINFO)),
                            hwnd = hwnd,
                            dwFlags = FLASHW_TRAY | FLASHW_TIMERNOFG,
                            uCount = 3,
                            dwTimeout = 0
                        };
                        FlashWindowEx(ref fwi);
                    }
                }
            }
        }
        catch
        {
            // Ignore flash failures.
        }
    }

    public static bool IsTaskbarUsable(IntPtr taskbarHwnd, Rect buttonRect)
    {
        if (taskbarHwnd == IntPtr.Zero || !IsWindowVisible(taskbarHwnd)) return false;

        RECT tbRect;
        if (!GetWindowRect(taskbarHwnd, out tbRect)) return false;
        if ((tbRect.Bottom - tbRect.Top) < 16 || (tbRect.Right - tbRect.Left) < 16) return false;

        IntPtr fg = GetForegroundWindow();
        if (fg != IntPtr.Zero && fg != taskbarHwnd && !IsShellWindow(fg))
        {
            IntPtr tbMon = MonitorFromWindow(taskbarHwnd, MONITOR_DEFAULTTONEAREST);
            IntPtr fgMon = MonitorFromWindow(fg, MONITOR_DEFAULTTONEAREST);
            if (tbMon != IntPtr.Zero && tbMon == fgMon)
            {
                var mi = new MONITORINFO { cbSize = Marshal.SizeOf(typeof(MONITORINFO)) };
                RECT fgRect;
                if (GetMonitorInfo(tbMon, ref mi) && GetWindowRect(fg, out fgRect))
                {
                    bool coversFullMonitor =
                        fgRect.Left <= mi.rcMonitor.Left &&
                        fgRect.Top <= mi.rcMonitor.Top &&
                        fgRect.Right >= mi.rcMonitor.Right &&
                        fgRect.Bottom >= mi.rcMonitor.Bottom;
                    if (coversFullMonitor) return false;
                }
            }
        }

        return !buttonRect.IsEmpty && buttonRect.Width > 8 && buttonRect.Height > 8;
    }

    private static bool IsShellWindow(IntPtr hwnd)
    {
        var sb = new StringBuilder(64);
        if (GetClassName(hwnd, sb, sb.Capacity) <= 0) return false;
        string cls = sb.ToString();
        return cls == "Progman" || cls == "WorkerW" || cls == "Shell_TrayWnd" || cls == "Shell_SecondaryTrayWnd";
    }

    public static int GetEffectiveDpi(IntPtr hwnd)
    {
        try
        {
            if (hwnd != IntPtr.Zero)
            {
                uint dpi = GetDpiForWindow(hwnd);
                if (dpi >= 72 && dpi <= 480) return (int)dpi;
            }
        }
        catch { }
        return 96;
    }
}

internal sealed class MultiTaskbarBadgeContext : ApplicationContext
{
    private readonly BadgeConfig _cfg;
    private readonly DateTime _startUtc;
    private readonly System.Windows.Forms.Timer _timer;
    private readonly Dictionary<IntPtr, TaskbarTracker> _trackers = new Dictionary<IntPtr, TaskbarTracker>();

    private DateTime _lastDiscoveryUtc = DateTime.MinValue;
    private int _tickCount;
    private int _missingCount;

    public MultiTaskbarBadgeContext(BadgeConfig cfg)
    {
        _cfg = cfg;
        _startUtc = DateTime.UtcNow;

        _timer = new System.Windows.Forms.Timer();
        _timer.Interval = 200;
        _timer.Tick += OnTick;

        UpdateAll();
        _timer.Start();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (_timer != null)
            {
                _timer.Stop();
                _timer.Dispose();
            }

            foreach (TaskbarTracker t in _trackers.Values)
            {
                t.Dispose();
            }
            _trackers.Clear();
        }
        base.Dispose(disposing);
    }

    private void OnTick(object sender, EventArgs e)
    {
        UpdateAll();
    }

    private void UpdateAll()
    {
        _tickCount++;

        if (_cfg.TimeoutSeconds > 0 && (DateTime.UtcNow - _startUtc).TotalSeconds >= _cfg.TimeoutSeconds)
        {
            ExitThread();
            return;
        }

        if (!_cfg.Force)
        {
            if (NativeHelper.IsAntigravityForeground())
            {
                ExitThread();
                return;
            }

            if (_tickCount % 10 == 0 && !NativeHelper.IsAntigravityRunning())
            {
                ExitThread();
                return;
            }
        }

        if (_trackers.Count == 0 || (DateTime.UtcNow - _lastDiscoveryUtc).TotalSeconds >= 2.0)
        {
            SyncTaskbars();
        }

        int visibleOrFound = 0;
        foreach (TaskbarTracker tracker in _trackers.Values)
        {
            if (tracker.Update())
            {
                visibleOrFound++;
            }
        }

        if (visibleOrFound == 0)
        {
            _missingCount++;
            if (_missingCount > 50)
            {
                ExitThread();
            }
        }
        else
        {
            _missingCount = 0;
        }
    }

    private void SyncTaskbars()
    {
        _lastDiscoveryUtc = DateTime.UtcNow;
        List<IntPtr> currentTaskbars = NativeHelper.FindTaskbarWindows();
        var activeSet = new HashSet<IntPtr>(currentTaskbars);

        var stale = new List<IntPtr>();
        foreach (IntPtr key in _trackers.Keys)
        {
            if (!activeSet.Contains(key)) stale.Add(key);
        }
        foreach (IntPtr key in stale)
        {
            _trackers[key].Dispose();
            _trackers.Remove(key);
        }

        foreach (IntPtr tbHwnd in currentTaskbars)
        {
            if (!_trackers.ContainsKey(tbHwnd))
            {
                _trackers[tbHwnd] = new TaskbarTracker(tbHwnd, _cfg);
            }
        }
    }
}

internal sealed class TaskbarTracker : IDisposable
{
    private readonly IntPtr _taskbarHwnd;
    private readonly BadgeConfig _cfg;
    private BadgeOverlayForm _form;
    private AutomationElement _cachedButton;
    private DateTime _lastSearchUtc = DateTime.MinValue;

    public TaskbarTracker(IntPtr taskbarHwnd, BadgeConfig cfg)
    {
        _taskbarHwnd = taskbarHwnd;
        _cfg = cfg;
    }

    public bool Update()
    {
        Rect buttonRect;
        if (!TryGetButtonRect(out buttonRect))
        {
            if (_form != null) _form.HideOverlay();
            return false;
        }

        if (!NativeHelper.IsTaskbarUsable(_taskbarHwnd, buttonRect))
        {
            if (_form != null) _form.HideOverlay();
            return true;
        }

        if (_form == null || _form.IsDisposed)
        {
            _form = new BadgeOverlayForm(_cfg);
            _form.CreateControl();
        }

        int dpi = NativeHelper.GetEffectiveDpi(_taskbarHwnd);
        _form.PositionAndShow(_taskbarHwnd, buttonRect, dpi);
        return true;
    }

    private bool TryGetButtonRect(out Rect rect)
    {
        rect = Rect.Empty;
        if (_cachedButton != null)
        {
            try
            {
                Rect r = _cachedButton.Current.BoundingRectangle;
                if (!r.IsEmpty && r.Width > 8 && r.Height > 8 && !double.IsInfinity(r.X) && !double.IsNaN(r.X))
                {
                    rect = r;
                    return true;
                }
            }
            catch
            {
                _cachedButton = null;
            }
        }

        if ((DateTime.UtcNow - _lastSearchUtc).TotalMilliseconds < 900 && _lastSearchUtc != DateTime.MinValue)
        {
            return false;
        }
        _lastSearchUtc = DateTime.UtcNow;

        try
        {
            AutomationElement tbElem = AutomationElement.FromHandle(_taskbarHwnd);
            if (tbElem == null) return false;

            var btnCond = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button);
            AutomationElementCollection buttons = tbElem.FindAll(TreeScope.Descendants, btnCond);
            AutomationElement fallback = null;

            foreach (AutomationElement btn in buttons)
            {
                try
                {
                    string autoId = btn.Current.AutomationId ?? string.Empty;
                    string name = btn.Current.Name ?? string.Empty;

                    if (string.Equals(autoId, "Appid: electron.app.Antigravity", StringComparison.OrdinalIgnoreCase))
                    {
                        Rect r = btn.Current.BoundingRectangle;
                        if (!r.IsEmpty && r.Width > 8 && r.Height > 8)
                        {
                            _cachedButton = btn;
                            rect = r;
                            return true;
                        }
                    }

                    if (fallback == null &&
                        (autoId.IndexOf("Antigravity", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         name.StartsWith("Antigravity", StringComparison.OrdinalIgnoreCase)))
                    {
                        Rect r = btn.Current.BoundingRectangle;
                        if (!r.IsEmpty && r.Width > 8 && r.Height > 8)
                        {
                            fallback = btn;
                        }
                    }
                }
                catch { }
            }

            if (fallback != null)
            {
                _cachedButton = fallback;
                rect = fallback.Current.BoundingRectangle;
                return true;
            }
        }
        catch { }

        return false;
    }

    public void Dispose()
    {
        if (_form != null && !_form.IsDisposed)
        {
            _form.Close();
            _form.Dispose();
            _form = null;
        }
    }
}

internal sealed class BadgeOverlayForm : Form
{
    private readonly BadgeConfig _cfg;
    private int _renderedDpi = -1;
    private int _badgeSize = 18;
    private Bitmap _badgeBitmap;
    private bool _overlayVisible;
    private int _lastX = int.MinValue;
    private int _lastY = int.MinValue;

    public BadgeOverlayForm(BadgeConfig cfg)
    {
        _cfg = cfg;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        Width = 1;
        Height = 1;
        Location = new System.Drawing.Point(-32000, -32000);
    }

    protected override bool ShowWithoutActivation { get { return true; } }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.Style = NativeHelper.WS_POPUP;
            cp.ExStyle |= NativeHelper.WS_EX_LAYERED |
                          NativeHelper.WS_EX_TRANSPARENT |
                          NativeHelper.WS_EX_TOPMOST |
                          NativeHelper.WS_EX_TOOLWINDOW |
                          NativeHelper.WS_EX_NOACTIVATE;
            return cp;
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == NativeHelper.WM_NCHITTEST)
        {
            m.Result = new IntPtr(NativeHelper.HTTRANSPARENT);
            return;
        }
        if (m.Msg == NativeHelper.WM_MOUSEACTIVATE)
        {
            m.Result = new IntPtr(NativeHelper.MA_NOACTIVATE);
            return;
        }
        base.WndProc(ref m);
    }

    public void PositionAndShow(IntPtr taskbarHwnd, Rect buttonRect, int dpi)
    {
        double scale = dpi / 96.0;
        if (dpi != _renderedDpi || _badgeBitmap == null)
        {
            RebuildBadgeBitmap(dpi);
        }

        // Handle "Never combine" wide taskbar buttons by anchoring to the left icon square.
        double anchorLeft = buttonRect.Left;
        double anchorRight = buttonRect.Right;
        if (buttonRect.Width > buttonRect.Height * 1.45)
        {
            anchorRight = buttonRect.Left + buttonRect.Height;
        }

        int y = (int)Math.Round(buttonRect.Top + 2.0 * scale);
        int x = (_cfg.Corner == "top-left")
            ? (int)Math.Round(anchorLeft + 1.0 * scale)
            : (int)Math.Round(anchorRight - _badgeSize - 1.0 * scale);

        NativeHelper.RECT tbRect;
        if (taskbarHwnd != IntPtr.Zero && NativeHelper.GetWindowRect(taskbarHwnd, out tbRect))
        {
            if (y < tbRect.Top) y = tbRect.Top;
            if (y + _badgeSize > tbRect.Bottom) y = tbRect.Bottom - _badgeSize;
        }

        if (!_overlayVisible || x != _lastX || y != _lastY)
        {
            ApplyLayeredBitmap(_badgeBitmap, x, y);
            _lastX = x;
            _lastY = y;
        }

        if (!_overlayVisible)
        {
            NativeHelper.ShowWindow(Handle, NativeHelper.SW_SHOWNOACTIVATE);
            _overlayVisible = true;
        }

        NativeHelper.SetWindowPos(
            Handle,
            NativeHelper.HWND_TOPMOST,
            x, y, _badgeSize, _badgeSize,
            NativeHelper.SWP_NOACTIVATE | NativeHelper.SWP_NOSENDCHANGING | NativeHelper.SWP_SHOWWINDOW);
    }

    public void HideOverlay()
    {
        if (_overlayVisible && IsHandleCreated)
        {
            NativeHelper.ShowWindow(Handle, NativeHelper.SW_HIDE);
            _overlayVisible = false;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && _badgeBitmap != null)
        {
            _badgeBitmap.Dispose();
            _badgeBitmap = null;
        }
        base.Dispose(disposing);
    }

    private void RebuildBadgeBitmap(int dpi)
    {
        double scale = dpi / 96.0;
        int size = Math.Max(12, (int)Math.Round(_cfg.Size * scale));

        if (_badgeBitmap != null) _badgeBitmap.Dispose();

        var bmp = new Bitmap(size, size, PixelFormat.Format32bppPArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.CompositingQuality = CompositingQuality.HighQuality;
            g.Clear(Color.Transparent);

            float s = (float)scale * (_cfg.Size / 18.0f);
            float margin = 1.5f * s;
            float diameter = size - margin * 2.0f;
            float circleX = margin;
            float circleY = margin - 0.35f * s;
            if (circleY < 0.6f * s) circleY = 0.6f * s;

            // Subtle drop shadow for clean lift on both light and dark taskbars.
            using (var shadowBrush = new SolidBrush(Color.FromArgb(52, 0, 0, 0)))
            {
                g.FillEllipse(shadowBrush, circleX, circleY + 0.9f * s, diameter, diameter);
            }

            var outerRect = new RectangleF(circleX, circleY, diameter, diameter);
            RectangleF fillRect = outerRect;

            if (_cfg.Border)
            {
                using (var whiteBrush = new SolidBrush(Color.FromArgb(250, 255, 255, 255)))
                {
                    g.FillEllipse(whiteBrush, outerRect);
                }

                float ring = 1.35f * s;
                fillRect = new RectangleF(
                    outerRect.X + ring,
                    outerRect.Y + ring,
                    outerRect.Width - ring * 2.0f,
                    outerRect.Height - ring * 2.0f);
            }

            DrawThemeFill(g, fillRect, _cfg.Theme);

            if (_cfg.Theme != "red")
            {
                DrawCheckmark(g, fillRect, s);
            }
        }

        _badgeBitmap = bmp;
        _badgeSize = size;
        _renderedDpi = dpi;
    }

    private static void DrawThemeFill(Graphics g, RectangleF rect, string theme)
    {
        if (theme == "green")
        {
            using (var brush = new LinearGradientBrush(
                rect,
                Color.FromArgb(255, 34, 197, 94),
                Color.FromArgb(255, 21, 128, 61),
                LinearGradientMode.Vertical))
            {
                g.FillEllipse(brush, rect);
            }
            return;
        }

        if (theme == "red")
        {
            using (var brush = new LinearGradientBrush(
                rect,
                Color.FromArgb(255, 248, 113, 113),
                Color.FromArgb(255, 220, 38, 38),
                LinearGradientMode.Vertical))
            {
                g.FillEllipse(brush, rect);
            }
            return;
        }

        if (theme == "blue")
        {
            using (var brush = new LinearGradientBrush(
                rect,
                Color.FromArgb(255, 96, 165, 250),
                Color.FromArgb(255, 37, 99, 235),
                LinearGradientMode.Vertical))
            {
                g.FillEllipse(brush, rect);
            }
            return;
        }

        // Default: Google 4-color gradient (Red -> Yellow -> Green -> Blue).
        using (var googleBrush = new LinearGradientBrush(
            new PointF(rect.Left, rect.Top),
            new PointF(rect.Right, rect.Bottom),
            Color.FromArgb(255, 234, 67, 53),
            Color.FromArgb(255, 66, 133, 244)))
        {
            var blend = new ColorBlend
            {
                Colors = new[]
                {
                    Color.FromArgb(255, 234, 67, 53),
                    Color.FromArgb(255, 234, 67, 53),
                    Color.FromArgb(255, 251, 188, 5),
                    Color.FromArgb(255, 52, 168, 83),
                    Color.FromArgb(255, 66, 133, 244),
                    Color.FromArgb(255, 66, 133, 244)
                },
                Positions = new[] { 0.0f, 0.17f, 0.39f, 0.61f, 0.82f, 1.0f }
            };
            googleBrush.InterpolationColors = blend;
            g.FillEllipse(googleBrush, rect);
        }
    }

    private static void DrawCheckmark(Graphics g, RectangleF rect, float s)
    {
        float cx = rect.X + rect.Width * 0.5f;
        float cy = rect.Y + rect.Height * 0.5f;
        float r = rect.Width * 0.5f;

        var checkPoints = new[]
        {
            new PointF(cx - r * 0.44f, cy + r * 0.04f),
            new PointF(cx - r * 0.11f, cy + r * 0.37f),
            new PointF(cx + r * 0.48f, cy - r * 0.31f)
        };

        var shadowPoints = new[]
        {
            new PointF(checkPoints[0].X, checkPoints[0].Y + 0.65f * s),
            new PointF(checkPoints[1].X, checkPoints[1].Y + 0.65f * s),
            new PointF(checkPoints[2].X, checkPoints[2].Y + 0.65f * s)
        };

        float stroke = Math.Max(1.6f, 2.05f * s);
        using (var shadowPen = new Pen(Color.FromArgb(72, 0, 0, 0), stroke))
        {
            shadowPen.StartCap = LineCap.Round;
            shadowPen.EndCap = LineCap.Round;
            shadowPen.LineJoin = LineJoin.Round;
            g.DrawLines(shadowPen, shadowPoints);
        }

        using (var checkPen = new Pen(Color.White, stroke))
        {
            checkPen.StartCap = LineCap.Round;
            checkPen.EndCap = LineCap.Round;
            checkPen.LineJoin = LineJoin.Round;
            g.DrawLines(checkPen, checkPoints);
        }
    }

    private void ApplyLayeredBitmap(Bitmap bitmap, int x, int y)
    {
        IntPtr screenDc = NativeHelper.GetDC(IntPtr.Zero);
        IntPtr memDc = NativeHelper.CreateCompatibleDC(screenDc);
        IntPtr hBitmap = IntPtr.Zero;
        IntPtr oldBitmap = IntPtr.Zero;

        try
        {
            hBitmap = bitmap.GetHbitmap(Color.FromArgb(0));
            oldBitmap = NativeHelper.SelectObject(memDc, hBitmap);

            var size = new NativeHelper.SIZE { cx = bitmap.Width, cy = bitmap.Height };
            var pointSource = new NativeHelper.POINT { x = 0, y = 0 };
            var topPos = new NativeHelper.POINT { x = x, y = y };
            var blend = new NativeHelper.BLENDFUNCTION
            {
                BlendOp = NativeHelper.AC_SRC_OVER,
                BlendFlags = 0,
                SourceConstantAlpha = 255,
                AlphaFormat = NativeHelper.AC_SRC_ALPHA
            };

            NativeHelper.UpdateLayeredWindow(
                Handle, screenDc, ref topPos, ref size, memDc, ref pointSource, 0, ref blend, NativeHelper.ULW_ALPHA);
        }
        finally
        {
            if (oldBitmap != IntPtr.Zero) NativeHelper.SelectObject(memDc, oldBitmap);
            if (hBitmap != IntPtr.Zero) NativeHelper.DeleteObject(hBitmap);
            NativeHelper.DeleteDC(memDc);
            NativeHelper.ReleaseDC(IntPtr.Zero, screenDc);
        }
    }
}
