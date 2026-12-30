using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

internal static class Program
{
    private const uint CREATE_NO_WINDOW = 0x08000000;
    private const uint CREATE_NEW_PROCESS_GROUP = 0x00000200;
    private const uint CREATE_BREAKAWAY_FROM_JOB = 0x01000000;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct STARTUPINFO
    {
        public int cb;
        public string lpReserved;
        public string lpDesktop;
        public string lpTitle;
        public int dwX;
        public int dwY;
        public int dwXSize;
        public int dwYSize;
        public int dwXCountChars;
        public int dwYCountChars;
        public int dwFillAttribute;
        public int dwFlags;
        public short wShowWindow;
        public short cbReserved2;
        public IntPtr lpReserved2;
        public IntPtr hStdInput;
        public IntPtr hStdOutput;
        public IntPtr hStdError;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PROCESS_INFORMATION
    {
        public IntPtr hProcess;
        public IntPtr hThread;
        public int dwProcessId;
        public int dwThreadId;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr hWnd);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CreateProcess(
        string lpApplicationName,
        string lpCommandLine,
        IntPtr lpProcessAttributes,
        IntPtr lpThreadAttributes,
        bool bInheritHandles,
        uint dwCreationFlags,
        IntPtr lpEnvironment,
        string lpCurrentDirectory,
        ref STARTUPINFO lpStartupInfo,
        out PROCESS_INFORMATION lpProcessInformation);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr hObject);

    private static int Main(string[] args)
    {
        try
        {
            bool force = false;
            var forwardArgs = new List<string>();

            if (args != null)
            {
                foreach (string arg in args)
                {
                    if (string.IsNullOrWhiteSpace(arg)) continue;
                    if (string.Equals(arg, "--force", StringComparison.OrdinalIgnoreCase))
                    {
                        force = true;
                        forwardArgs.Add("--force");
                    }
                    else if (string.Equals(arg, "--sound", StringComparison.OrdinalIgnoreCase) ||
                             string.Equals(arg, "--no-sound", StringComparison.OrdinalIgnoreCase) ||
                             string.Equals(arg, "--flash", StringComparison.OrdinalIgnoreCase) ||
                             string.Equals(arg, "--no-flash", StringComparison.OrdinalIgnoreCase) ||
                             arg.StartsWith("--corner=", StringComparison.OrdinalIgnoreCase) ||
                             arg.StartsWith("--theme=", StringComparison.OrdinalIgnoreCase) ||
                             arg.StartsWith("--border=", StringComparison.OrdinalIgnoreCase) ||
                             arg.StartsWith("--size=", StringComparison.OrdinalIgnoreCase) ||
                             arg.StartsWith("--timeout=", StringComparison.OrdinalIgnoreCase))
                    {
                        forwardArgs.Add(arg);
                    }
                }
            }

            string stdinText = string.Empty;
            if (Console.IsInputRedirected)
            {
                stdinText = Console.In.ReadToEnd();
            }

            string reason = ExtractTerminationReason(stdinText);
            if (!force && ShouldSkipReason(reason))
            {
                EmitAllowStop();
                return 0;
            }

            if (!force && IsAntigravityForeground())
            {
                EmitAllowStop();
                return 0;
            }

            LaunchOverlay(forwardArgs);
        }
        catch
        {
            // Never interrupt or fail the Antigravity Stop hook loop.
        }

        EmitAllowStop();
        return 0;
    }

    private static void EmitAllowStop()
    {
        Console.WriteLine("{\"decision\":\"stop\"}");
    }

    private static bool ShouldSkipReason(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            return false;
        }

        return string.Equals(reason, "USER_CANCELED", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(reason, "TERMINAL_CUSTOM_HOOK", StringComparison.OrdinalIgnoreCase);
    }

    private static string ExtractTerminationReason(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return string.Empty;
        }

        try
        {
            var serializer = new JavaScriptSerializer();
            var map = serializer.Deserialize<Dictionary<string, object>>(json);
            if (map != null && map.ContainsKey("terminationReason") && map["terminationReason"] != null)
            {
                return map["terminationReason"].ToString();
            }
        }
        catch
        {
            var match = Regex.Match(json, "\"terminationReason\"\\s*:\\s*\"([^\"]+)\"");
            if (match.Success)
            {
                return match.Groups[1].Value;
            }
        }

        return string.Empty;
    }

    private static bool IsAntigravityForeground()
    {
        try
        {
            IntPtr fg = GetForegroundWindow();
            if (fg == IntPtr.Zero || IsIconic(fg))
            {
                return false;
            }

            uint pid;
            GetWindowThreadProcessId(fg, out pid);
            if (pid == 0)
            {
                return false;
            }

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

    private static void LaunchOverlay(List<string> forwardArgs)
    {
        string baseDir = AppDomain.CurrentDomain.BaseDirectory;
        string overlayExe = Path.Combine(baseDir, "TaskbarBadgeOverlay.exe");
        if (!File.Exists(overlayExe))
        {
            return;
        }

        string cmdLine = "\"" + overlayExe + "\"";
        if (forwardArgs.Count > 0)
        {
            cmdLine += " " + string.Join(" ", forwardArgs.ToArray());
        }

        var si = new STARTUPINFO
        {
            cb = Marshal.SizeOf(typeof(STARTUPINFO))
        };
        PROCESS_INFORMATION pi;

        // bInheritHandles = false prevents the detached overlay from keeping stdout open.
        bool ok = CreateProcess(
            overlayExe,
            cmdLine,
            IntPtr.Zero,
            IntPtr.Zero,
            false,
            CREATE_NO_WINDOW | CREATE_NEW_PROCESS_GROUP | CREATE_BREAKAWAY_FROM_JOB,
            IntPtr.Zero,
            baseDir,
            ref si,
            out pi);

        if (!ok)
        {
            ok = CreateProcess(
                overlayExe,
                cmdLine,
                IntPtr.Zero,
                IntPtr.Zero,
                false,
                CREATE_NO_WINDOW | CREATE_NEW_PROCESS_GROUP,
                IntPtr.Zero,
                baseDir,
                ref si,
                out pi);
        }

        if (ok)
        {
            if (pi.hThread != IntPtr.Zero) CloseHandle(pi.hThread);
            if (pi.hProcess != IntPtr.Zero) CloseHandle(pi.hProcess);
        }
    }
}
