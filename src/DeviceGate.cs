namespace PxeVice
{
    using System;
    using System.Globalization;
    using Microsoft.Win32;

    // What decides whether PxeVice may ask GitHub for updates, install one or send usage data. Each one, when true, stops it.
    public sealed class DeviceContext
    {
        // False until the window sets it: only the PxeVice window checks, installs and sends.
        public bool Window;
        // A screenshot run (--shot).
        public bool Screenshot;
        public bool WinPE;
        public bool System;
        // Windows setup or the Enrollment Status Page runs on this device, or the user is defaultuser0.
        public bool Oobe;
        public bool TaskSequence;
        // The update policy DisableUpdateCheck is set.
        public bool Policy;
    }

    public static class DeviceGate
    {
        public const string NoWindow = "PxeVice does this only when it runs with its window.";

        // Reads a registry value as text from a path that starts with HKLM or HKCU. With a null or empty name it says whether the
        // key is there: "" when it is, null when it is not. A missing value is null too. Replaced in the tests.
        public static Func<string, string, string> ReadRegistry = ReadLive;

        // Null when PxeVice may check for updates (or send usage data), otherwise why not.
        public static string Reason(DeviceContext c)
        {
            if (c == null || !c.Window) return NoWindow;
            if (c.Screenshot) return "Nothing is sent while PxeVice takes a screenshot.";
            if (c.WinPE) return "Not in Windows PE.";
            if (c.System) return "Not while PxeVice runs as SYSTEM.";
            if (c.TaskSequence) return "Not while a task sequence runs on this device.";
            if (c.Oobe) return "Not while Windows setup or the Enrollment Status Page runs on this device.";
            if (c.Policy) return "Your organization has turned this off with the policy value " + Updater.PolicyCheck + ".";
            return null;
        }

        // Null when PxeVice may install an update now, otherwise why not. A screenshot run does not stop it.
        public static string InstallReason(DeviceContext c)
        {
            if (c == null || !c.Window) return NoWindow;
            if (c.WinPE) return "It is not installed in Windows PE.";
            if (c.System) return "It is not installed while PxeVice runs as SYSTEM.";
            if (c.TaskSequence) return "It is not installed while a task sequence runs on this device.";
            if (c.Oobe) return "It is not installed while Windows setup or the Enrollment Status Page runs on this device.";
            if (c.Policy) return "Your organization has turned updates off with the policy value " + Updater.PolicyCheck + ".";
            return null;
        }

        // Reads the parts of the context that come from the device itself.
        public static void ReadDevice(DeviceContext c, Func<string, string, string> read, string user, bool system, bool tsRunning)
        {
            c.System = system;
            c.TaskSequence = tsRunning;
            c.WinPE = read(@"HKLM\SYSTEM\CurrentControlSet\Control\MiniNT", null) != null;
            c.Oobe = On(read, @"HKLM\SYSTEM\Setup", "OOBEInProgress") || On(read, @"HKLM\SYSTEM\Setup", "SystemSetupInProgress")
                || (user ?? "").StartsWith("defaultuser", StringComparison.OrdinalIgnoreCase);
            c.Policy = On(read, @"HKLM\" + Updater.PolicyKey, Updater.PolicyCheck);
        }

        // Reads this device and says why nothing may be sent now, or null. The update policy only counts when ignorePolicy is false,
        // so usage data can use the same gate without following the policy of the update check.
        public static string ForThisDevice(bool screenshot, bool ignorePolicy)
        {
            return ForThisDevice(screenshot, ignorePolicy, false);
        }

        // The same for an install (install: true), which has its own words and is not stopped by a screenshot run.
        public static string ForThisDevice(bool screenshot, bool ignorePolicy, bool install)
        {
            DeviceContext c = new DeviceContext();
            c.Window = true;
            c.Screenshot = screenshot;
            bool system = false, ts = false;
            try
            {
                using (System.Security.Principal.WindowsIdentity id = System.Security.Principal.WindowsIdentity.GetCurrent()) system = id.IsSystem;
            }
            catch (Exception) { }
            try
            {
                foreach (string n in new string[] { "TSManager", "TsProgressUI" })
                {
                    System.Diagnostics.Process[] ps = System.Diagnostics.Process.GetProcessesByName(n);
                    if (ps.Length > 0) ts = true;
                    foreach (System.Diagnostics.Process p in ps) p.Dispose();
                }
            }
            catch (Exception) { }
            ReadDevice(c, ReadRegistry, Environment.UserName, system, ts);
            if (ignorePolicy) c.Policy = false;
            return install ? InstallReason(c) : Reason(c);
        }

        static bool On(Func<string, string, string> read, string path, string name)
        {
            long n;
            string v = read(path, name);
            return v != null && long.TryParse(v.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out n) && n != 0;
        }

        static string ReadLive(string path, string name)
        {
            try
            {
                int i = path.IndexOf('\\');
                string hive = i < 0 ? path : path.Substring(0, i);
                string sub = i < 0 ? "" : path.Substring(i + 1);
                RegistryHive h = string.Equals(hive, "HKCU", StringComparison.OrdinalIgnoreCase) ? RegistryHive.CurrentUser : RegistryHive.LocalMachine;
                using (RegistryKey b = RegistryKey.OpenBaseKey(h, RegistryView.Registry64))
                {
                    // The base key is disposed once, by its own using: the sub key only when it is a different key.
                    RegistryKey k = sub.Length == 0 ? b : b.OpenSubKey(sub);
                    try
                    {
                        if (k == null) return null;
                        if (string.IsNullOrEmpty(name)) return "";
                        object v = k.GetValue(name);
                        return v == null ? null : Convert.ToString(v, CultureInfo.InvariantCulture);
                    }
                    finally { if (k != null && !ReferenceEquals(k, b)) k.Dispose(); }
                }
            }
            catch (Exception) { return null; }
        }
    }
}
