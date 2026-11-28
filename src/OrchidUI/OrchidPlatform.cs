using System;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;

namespace OrchidUI
{
    // What Streamer.bot is running on. Wine is recognised by the wine_get_version function its
    // ntdll.dll has and Windows' never does. A leftover Software\Wine registry key or WINE*
    // variables on a real Windows PC don't count.
    public static class OrchidPlatform
    {
        private static readonly object ProbeLock = new object();
        private static bool _probed;
        private static bool _wine;
        private static string _wineVersion;
        private static int _build = -1;

        public static bool IsWine { get { Probe(); return _wine; } }

        // Wine's version (like "9.0"), or null when not under Wine.
        public static string WineVersion { get { Probe(); return _wine ? (_wineVersion ?? "unknown") : null; } }

        // Linux or macOS when running under Wine (from the host's environment), else null.
        public static string HostSystem
        {
            get
            {
                if (!IsWine) return null;
                var home = Env("HOME") ?? "";
                return home.StartsWith("/Users/", StringComparison.Ordinal) ? "macOS" : "Linux";
            }
        }

        public static bool IsProton
        {
            get { return IsWine && (Env("STEAM_COMPAT_DATA_PATH") != null || Env("PROTON_VERSION") != null); }
        }

        public static int WindowsBuild
        {
            get
            {
                if (_build >= 0) return _build;
                _build = 0;
                if (!IsWindowsOs) return _build;
                try
                {
                    using (var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                    {
                        int b;
                        var v = key == null ? null : key.GetValue("CurrentBuildNumber") as string;
                        if (v != null && int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out b)) _build = b;
                    }
                }
                catch { }
                return _build;
            }
        }

        public static bool IsWindows11 { get { return !IsWine && WindowsBuild >= 22000; } }
        public static bool SupportsBackdrop { get { return !IsWine && WindowsBuild >= 22621; } }

        // There is no compatibility rendering; this only reports Wine.
        public static bool CompatibilityDefault { get { return IsWine; } }

        public static string Describe()
        {
            if (IsWine)
            {
                string s = "Wine";
                if (!string.IsNullOrEmpty(HostSystem)) s += " on " + HostSystem;
                if (IsProton) s += " (Proton)";
                return s;
            }
            if (!IsWindowsOs) return Environment.OSVersion.Platform == PlatformID.Unix ? "Unix (.NET " + Environment.Version + ")" : Environment.OSVersion.ToString();
            int b = WindowsBuild;
            return (b >= 22000 ? "Windows 11" : b >= 10240 ? "Windows 10" : "Windows") + (b > 0 ? " (build " + b + ")" : "");
        }

        internal static bool IsWindowsOs
        {
            get { return Path.DirectorySeparatorChar == '\\'; }
        }

        internal static string Env(string name)
        {
            try
            {
                var v = Environment.GetEnvironmentVariable(name);
                return string.IsNullOrWhiteSpace(v) ? null : v.Trim();
            }
            catch { return null; }
        }

        internal static bool? EnvBool(string name)
        {
            var v = (Env(name) ?? "").ToLowerInvariant();
            if (v == "1" || v == "true" || v == "yes" || v == "on") return true;
            if (v == "0" || v == "false" || v == "no" || v == "off") return false;
            return null;
        }

        internal static double? EnvDouble(string name)
        {
            double d;
            var v = Env(name);
            return v != null && double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out d) ? d : (double?)null;
        }

        // For tests: pretend to run under Wine (or not) without a prefix.
        internal static void OverrideWine(bool? wine)
        {
            lock (ProbeLock)
            {
                _probed = wine.HasValue;
                _wine = wine ?? false;
                _wineVersion = null;
            }
        }

        private static void Probe()
        {
            if (_probed) return;
            lock (ProbeLock)
            {
                if (_probed) return;
                _wine = DetectWine(IsWindowsOs, NtdllWineVersion, Env, out _wineVersion);
                _probed = true;
            }
        }

        internal static bool DetectWine(bool windowsOs, Func<string> ntdllWineVersion, Func<string, string> env, out string version)
        {
            version = null;
            if (!windowsOs) return false;
            try
            {
                version = ntdllWineVersion();
                return version != null;
            }
            catch (Exception)
            {
                // ntdll couldn't be asked, so fall back to the variables Wine sets.
                return env("WINEPREFIX") != null || env("WINELOADER") != null || env("WINEDLLPATH") != null;
            }
        }

        // Tests replace this.
        internal static Func<string> NtdllWineVersion = ReadNtdllWineVersion;

        private static string ReadNtdllWineVersion()
        {
            var ntdll = GetModuleHandle("ntdll.dll");
            if (ntdll == IntPtr.Zero) throw new InvalidOperationException("ntdll.dll isn't loaded.");
            var fn = GetProcAddress(ntdll, "wine_get_version");
            if (fn == IntPtr.Zero) return null;
            var get = (WineGetVersion)Marshal.GetDelegateForFunctionPointer(fn, typeof(WineGetVersion));
            return Marshal.PtrToStringAnsi(get()) ?? "unknown";
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr WineGetVersion();

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = false)]
        private static extern IntPtr GetModuleHandle(string moduleName);

        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, ExactSpelling = true, BestFitMapping = false, ThrowOnUnmappableChar = true)]
        private static extern IntPtr GetProcAddress(IntPtr module, string procName);
    }
}
