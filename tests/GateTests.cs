namespace PxeVice.Tests
{
    using System;
    using System.Collections.Generic;

    // The device gate (update check, install and usage data) and the choice of layout.
    public static class GateTests
    {
        public static void Run()
        {
            Reasons();
            ReadsDevice();
            Layout();
            LayoutPolicyText();
            Demo();
        }

        // A demo run reads the saved settings and writes none of its own.
        static void Demo()
        {
            bool log = ActivityLog.Enabled;
            string backups = ResetBackup.FolderOverride;
            try
            {
                T.Check(!Prefs.Isolated, "the tests start with the registry");
                DemoRun.Isolate();
                T.Check(Prefs.Isolated && !ActivityLog.Enabled, "a demo run is isolated and writes no activity log");
                T.Equal(DemoRun.BackupFolder, ResetBackup.FolderOverride, "and its reset files go to the temporary folder");
                Prefs.Set("UsageData", "1");
                Prefs.Set("UsageId", "abc");
                T.Equal("1", Prefs.Get("UsageData", null), "what the demo writes can be read back");
                T.Check(Prefs.GetBool("UsageData", false), "also as a bool");
                Prefs.Set("UsageId", null);
                T.Equal("none", Prefs.Get("UsageId", "none"), "a value removed in the demo is gone");
                using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\PxeVice"))
                    T.Check(k == null || k.GetValue("UsageData") == null, "nothing reached the registry");
                Prefs.Reset();
                T.Equal("none", Prefs.Get("UsageData", "none"), "Reset in the demo clears only what the demo wrote");
            }
            finally
            {
                Prefs.EndIsolation();
                ActivityLog.Enabled = log;
                ResetBackup.FolderOverride = backups;
            }
            T.Check(!Prefs.Isolated, "the registry is used again");
        }

        static Func<string, string, string> Fake(Dictionary<string, string> values)
        {
            return delegate (string path, string name)
            {
                string v;
                return values.TryGetValue(path + "|" + (name ?? ""), out v) ? v : null;
            };
        }

        static DeviceContext Ok()
        {
            DeviceContext c = new DeviceContext();
            c.Window = true;
            return c;
        }

        static void Reasons()
        {
            T.Check(DeviceGate.Reason(Ok()) == null, "a plain window may check");
            T.Check(DeviceGate.Reason(null) != null, "no context gives a reason");
            T.Check(DeviceGate.Reason(new DeviceContext()) == DeviceGate.NoWindow, "without the window nothing is checked");
            DeviceContext c = Ok(); c.Screenshot = true;
            T.Check(DeviceGate.Reason(c) != null, "a screenshot run does not check");
            T.Check(DeviceGate.InstallReason(c) == null, "a screenshot run does not stop an install");
            c = Ok(); c.WinPE = true;
            T.Check(DeviceGate.Reason(c) != null && DeviceGate.InstallReason(c) != null, "Windows PE stops both");
            c = Ok(); c.System = true;
            T.Check(DeviceGate.Reason(c) != null && DeviceGate.InstallReason(c) != null, "SYSTEM stops both");
            c = Ok(); c.TaskSequence = true;
            T.Check(DeviceGate.Reason(c) != null && DeviceGate.InstallReason(c) != null, "a task sequence stops both");
            c = Ok(); c.Oobe = true;
            T.Check(DeviceGate.Reason(c) != null && DeviceGate.InstallReason(c) != null, "OOBE stops both");
            c = Ok(); c.Policy = true;
            T.Check(DeviceGate.Reason(c) != null && DeviceGate.Reason(c).Contains("DisableUpdateCheck"), "the policy stops the check and names itself");
            T.Check(DeviceGate.InstallReason(c) != null, "the policy stops the install");
        }

        static void ReadsDevice()
        {
            Dictionary<string, string> v = new Dictionary<string, string>();
            DeviceContext c = new DeviceContext();
            DeviceGate.ReadDevice(c, Fake(v), "ada", false, false);
            T.Check(!c.WinPE && !c.Oobe && !c.System && !c.TaskSequence && !c.Policy, "a normal device has no stop");

            v[@"HKLM\SYSTEM\CurrentControlSet\Control\MiniNT|"] = "";
            c = new DeviceContext();
            DeviceGate.ReadDevice(c, Fake(v), "ada", false, false);
            T.Check(c.WinPE, "the MiniNT key means Windows PE");

            v.Clear();
            v[@"HKLM\SYSTEM\Setup|OOBEInProgress"] = "1";
            c = new DeviceContext();
            DeviceGate.ReadDevice(c, Fake(v), "ada", false, false);
            T.Check(c.Oobe, "OOBEInProgress = 1 means OOBE");

            v.Clear();
            v[@"HKLM\SYSTEM\Setup|SystemSetupInProgress"] = "1";
            c = new DeviceContext();
            DeviceGate.ReadDevice(c, Fake(v), "ada", false, false);
            T.Check(c.Oobe, "SystemSetupInProgress = 1 means setup");

            v.Clear();
            v[@"HKLM\SYSTEM\Setup|OOBEInProgress"] = "0";
            c = new DeviceContext();
            DeviceGate.ReadDevice(c, Fake(v), "ada", false, false);
            T.Check(!c.Oobe, "OOBEInProgress = 0 is not OOBE");

            c = new DeviceContext();
            DeviceGate.ReadDevice(c, Fake(v), "defaultuser0", false, false);
            T.Check(c.Oobe, "the user defaultuser0 means the Enrollment Status Page");

            v.Clear();
            v[@"HKLM\" + Updater.PolicyKey + "|DisableUpdateCheck"] = "1";
            c = new DeviceContext();
            DeviceGate.ReadDevice(c, Fake(v), "ada", false, false);
            T.Check(c.Policy, "the update policy is read");
            v[@"HKLM\" + Updater.PolicyKey + "|DisableUpdateCheck"] = "junk";
            c = new DeviceContext();
            DeviceGate.ReadDevice(c, Fake(v), "ada", false, false);
            T.Check(!c.Policy, "a junk policy value is not set");

            c = new DeviceContext();
            DeviceGate.ReadDevice(c, Fake(new Dictionary<string, string>()), "ada", true, true);
            T.Check(c.System && c.TaskSequence, "SYSTEM and a running task sequence are passed on");

            // The live gate with a fake registry: a screenshot run is never allowed, the policy only counts when asked for.
            Func<string, string, string> saved = DeviceGate.ReadRegistry;
            try
            {
                v.Clear();
                v[@"HKLM\" + Updater.PolicyKey + "|DisableUpdateCheck"] = "1";
                DeviceGate.ReadRegistry = Fake(v);
                T.Check(DeviceGate.ForThisDevice(false, false) != null, "the policy stops this device");
                T.Check(DeviceGate.ForThisDevice(false, true) == null || !Environment.UserName.StartsWith("defaultuser"), "usage data ignores the update policy");
                T.Check(DeviceGate.ForThisDevice(true, true) != null, "a screenshot run sends nothing");
            }
            finally { DeviceGate.ReadRegistry = saved; }
        }

        static void Layout()
        {
            T.Equal("classic", LayoutChoice.Resolve(null, null, null, false), "default is classic");
            T.Equal("new", LayoutChoice.Resolve(null, "new", null, false), "the saved choice");
            T.Equal("new", LayoutChoice.Resolve(null, "NEW", null, false), "the saved choice ignores case");
            T.Equal("classic", LayoutChoice.Resolve(null, "banana", null, false), "a saved value that is not known is classic");
            T.Equal("new", LayoutChoice.Resolve(null, "classic", "new", false), "--layout beats the saved choice");
            T.Equal("classic", LayoutChoice.Resolve("classic", "new", "new", false), "the policy beats --layout");
            T.Equal("new", LayoutChoice.Resolve("new", "classic", "classic", false), "the policy beats the saved choice");
            T.Equal("new", LayoutChoice.Resolve("classic", "classic", "new", true), "a screenshot run with --layout beats the policy");
            T.Equal("classic", LayoutChoice.Resolve("classic", "new", null, true), "a screenshot run without --layout follows the policy");
            T.Equal("new", LayoutChoice.Resolve("junk", "new", null, false), "a policy that is not known is ignored");
            T.Check(LayoutChoice.CanSwitch(null), "no policy: the user can switch");
            T.Check(LayoutChoice.CanSwitch("junk"), "a junk policy does not lock");
            T.Check(!LayoutChoice.CanSwitch("New"), "a policy locks");
            T.Check(!LayoutChoice.CanSwitch(" classic "), "a policy with spaces locks");
            T.Equal(null, LayoutChoice.Picked("new", "new"), "nothing to switch to");
            T.Equal("classic", LayoutChoice.Picked("new", null), "a reset goes back to classic");
            T.Equal("new", LayoutChoice.Picked("classic", "New"), "an import goes to new");
            T.Equal(null, LayoutChoice.Picked(null, "junk"), "junk is classic and nothing changes");
            T.Equal("Layout", LayoutChoice.PrefKey, "pref name");
            T.Equal("Layout", LayoutChoice.PolicyValue, "policy name");
        }

        static void LayoutPolicyText()
        {
            T.Equal("new", LayoutChoice.FromPolicy(delegate (string n) { return n == "Layout" ? "New" : null; }), "policy New");
            T.Equal("classic", LayoutChoice.FromPolicy(delegate (string n) { return n == "Layout" ? " classic " : null; }), "policy classic with spaces");
            T.Equal(null, LayoutChoice.FromPolicy(delegate (string n) { return "Both"; }), "policy not known");
            T.Equal(null, LayoutChoice.FromPolicy(delegate (string n) { return null; }), "policy not set");
            T.Equal(null, LayoutChoice.FromPolicy(delegate (string n) { throw new InvalidOperationException(); }), "policy read fails");
            T.Equal(null, LayoutChoice.FromPolicy((Func<string, string>)null), "no reader");
            Func<string, string> saved = PxePolicy.ReadText;
            try
            {
                PxePolicy.ReadText = delegate (string n) { return "New"; };
                T.Equal("new", LayoutChoice.FromPolicy(), "the policy through PxePolicy.ReadText");
            }
            finally { PxePolicy.ReadText = saved; }
        }
    }
}
