namespace PxeVice.Tests
{
    using System;
    using System.Collections.Generic;

    public static class VersionCardTests
    {
        static readonly DateTime Now = new DateTime(2026, 12, 17, 9, 30, 0);

        public static void Run()
        {
            Texts();
            Buttons();
            Make();
            Schedule();
        }

        static VersionCard Card(CardState s)
        {
            VersionCard c = new VersionCard();
            c.State = s;
            c.Version = "3.1.0";
            c.BuildDate = "17 December 2026";
            c.Msi = true;
            return c;
        }

        static string Join(List<CardButton> l)
        {
            List<string> n = new List<string>();
            foreach (CardButton b in l) n.Add(VersionCard.Label(b));
            return string.Join("|", n.ToArray());
        }

        static void Texts()
        {
            VersionCard c = Card(CardState.Checking);
            T.Equal("Installed: 3.1.0 (MSI), 17 December 2026", c.FirstLine(), "first line of an MSI install");
            c.Msi = false;
            T.Equal("Installed: 3.1.0 (exe), 17 December 2026", c.FirstLine(), "first line of an exe");
            T.Equal("MSI", Card(CardState.Checking).InstallType, "install type MSI");
            c.BuildDate = null;
            T.Equal("Installed: 3.1.0 (exe)", c.FirstLine(), "no build date, no comma");
            c.BuildDate = "17 December 2026";

            T.Equal("Checking for updates\u2026", c.StatusLine(Now), "checking");
            T.Equal("Installed: 3.1.0 (exe), 17 December 2026\nChecking for updates\u2026", c.Text(Now), "text has two lines");

            c = Card(CardState.UpToDate);
            c.CheckedLocal = new DateTime(2026, 12, 17, 8, 41, 5);
            T.Equal("Up to date, checked at 08:41", c.StatusLine(Now), "up to date, HH:mm");
            c.CheckedLocal = new DateTime(2026, 12, 17, 0, 5, 0);
            T.Equal("Up to date, checked at 00:05", c.StatusLine(Now), "midnight hour has two digits");
            c.CheckedLocal = new DateTime(2026, 12, 17, 21, 7, 0);
            T.Equal("Up to date, checked at 21:07", c.StatusLine(Now.AddHours(1)), "24 hour clock, not AM or PM");
            c.CheckedLocal = new DateTime(2026, 12, 16, 22, 3, 0);
            T.Equal("Up to date, checked at 22:03 on 16 December", c.StatusLine(Now), "a check from another day says the day");
            c.CheckedLocal = null;
            T.Equal("Up to date", c.StatusLine(Now), "up to date without a time");
            System.Globalization.CultureInfo old = System.Threading.Thread.CurrentThread.CurrentCulture;
            try
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("da-DK");
                c.CheckedLocal = new DateTime(2026, 12, 17, 8, 41, 0);
                T.Equal("Up to date, checked at 08:41", c.StatusLine(Now), "HH:mm does not follow the culture (Danish uses a dot)");
                c.CheckedLocal = new DateTime(2026, 12, 16, 8, 41, 0);
                T.Equal("Up to date, checked at 08:41 on 16 December", c.StatusLine(Now), "the month is in English in any culture");
            }
            finally { System.Threading.Thread.CurrentThread.CurrentCulture = old; }

            c = Card(CardState.Available);
            c.Available = "3.2.0";
            T.Equal("3.2.0 is available", c.StatusLine(Now), "available");

            c = Card(CardState.CouldNotCheck);
            T.Equal("Could not check: GitHub could not be reached", c.StatusLine(Now), "could not check");
            c.Reason = "No release has been published yet.";
            T.Equal("Could not check: No release has been published yet", c.StatusLine(Now), "another reason, without its full stop");

            c = Card(CardState.TurnedOff);
            T.Equal("Update check turned off in Settings", c.StatusLine(Now), "turned off by the setting");
            c.ByPolicy = true;
            T.Equal("Update check turned off by your organization", c.StatusLine(Now), "turned off by the policy");

            c = Card(CardState.Gated);
            T.Equal("", c.StatusLine(Now), "a gated card has no status line");
            T.Equal("Installed: 3.1.0 (MSI), 17 December 2026", c.Text(Now), "a gated card shows the version only");
        }

        static void Buttons()
        {
            VersionCard c = Card(CardState.Available);
            c.Available = "3.2.0";
            c.CanInstall = true;
            T.Equal("Install|What's new", Join(c.Buttons()), "available and installable: Install and What's new");
            c.CanInstall = false;
            T.Equal("Release page|What's new", Join(c.Buttons()), "available, install not allowed: Release page and What's new");
            T.Equal("Retry", Join(Card(CardState.CouldNotCheck).Buttons()), "could not check: Retry");
            T.Equal("Check now", Join(Card(CardState.UpToDate).Buttons()), "up to date: Check now");
            T.Equal("Check now", Join(Card(CardState.Checking).Buttons()), "checking: Check now");
            c = Card(CardState.TurnedOff);
            T.Equal("Check now", Join(c.Buttons()), "turned off in Settings: Check now");
            c.ByPolicy = true;
            T.Equal("", Join(c.Buttons()), "turned off by policy: no button");
            T.Equal("", Join(Card(CardState.Gated).Buttons()), "gated: no button");
            T.Equal("What's new", VersionCard.Label(CardButton.WhatsNew), "label of What's new");
        }

        static void Make()
        {
            UpdateInfo ok = new UpdateInfo();
            ok.CheckedUtc = new DateTime(2026, 12, 17, 7, 41, 0, DateTimeKind.Utc);
            VersionCard c = VersionCard.Make("3.1.0", "17 December 2026", true, UpdateBlock.None, null, false);
            T.Check(c.State == CardState.Checking, "no answer yet is Checking");
            c = VersionCard.Make("3.1.0", "17 December 2026", true, UpdateBlock.None, ok, false);
            T.Check(c.State == CardState.UpToDate && c.CheckedLocal.HasValue && c.CheckedLocal.Value == ok.CheckedUtc.ToLocalTime(), "an answer without news is Up to date, with its time in local time");
            ok.Newer = true;
            ok.Latest = "3.2.0";
            c = VersionCard.Make("3.1.0", "17 December 2026", false, UpdateBlock.None, ok, true);
            T.Check(c.State == CardState.Available && c.Available == "3.2.0" && c.CanInstall && !c.Msi, "a newer release is Available");
            UpdateInfo bad = new UpdateInfo();
            bad.Error = "GitHub could not be reached.";
            c = VersionCard.Make("3.1.0", "17 December 2026", true, UpdateBlock.None, bad, false);
            T.Equal("Could not check: GitHub could not be reached", c.StatusLine(Now), "an error is Could not check");
            bad.Error = "PxeVice 3.2.0 is being published. Its files are added a few minutes after the release; check again then.";
            T.Check(VersionCard.Make("3.1.0", null, true, UpdateBlock.None, bad, false).StatusLine(Now).StartsWith("Could not check: PxeVice 3.2.0 is being published."), "another error keeps its words");
            c = VersionCard.Make("3.1.0", null, true, UpdateBlock.Setting, ok, true);
            T.Check(c.State == CardState.TurnedOff && !c.ByPolicy, "the setting turns it off, whatever an old answer said");
            c = VersionCard.Make("3.1.0", null, true, UpdateBlock.Policy, ok, true);
            T.Check(c.State == CardState.TurnedOff && c.ByPolicy, "the policy turns it off");
            c = VersionCard.Make("3.1.0", null, true, UpdateBlock.Gate, null, false);
            T.Check(c.State == CardState.Gated, "the device gate gives a card with the version only");

            // The real gates: the card follows the policy, the setting and the device.
            Func<string, bool> policy = Updater.Policy;
            Func<string, string> pref = Updater.GetPref;
            Func<string> gate = Updater.CheckGate, igate = Updater.InstallGate;
            try
            {
                Dictionary<string, string> prefs = new Dictionary<string, string>();
                bool pol = false;
                Updater.Policy = delegate (string n) { return n == Updater.PolicyCheck && pol; };
                Updater.GetPref = delegate (string n) { string v; return prefs.TryGetValue(n, out v) ? v : null; };
                Updater.CheckGate = null;
                T.Check(Updater.CheckBlockKind == UpdateBlock.None, "nothing stops the check");
                prefs["UpdateCheck"] = "0";
                T.Check(Updater.CheckBlockKind == UpdateBlock.Setting, "the setting stops the check");
                pol = true;
                T.Check(Updater.CheckBlockKind == UpdateBlock.Policy, "the policy wins over the setting");
                pol = false;
                prefs.Clear();
                Updater.CheckGate = delegate { return "Not as SYSTEM."; };
                T.Check(Updater.CheckBlockKind == UpdateBlock.Gate, "the device gate stops the check");
                Updater.UseGates(true, false);
                T.Check(Updater.CheckBlockKind == UpdateBlock.Gate, "the demo is a gate");
            }
            finally
            {
                Updater.Policy = policy;
                Updater.GetPref = pref;
                Updater.CheckGate = gate;
                Updater.InstallGate = igate;
            }
        }

        static void Schedule()
        {
            T.Equal(0.0, Updater.FirstCheckAfter.TotalSeconds, "the first check is at once");
            T.Equal(6.0, Updater.CheckEvery.TotalHours, "then every 6 hours");
        }
    }
}
