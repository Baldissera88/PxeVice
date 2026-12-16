namespace PxeVice
{
    using System;
    using System.Collections.Generic;
    using System.Windows.Forms;

    // The Watch window in the main window: alerts for new PXE boots, the tray icon, and the small window.
    public sealed partial class MainForm
    {
        WatchForm watchForm;
        WatchTray watchTray;
        readonly AlertThrottle alertGate = new AlertThrottle();
        BootAlerts bootAlerts = new BootAlerts();
        readonly List<AwaitedMachine> awaitedAtRead = new List<AwaitedMachine>();
        System.Windows.Forms.Timer watchTick;
        bool watchPaused, watchWindowMode;
        // Opening the Watch window turned Watch on: closing it turns it off again. Watch that was on before stays on.
        bool watchWindowTurnedOn;
        int tallyBoots, tallyServed, tallyNot;
        DateTime tallySince = DateTime.Now;
        WatchOptions wopts = new WatchOptions();
        int woptsAt;

        WatchOptions WatchOpts()
        {
            int now = Environment.TickCount;
            if (woptsAt == 0 || now - woptsAt > 1000 || now - woptsAt < 0)
            {
                wopts = WatchOptions.Load(new PrefsSettingStore());
                woptsAt = now == 0 ? 1 : now;
            }
            return wopts;
        }

        void InitWatchHost()
        {
            if (watchTick != null) return;
            watchTick = new System.Windows.Forms.Timer();
            watchTick.Interval = 1000;
            watchTick.Tick += Safe.Wrap(delegate { WatchTick(); });
        }

        string WatchName(PxeRequest r)
        {
            string n = RequestName(r);
            return n == "Unknown computer" ? null : n;
        }

        // Remembers the machines that wait for a PXE boot, before the read: the read takes them off the list when they came.
        void SnapshotAwaited()
        {
            awaitedAtRead.Clear();
            foreach (Awaited a in awaiting)
            {
                AwaitedMachine m = new AwaitedMachine();
                m.Name = a.Name;
                m.Mac = a.Mac;
                m.Guid = a.Guid;
                m.Since = a.Since;
                awaitedAtRead.Add(m);
            }
        }

        // Watch was turned on or off.
        void OpsWatchChanged(bool on)
        {
            InitWatchHost();
            if (on)
            {
                UsageCounter.Add("watch");
                bootAlerts = new BootAlerts();
                alertGate.Reset();
                watchPaused = false;
                tallyBoots = tallyServed = tallyNot = 0;
                tallySince = DateTime.Now;
                // What the site already holds is the starting point, not news.
                if (data != null) bootAlerts.Next(data.Requests, null, WatchOpts(), WatchName);
                watchTick.Start();
                EnsureTray();
                RefreshWatchWindow();
            }
            else
            {
                watchTick.Stop();
                watchWindowMode = false;
                watchWindowTurnedOn = false;
                if (watchForm != null && watchForm.Visible) watchForm.Hide();
                DropTray();
            }
        }

        // After a read: the new PXE boots count, and the ones that matter raise an alert.
        void WatchAfterBind(SiteData d)
        {
            if (!watching || d == null) return;
            WatchOptions o = WatchOpts();
            BootNews news = bootAlerts.Next(d.Requests, awaitedAtRead, o, WatchName);
            tallyBoots += news.Boots;
            tallyServed += news.Served;
            tallyNot += news.NotServiced;
            if (!watchPaused)
                foreach (BootAlert a in news.Alerts)
                {
                    AlertDecision dec = alertGate.Offer(DateTime.Now, a.Kind, a.Title, a.Text);
                    if (dec.Show) Balloon(dec);
                }
            RefreshWatchWindow();
        }

        void Balloon(AlertDecision d)
        {
            if (!d.Show) return;
            if (watchTray != null) watchTray.Balloon(d.Title, d.Text, d.Kind != WatchKinds.Served);
            if (WatchOpts().Sound)
            {
                try { System.Media.SystemSounds.Asterisk.Play(); } catch (Exception) { }
            }
        }

        void WatchTick()
        {
            if (!watching) return;
            EnsureTray();
            AlertDecision d = alertGate.Tick(DateTime.Now);
            if (d.Show) Balloon(d);
            if (watchForm != null && watchForm.Visible)
            {
                if (!ReferenceEquals(watchForm.CurrentTheme, theme)) { watchForm.ApplyTheme(theme); if (watchTray != null) watchTray.ApplyTheme(theme); }
                RefreshWatchWindow();
            }
        }

        // The icon is there while watching with the window, or when the tray is turned on. Balloons need it.
        void EnsureTray()
        {
            bool need = watching && (watchWindowMode || WatchOpts().Tray);
            if (need && watchTray == null)
            {
                try
                {
                    watchTray = new WatchTray(theme, watchPaused);
                    watchTray.ShowPxeVice += delegate { ShowMainWindow(); };
                    watchTray.ShowWatch += delegate { ShowWatchWindow(); };
                    watchTray.PauseToggled += delegate { watchPaused = !watchPaused; watchTray.SetPaused(watchPaused); RefreshWatchWindow(); };
                    watchTray.StopRequested += delegate { SetWatch(false); };
                    watchTray.BalloonClicked += delegate { ShowMainWindow(); SelectTab(TabRequests); };
                }
                catch (Exception) { watchTray = null; }
            }
            else if (!need && watchTray != null) DropTray();
        }

        void DropTray()
        {
            if (watchTray == null) return;
            watchTray.Dispose();
            watchTray = null;
        }

        void ShowMainWindow()
        {
            if (!Visible) Show();
            ShowInTaskbar = true;
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate();
        }

        void ToggleWatchWindow()
        {
            if (watchForm != null && watchForm.Visible) { CloseWatchWindow(); return; }
            ShowWatchWindow();
        }

        // Opening the window turns Watch on.
        void ShowWatchWindow()
        {
            InitWatchHost();
            if (!watching)
            {
                SetWatch(true);
                watchWindowTurnedOn = true;
            }
            watchWindowMode = true;
            EnsureTray();
            if (watchForm == null || watchForm.IsDisposed)
            {
                UsageCounter.Add("watch_window");
                watchForm = new WatchForm(theme);
                watchForm.OpenRequested += delegate (object s, EventArgs e) { OpenFromWatch(s as WatchRow); };
                watchForm.StopRequested += delegate { SetWatch(false); };
                watchForm.CloseRequested += delegate { WatchWindowClosed(); };
            }
            watchForm.ApplyTheme(theme);
            RefreshWatchWindow();
            if (!watchForm.Visible) watchForm.Show();
            watchForm.Activate();
        }

        void CloseWatchWindow()
        {
            if (watchForm != null) watchForm.Close();
        }

        // The person closed the window: PxeVice stops watching only when the window had turned Watch on, and the tray does not keep it.
        void WatchWindowClosed()
        {
            watchWindowMode = false;
            bool turnedOn = watchWindowTurnedOn;
            watchWindowTurnedOn = false;
            if (WatchWindowRule.StopsWatch(watching, WatchOpts().Tray, turnedOn)) SetWatch(false);
            else EnsureTray();
        }

        void OpenFromWatch(WatchRow row)
        {
            ShowMainWindow();
            SelectTab(TabRequests);
            if (row == null || data == null) return;
            foreach (PxeRequest r in data.Requests)
                if (r.Utc.HasValue && r.Utc.Value == row.Utc && (r.Server ?? "") == row.Server && (r.Served ? "Offered " + r.OfferId : r.Result) == row.Result) { requests.Select(r); break; }
        }

        void RefreshWatchWindow()
        {
            string tip = "PxeVice Watch window: " + tallyNot + " not serviced, " + tallyServed + " served" + (watchPaused ? " (paused)" : "");
            if (watchTray != null) watchTray.SetText(tip);
            if (watchForm == null || watchForm.IsDisposed || !watchForm.Visible) return;
            WatchView v = watchForm.View;
            List<PxeRequest> list = data != null ? data.Requests : new List<PxeRequest>();
            DateTime now = DateTime.UtcNow;
            v.Hour = WatchData.Hour(list, now);
            v.HourEnd = now.ToLocalTime();
            v.Rows = WatchData.Newest(list, WatchOptions.MaxRows, WatchName);
            v.RowsWanted = WatchOpts().Rows;
            v.Boots = tallyBoots;
            v.Served = tallyServed;
            v.NotServiced = tallyNot;
            v.Since = tallySince;
            v.Paused = watchPaused;
            SiteInfo info = site != null ? site.Info : null;
            v.Names = info == null ? "" : info.SiteCode + " on " + info.SiteServer + ", " + info.PxeServers.Count + (info.PxeServers.Count == 1 ? " PXE point" : " PXE points");
            v.Invalidate();
        }

        // --watch: the main window starts minimised and the Watch window opens.
        void WatchAtStart()
        {
            if (!Program.Start.Watch || Program.Start.Shot != null) return;
            WindowState = FormWindowState.Minimized;
            ShowWatchWindow();
        }

        void StopWatchHost()
        {
            if (watchTick != null) { watchTick.Stop(); watchTick.Dispose(); watchTick = null; }
            DropTray();
            if (watchForm != null) { watchForm.Quit = true; watchForm.Close(); watchForm.Dispose(); watchForm = null; }
        }

        // A picture of the Watch window for --page watch: the demo data, with made-up counts.
        public Form ShotWatchWindow()
        {
            tallyBoots = 6; tallyServed = 4; tallyNot = 2;
            tallySince = DateTime.Now.AddMinutes(-18);
            watchForm = new WatchForm(theme);
            watchForm.StartPosition = FormStartPosition.Manual;
            watching = true;
            watchForm.Opacity = 1;
            watchForm.Shown += delegate { RefreshWatchWindow(); };
            return watchForm;
        }
    }
}
