namespace PxeVice
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Drawing;
    using System.Globalization;
    using System.Threading;
    using System.Windows.Forms;

    // What the windows of an update share: the question before an install, What's new, and the demo pages of --shot.
    public static class UpdateHost
    {
        // Set by the main window: asks and installs, after the window that asked has closed. Settings uses it.
        public static Action<UpdateInfo> Install;

        // The version card as it is now, for the Overview and for Settings. Set by the main window. CardChanged tells Settings.
        public static VersionCard Card;
        public static Action CardChanged;
        // Set by the main window: asks GitHub and shows the answer on the card. Settings uses it.
        public static Action CheckNow;

        // The card for a check that ended (or null for one that is not made yet) on this PC.
        public static VersionCard CardFor(UpdateInfo r)
        {
            bool msi = Updater.IsInstalled(Program.Location);
            return VersionCard.Make(Cli.Version, Program.BuildDate, msi, Updater.CheckBlockKind, r, r != null && r.Newer && Updater.CanInstall(r, msi));
        }

        // The card of --demo and of the pictures: no network, a made-up answer. --select picks it for a picture: checking,
        // update-available, could-not-check, turned-off, turned-off-policy or gated. Anything else is up to date.
        public static VersionCard DemoCard(string select, bool shot)
        {
            VersionCard c = new VersionCard();
            c.Version = Cli.Version;
            c.BuildDate = Program.BuildDate;
            c.Msi = true;
            c.CheckedLocal = shot ? DateTime.Today.AddHours(8).AddMinutes(41) : DateTime.Now.AddMinutes(-3);
            switch ((select ?? "").ToLowerInvariant())
            {
                case "checking": c.State = CardState.Checking; c.CheckedLocal = null; break;
                case "update-available": c.State = CardState.Available; c.Available = DemoVersion(); c.CanInstall = true; break;
                case "could-not-check": c.State = CardState.CouldNotCheck; break;
                case "turned-off": c.State = CardState.TurnedOff; break;
                case "turned-off-policy": c.State = CardState.TurnedOff; c.ByPolicy = true; break;
                case "gated": c.State = CardState.Gated; break;
                default: c.State = CardState.UpToDate; break;
            }
            return c;
        }

        // True for a --select that names a state of the version card and not a machine.
        public static bool IsCardState(string select)
        {
            return Array.IndexOf(new string[] { "checking", "update-available", "could-not-check", "turned-off", "turned-off-policy", "gated" }, (select ?? "").ToLowerInvariant()) >= 0;
        }

        public static void OpenRelease(string url)
        {
            if (!Links.IsGitHub(url)) url = Updater.ReleasesUrl;
            try { Process.Start(url); }
            catch (Exception) { Safe.Say("Could not open " + url); }
        }

        // The question before an update is downloaded. True when Install was pressed. Release page opens the page and says no.
        public static bool Choose(IWin32Window owner, Theme t, UpdateInfo r)
        {
            using (UpdateDialog d = new UpdateDialog(t, r))
            {
                DialogResult a = owner == null ? d.ShowDialog() : d.ShowDialog(owner);
                if (a == DialogResult.No) OpenRelease(r.Url);
                return a == DialogResult.Yes;
            }
        }

        // What's new: the newest versions from the changelog inside PxeVice.exe.
        public static void ShowNotes(IWin32Window owner, Theme t)
        {
            using (NotesForm d = new NotesForm(t, "What's new in PxeVice", "What's new in PxeVice", "You have PxeVice " + Cli.Version + ". The newest version is first.", ReleaseNotes.Changelog))
            {
                if (owner == null) d.ShowDialog(); else d.ShowDialog(owner);
            }
        }

        // The version after the one in use, for the pages of a screenshot.
        static string DemoVersion()
        {
            string[] p = Cli.Version.Split('.');
            int minor;
            if (p.Length >= 2 && int.TryParse(p[1], NumberStyles.None, CultureInfo.InvariantCulture, out minor)) return p[0] + "." + (minor + 1).ToString(CultureInfo.InvariantCulture) + ".0";
            return "9.0.0";
        }

        const string DemoNotes =
            "### What's new\n\n"
            + "- **Update window**: five steps and a bar, and when something fails, Retry, Show the log and Release page\n"
            + "- **What's new** in the Help menu and in Settings > Updates\n"
            + "- The check for a new version runs when PxeVice opens and then every 6 hours, and the Overview shows the answer\n"
            + "- A new version is installed only after its checksum was checked twice\n\n"
            + "### Fixed\n\n"
            + "- A release that is still being published is not offered; PxeVice asks again at the next check\n"
            + "- See the [changelog](https://github.com/Baldissera88/PxeVice/blob/main/CHANGELOG.md) for the rest";

        public static UpdateInfo DemoInfo()
        {
            UpdateInfo r = new UpdateInfo();
            r.Latest = DemoVersion();
            r.Newer = true;
            r.Url = Updater.ReleasesUrl + "/tag/v" + r.Latest;
            r.MsiUrl = Updater.ReleasesUrl + "/download/v" + r.Latest + "/PxeVice.msi";
            r.ExeUrl = Updater.ReleasesUrl + "/download/v" + r.Latest + "/PxeVice.exe";
            r.SumsUrl = Updater.ReleasesUrl + "/download/v" + r.Latest + "/SHA256SUMS.txt";
            r.CheckedUtc = DateTime.UtcNow.AddMinutes(-3);
            r.Notes = DemoNotes;
            return r;
        }

        // The windows of this part for --shot with --page: "update" (the update window at the step given with --select, or "failed"),
        // "updatenotes" (the question before an install) and "whatsnew". Null for any other page.
        public static Form ShotPage(string page, Theme t, string select)
        {
            UpdateInfo demo = DemoInfo();
            if (page == "whatsnew")
                return new NotesForm(t, "What's new in PxeVice", "What's new in PxeVice", "You have PxeVice " + Cli.Version + ". The newest version is first.", ReleaseNotes.Changelog);
            if (page == "updatenotes")
            {
                // A screenshot shows Install, which is off until it is turned on in Settings.
                Func<string, string> real = Updater.GetPref;
                Updater.GetPref = delegate (string n) { return n == "UpdateInstall" ? "1" : real(n); };
                return new UpdateDialog(t, demo);
            }
            if (page == "update")
            {
                string sel = (select ?? "installing").ToLowerInvariant();
                bool fail = sel == "failed" || sel == "failed-exe";
                bool msi = sel != "failed-exe";
                UpdateStep step = UpdateStep.Installing;
                foreach (UpdateStep s in Enum.GetValues(typeof(UpdateStep))) if (s.ToString().ToLowerInvariant() == sel) step = s;
                UpdaterForm f = new UpdaterForm(demo.Latest, t, false, msi);
                f.Load += delegate
                {
                    string text = UpdateSteps.Text(step, demo.Latest, msi);
                    if (step == UpdateStep.Downloading) text = text.TrimEnd('\u2026') + "\u2026 42 %";
                    f.ShowStep(step, text, step == UpdateStep.Downloading ? 42 : -1);
                    if (!fail) return;
                    string log = @"C:\Users\ada\AppData\Local\PxeVice\Updates\PxeVice-update-" + demo.Latest + @"\install.log";
                    f.ShowStep(UpdateStep.Installing, UpdateSteps.Text(UpdateStep.Installing, demo.Latest, msi));
                    f.ShowProblem(msi ? UpdateJob.ExitProblem(1603, log) : "PxeVice could not replace C:\\Program Files\\PxeVice\\PxeVice.exe: The process cannot access the file because it is being used by another process.\r\n\r\nThe new version is in C:\\Users\\ada\\AppData\\Local\\PxeVice\\Updates\\PxeVice-update-" + demo.Latest + "\\PxeVice.exe. Copy it there yourself.", msi ? log : null);
                };
                return f;
            }
            return null;
        }
    }

    public sealed partial class MainForm
    {
        System.Windows.Forms.Timer updateTimer;
        bool installingUpdate;
        string offeredVersion;
        // Set by the worker before it closes the update window when the helper took over, so it is never read too early.
        volatile bool updateHandedOff;

        void UiLater(MethodInvoker a)
        {
            try { if (!IsDisposed && IsHandleCreated) BeginInvoke(a); }
            catch (InvalidOperationException) { }
        }

        // Right after the window is shown (FirstCheckAfter is zero), then every 6 hours while PxeVice is open. Called when the window
        // was shown, and not for --demo or --shot. The gates are set in the constructor, so Check for updates now is gated in the
        // demo too. The question to GitHub and the reading of the device run on a worker thread, so the start is not slower.
        void StartUpdateCheck()
        {
            Updater.CleanUp(Program.Location);
            UpdateHost.Install = delegate (UpdateInfo r) { UiLater(delegate { InstallUpdate(r, true); }); };
            UpdateHost.CheckNow = delegate { CheckUpdatesNow(); };
            CheckInstalledVersion();
            updateTimer = new System.Windows.Forms.Timer();
            updateTimer.Interval = Math.Max(1, (int)Updater.FirstCheckAfter.TotalMilliseconds);
            updateTimer.Tick += Safe.Wrap(delegate
            {
                updateTimer.Interval = (int)Updater.CheckEvery.TotalMilliseconds;
                // The first check shows Checking on the card, the ones after it change the card only when they have an answer.
                if (!installingUpdate) CheckForCard(!firstCheckDone, false, null);
                firstCheckDone = true;
            });
            updateTimer.Start();
        }

        bool firstCheckDone;

        // An install was started before this start: say so when it did not change the version.
        void CheckInstalledVersion()
        {
            string expected = Updater.GetPref(Updater.ExpectedPref);
            if (string.IsNullOrEmpty(expected)) return;
            Updater.SetPref(Updater.ExpectedPref, null);
            string still = Updater.NotInstalled(expected, Cli.Version);
            if (still == null) { UsageCounter.Add("update_installed"); return; }
            System.Windows.Forms.Timer once = new System.Windows.Forms.Timer();
            once.Interval = 1500;
            once.Tick += Safe.Wrap(delegate
            {
                once.Stop();
                once.Dispose();
                if (IsDisposed) return;
                if (MessageBox.Show(this, still + "\r\n\r\nOpen the release page?", "Update PxeVice", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                    UpdateHost.OpenRelease(Updater.ReleasesUrl);
            });
            once.Start();
        }

        // A check ended. manual: it was asked for, so the answer is always said.
        void UpdateChecked(UpdateInfo r, bool manual)
        {
            if (r == null) return;
            if (r.Error != null) { if (manual) Status(r.Error); return; }
            if (!r.Newer)
            {
                if (manual) Status("PxeVice " + Cli.Version + " is up to date.");
                return;
            }
            // Say it once for each version in a run, unless it was asked for.
            if (!manual && offeredVersion == r.Latest) return;
            offeredVersion = r.Latest;
            // Do not take the place of a message about a reset that is waiting.
            if (banner.Visible && bannerAction != "Update") { Status("PxeVice " + r.Latest + " is available. Help > Check for updates now shows it."); return; }
            Banner("PxeVice " + r.Latest + " is available. You have " + Cli.Version + ".", false, "Update");
        }

        void CheckUpdatesNow()
        {
            string blocked = Updater.CheckBlocked;
            if (blocked != null) { Status(blocked); return; }
            Status("Asking GitHub\u2026");
            CheckForCard(true, true, null);
        }

        // Asks GitHub on a worker thread and shows the answer on the version card. showChecking: the card says Checking meanwhile.
        // manual: the answer is said in the status bar too. then runs on the window's thread with the answer, when there is one.
        void CheckForCard(bool showChecking, bool manual, Action<UpdateInfo> then)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    if (Updater.CheckBlockKind != UpdateBlock.None)
                    {
                        SetCard(UpdateHost.CardFor(null));
                        return;
                    }
                    if (showChecking) SetCard(UpdateHost.CardFor(null));
                    UpdateInfo r = Updater.Check();
                    VersionCard done = UpdateHost.CardFor(r);
                    UiLater(delegate
                    {
                        ShowCard(done);
                        UpdateChecked(r, manual);
                        if (then != null) then(r);
                    });
                }
                catch (Exception ex) { UiLater(delegate { Safe.Say("The update check failed: " + ex.Message); }); }
            });
        }

        void SetCard(VersionCard c)
        {
            UiLater(delegate { ShowCard(c); });
        }

        void ShowCard(VersionCard c)
        {
            UpdateHost.Card = c;
            overview.ShowVersion(c, CardClicked);
            if (UpdateHost.CardChanged != null) UpdateHost.CardChanged();
        }

        // A button of the version card.
        void CardClicked(CardButton b)
        {
            switch (b)
            {
                case CardButton.Install: InstallFromCard(); break;
                case CardButton.WhatsNew: ShowWhatsNew(); break;
                case CardButton.ReleasePage:
                    UpdateInfo last = Updater.Last;
                    UpdateHost.OpenRelease(last != null && last.Newer ? last.Url : Updater.ReleasesUrl);
                    break;
                default: CheckUpdatesNow(); break;
            }
        }

        // Install on the card looks at the release again first, so that a card that is hours old never installs an old answer.
        void InstallFromCard()
        {
            string blocked = Updater.CheckBlocked;
            if (blocked != null) { Status(blocked); return; }
            Status("Asking GitHub\u2026");
            CheckForCard(true, false, delegate (UpdateInfo r)
            {
                if (r.Error != null) Status(r.Error);
                else if (!r.Newer) Status("PxeVice " + Cli.Version + " is up to date.");
                else InstallUpdate(r, false);
            });
        }

        // --demo and --shot: the card says a made-up answer, and nothing is asked. --select picks it for a picture.
        void ShowDemoCard()
        {
            bool shot = Program.Start.Shot != null;
            ShowCard(UpdateHost.DemoCard(shot ? Program.Start.Select : null, shot));
        }

        // The Update button of the banner.
        void ShowUpdate()
        {
            UpdateInfo r = Updater.Last;
            if (r == null || !r.Newer) return;
            InstallUpdate(r, false);
        }

        // The machine that is selected, for the new PxeVice to select again, or null when none or several are.
        string SelectedMachineName()
        {
            List<Machine> pick = machines.SelectedItems;
            return pick != null && pick.Count == 1 ? pick[0].Name : null;
        }

        // Asks (unless the question was answered already), then downloads, checks and hands over to the helper that installs.
        void InstallUpdate(UpdateInfo r, bool asked)
        {
            if (r == null || installingUpdate) return;
            bool installed = Updater.IsInstalled(Program.Location);
            if (!asked && !UpdateHost.Choose(this, theme, r)) return;
            if (!Updater.CanInstall(r, installed))
            {
                UpdateHost.OpenRelease(r.Url);
                return;
            }
            string why = UpdateWaits();
            if (why != null)
            {
                MessageBox.Show(this, "PxeVice " + r.Latest + " is available. " + why, "Update PxeVice", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            installingUpdate = true;
            string[] reopen = Updater.ReopenArgs(SelectedMachineName());
            updateHandedOff = false;
            // The update window of PxeVice itself shows the download and the check. The helper that closes PxeVice, installs and
            // starts it again shows the same window, so that it looks like one.
            using (UpdaterForm f = new UpdaterForm(r.Latest, theme, true, installed))
            {
                f.Shown += delegate
                {
                    ThreadPool.QueueUserWorkItem(delegate { RunUpdate(r, installed, reopen, f); });
                };
                f.ShowDialog(this);
            }
            installingUpdate = false;
            if (updateHandedOff)
            {
                Updater.HandedOff = true;
                Hide();
                Close();
                return;
            }
            Status("PxeVice " + r.Latest + " is available.");
        }

        // Why the update cannot start now, or null. The update waits while a reset runs.
        string UpdateWaits()
        {
            if (ResetRunning) return "A reset is running, and the update would stop it. Try again when it has finished.";
            return Updater.InstallBlocked;
        }

        // On a worker thread: downloads and checks, with Retry and the release page when it fails, then starts the helper and waits
        // until the helper's window is up. Sets updateHandedOff when the helper took over, before the window is closed.
        void RunUpdate(UpdateInfo r, bool installed, string[] reopen, UpdaterForm f)
        {
            while (true)
            {
                string file = null, hash = null, err = null;
                Process helper = null;
                try
                {
                    file = Updater.Prepare(r, installed, delegate (UpdateStep step, int pct)
                    {
                        string text = UpdateSteps.Text(step, r.Latest, installed);
                        if (pct > 0 && pct < 100) text = text.TrimEnd('\u2026') + "\u2026 " + pct + " %";
                        f.Step(step, text);
                        if (step == UpdateStep.Downloading && pct >= 0) f.Progress(pct);
                        UiLater(delegate { Status(step == UpdateStep.Downloading ? "Downloading PxeVice " + r.Latest + "\u2026" + (pct > 0 ? " " + pct + " %" : "") : "Checking PxeVice " + r.Latest + "\u2026"); });
                    }, delegate { return f.Cancelled; }, out hash);
                    // Closed during the check: nothing is installed. After this the window cannot be closed until the helper is up.
                    if (!f.Lock()) throw new OperationCanceledException();
                    f.Step(UpdateStep.Closing, UpdateSteps.Text(UpdateStep.Closing, r.Latest, installed));
                    UiLater(delegate { Status("Installing PxeVice " + r.Latest + "\u2026"); });
                    Updater.SetPref(Updater.ExpectedPref, r.Latest);
                    helper = Updater.Launch(file, hash, reopen, Program.Location);
                }
                catch (OperationCanceledException) { f.Finish(); return; }
                catch (Exception ex) { err = ex.Message; }
                if (err == null)
                {
                    // The helper shows its window at the place of this one. This one goes when that one is up.
                    for (int i = 0; i < 50 && helper != null; i++)
                    {
                        try { helper.Refresh(); if (helper.MainWindowHandle != IntPtr.Zero || helper.HasExited) break; }
                        catch (Exception) { break; }
                        Thread.Sleep(100);
                    }
                    if (helper != null) helper.Dispose();
                    updateHandedOff = true;
                    f.Finish();
                    return;
                }
                Updater.SetPref(Updater.ExpectedPref, null);
                f.Unlock();
                UpdateChoice c = f.Failed("PxeVice " + r.Latest + " could not be installed automatically.\r\n\r\n" + err, null);
                if (c == UpdateChoice.Retry) continue;
                if (c == UpdateChoice.ReleasePage) UiLater(delegate { UpdateHost.OpenRelease(r.Url); });
                f.Finish();
                return;
            }
        }

        // What's new, from Help, Settings and the command palette.
        partial void ShowWhatsNew()
        {
            UpdateHost.ShowNotes(this, theme);
        }

        partial void HelpMenuUpdate(ContextMenuStrip m)
        {
            Menus.Add(m, "What's new in PxeVice\u2026", delegate { ShowWhatsNew(); });
            Menus.Add(m, "Check for updates now", delegate { CheckUpdatesNow(); });
        }

        partial void PaletteUpdate(List<CommandEntry> l)
        {
            UpdateInfo r = Updater.Last;
            if (r != null && r.Newer)
            {
                CommandEntry up = new CommandEntry();
                up.Group = CommandGroups.Actions;
                up.Title = "Update PxeVice to " + r.Latest;
                up.Detail = "You have " + Cli.Version + ". Shows what is new first.";
                up.Keywords = "install new version release github";
                up.Glyph = Glyphs3.Play;
                up.Run = delegate { ShowUpdate(); };
                l.Add(up);
            }
            CommandEntry check = new CommandEntry();
            check.Group = CommandGroups.Help;
            check.Title = "Check for updates now";
            check.Detail = "Ask GitHub for the latest PxeVice.";
            check.Keywords = "update new version release github";
            check.Glyph = Glyphs.Refresh;
            check.Run = delegate { CheckUpdatesNow(); };
            l.Add(check);
            CommandEntry news = new CommandEntry();
            news.Group = CommandGroups.Help;
            news.Title = "What's new in PxeVice";
            news.Detail = "What changed in the newest versions.";
            news.Keywords = "changelog release notes versions changes";
            news.Glyph = Glyphs.Log;
            news.Run = delegate { ShowWhatsNew(); };
            l.Add(news);
        }
    }
}
