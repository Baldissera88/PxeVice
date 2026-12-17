namespace PxeVice.Tests
{
    using System;
    using System.IO;
    using Vice.Shared;

    // PxeVice's side of the version card: AppUpdate's answers in the card's words, what Update installs, the quiet
    // places, the pictures, and that both Overview pages show the card.
    public static class VersionHostTests
    {
        public static void Run()
        {
            Answers();
            Pick();
            Publishing();
            Quiet();
            Shots();
            Wired();
        }

        static UpdateInfo Info(string latest, bool newer, string error)
        {
            UpdateInfo r = new UpdateInfo();
            r.Latest = latest;
            r.Newer = newer;
            r.Error = error;
            r.CheckedUtc = new DateTime(2026, 12, 16, 7, 41, 0, DateTimeKind.Utc);
            return r;
        }

        static void Answers()
        {
            T.Check(VersionHost.ToCard(null) == null, "card: no answer gives none");
            VersionCheck c = VersionHost.ToCard(Info("3.1.0", true, null));
            T.Check(c.Latest == "3.1.0" && c.Newer && c.Error == null && c.CheckedUtc.Hour == 7, "card: a newer release");
            c = VersionHost.ToCard(Info(null, true, "GitHub could not be reached."));
            T.Check(!c.Newer && c.Error == "GitHub could not be reached.", "card: an error is never news");
        }

        static void Pick()
        {
            UpdateInfo shown = Info("3.2.0", true, null);
            UpdateInfo later = Info("3.2.1", true, null);
            T.Check(VersionHost.PickForInstall(shown, later) == later, "Update: the release looked at again is installed");
            T.Check(VersionHost.PickForInstall(shown, null) == shown, "Update: a look that failed keeps the card's release");
            T.Check(VersionHost.PickForInstall(shown, Info(null, false, "GitHub could not be reached.")) == shown, "Update: a look with an error keeps it too");
            T.Check(VersionHost.PickForInstall(shown, Info("3.1.0", false, null)) == null, "Update: nothing when GitHub now says this is the latest");
            UpdateInfo publishing = Info("3.2.0", false, "PxeVice 3.2.0 is being published.");
            publishing.Publishing = true;
            T.Check(VersionHost.PickForInstall(shown, publishing) == null, "Update: nothing while the files of the release are not there yet");
        }

        static void Publishing()
        {
            UpdateInfo r = Info("3.2.0", false, null);
            string json = "{\"tag_name\":\"v3.2.0\",\"html_url\":\"https://github.com/Baldissera88/PxeVice/releases/tag/v3.2.0\",\"assets\":[]}";
            Updater.Parse(json, "3.1.0", r);
            T.Check(Updater.StillPublishing(r) && r.Publishing && !r.Newer && r.Error != null, "a release without files is marked as being published");
            VersionCheck c = VersionHost.ToCard(r);
            T.Check(c.Newer && c.Error == null && c.Latest == "3.2.0", "card: a release that is being published is ready, and Update looks again");
            VersionCardModel m = new VersionCardModel(new Host());
            m.Learned(c);
            T.Equal("3.2.0 is ready", m.View().Status, "card: says it is ready");
        }

        static DeviceContext WinPe()
        {
            DeviceContext c = new DeviceContext();
            c.Window = true;
            c.WinPE = true;
            return c;
        }

        static void Quiet()
        {
            DeviceContext c = new DeviceContext();
            c.Window = true;
            c.Policy = true;
            T.Check(VersionHost.Quiet(c) == null && c.Policy, "card: the policy is not a quiet place, the card says it by itself");
            c.WinPE = true;
            T.Check(VersionHost.Quiet(c) == DeviceGate.Reason(WinPe()), "card: Windows PE is quiet");
            c = new DeviceContext();
            T.Check(VersionHost.Quiet(c) == DeviceGate.NoWindow, "card: no window, no check");
            T.Check(VersionHost.Quiet(null) == DeviceGate.NoWindow, "card: no context, no check");
            foreach (string what in new string[] { "System", "TaskSequence", "Oobe", "Screenshot" })
            {
                DeviceContext q = new DeviceContext();
                q.Window = true;
                typeof(DeviceContext).GetField(what).SetValue(q, true);
                T.Check(VersionHost.Quiet(q) != null, "card: quiet when " + what);
            }
        }

        sealed class Host : IVersionHost
        {
            public string Product { get { return "PxeVice"; } }
            public string Version { get { return "3.1.0"; } }
            public string BuildDate { get { return "17 December 2026"; } }
            public bool IsMsi { get { return true; } }
            public VersionCardColors Colors { get { return new VersionCardColors(); } }
            public string Quiet { get { return null; } }
            public bool PolicyOff { get { return false; } }
            public bool InstallOff { get { return false; } }
            public bool CheckOn { get { return true; } }
            public void CheckNow(Action<VersionCheck> done) { }
            public void Install(VersionCheck shown, Action<VersionCheck> resolved) { }
            public void WhatsNew() { }
        }

        static void Shots()
        {
            DateTime day = new DateTime(2026, 12, 16, 12, 0, 0, DateTimeKind.Local);
            string[] want = { "Checking for updates\u2026", "Up to date, checked at 08:41", "3.2.0 is ready", "GitHub could not be reached", "Update check is off", "Updates are managed by your organization", "3.2.0 is ready" };
            for (int k = 0; k < VersionHost.ShotStates.Length; k++)
            {
                VersionCardModel m = new VersionCardModel(new Host());
                VersionHost.Shot(m, VersionHost.ShotStates[k], "3.1.0", day);
                T.Equal(want[k], m.View().Status, "picture of the card: " + VersionHost.ShotStates[k]);
            }
            VersionCardModel d = new VersionCardModel(new Host());
            VersionHost.Shot(d, null, "3.1.0", day);
            T.Check(d.State == VersionCardState.UpToDate, "picture of the card: up to date when no state is given");
            T.Check(VersionHost.NextMinor("3.1.0") == "3.2.0" && VersionHost.NextMinor("x") == "3.2.0" && VersionHost.NextMinor("4.9.1") == "4.10.0", "picture of the card: the next version");
        }

        static string Src(string name)
        {
            return File.ReadAllText(Path.Combine("src", name));
        }

        static void Wired()
        {
            string over = Src("Ui.MainForm.cs");
            T.Check(over.Contains("overview.SetVersionCard(NewVersionCard());"), "card on the Overview, in both layouts");
            string host = Src("Ui.UpdateHost.cs");
            T.Check(host.Contains("OpenVersionCard();") && !host.Contains("updateTimer"), "the check at open is the card's, with no delay");
            T.Check(Src("Ui.VersionHost.cs").Contains("if (demo || Program.Start.Shot != null) return;"), "no check in the demo or a picture");
            T.Check(Src("Program.cs").Contains("VersionHost.StateArg"), "--update is a start option");
        }
    }
}
