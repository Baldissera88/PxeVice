namespace PxeVice
{
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using System.Threading;
    using System.Windows.Forms;

    // The new layout: one window, one set of state, two chromes. In the new layout the classic header and tabs are hidden
    // and the sidebar and the top bar show. The lists, the search, the history and the reads are the same objects in both
    // layouts, so nothing is read again when the layout or the page changes.
    public sealed partial class MainForm
    {
        ShellSidebar sidebar;
        ShellTopBar topBar;
        ShellContext shellCtx;
        // The layout a policy fixes ("classic" or "new"), or null.
        string layoutPolicy;
        bool newLayout, sidebarFolded;
        // Ctrl+B opened the sidebar in a narrow window (this session only; the saved choice is for wide windows).
        bool openedNarrow;
        readonly Dictionary<string, IShellPage> shellPages = new Dictionary<string, IShellPage>();
        // The views of the pages that are not one of the five classic lists: Health and Settings.
        readonly List<Control> pageViews = new List<Control>();
        // The page of the new layout that is shown, and its id; null in the classic layout.
        IShellPage activePage;
        string activeId;
        Action<List<HealthItem>, string> healthWaiting;

        // The sidebar and the top bar are made hidden, and shown only when the layout choice says new.
        void BuildShell()
        {
            layoutPolicy = LayoutChoice.FromPolicy();
            sidebarFolded = Program.Start.Fold || Prefs.GetBool("SidebarFolded", false);
            sidebar = new ShellSidebar();
            sidebar.Visible = false;
            topBar = new ShellTopBar(search, delegate { return theme; });
            topBar.Visible = false;
            topBar.Back.Click += Safe.Wrap(delegate { GoBack(); });
            topBar.Forward.Click += Safe.Wrap(delegate { GoForward(); });
            topBar.Commands.Click += Safe.Wrap(delegate { TogglePalette(); });
            topBar.SiteDrop.Click += Safe.Wrap(delegate { SiteMenu(topBar.SiteDrop, new Point(0, topBar.SiteDrop.Height)); });
            topBar.Range.Chosen = SetRangeHours;
            topBar.ModeChanged += delegate { ApplyButtonLabels(); };
            // Added last, so they are docked first: the sidebar on the full height, the top bar right of it.
            Controls.Add(topBar);
            Controls.Add(sidebar);
            themed.Add(sidebar);
            themed.Add(topBar);
            sidebar.Picked += delegate (string id) { Safe.Run(delegate { SidebarPicked(id); }); };
            Resize += delegate { FitSidebar(); };
            shellCtx = new ShellContext();
            shellCtx.Theme = delegate { return theme; };
            shellCtx.Go = delegate (string id, string state) { ShowShellPage(id, state, true); };
            shellCtx.Status = delegate (string text) { Status(text); };
            shellCtx.IsDemo = delegate { return demo || Program.Start.Shot != null; };
            shellCtx.Data = delegate { return data; };
            shellCtx.Site = delegate { return site; };
            shellCtx.OnUi = delegate (Action a) { try { BeginInvoke((MethodInvoker)delegate { Safe.Run(a); }); } catch (Exception) { } };
        }

        // After the window is built: the layout the choice, the policy and --layout say.
        void StartLayout()
        {
            string choice = LayoutChoice.Resolve(layoutPolicy, Prefs.Get(LayoutChoice.PrefKey, null), Program.Start.Layout, Program.Start.Shot != null);
            if (choice != LayoutChoice.New) { SetLayoutButton(); return; }
            ShowNewChrome(true);
            nav.Clear();
            ShowShellPage(ShellPages.Overview, null, true);
        }

        void ApplyShellTheme()
        {
            sidebar.ApplyTheme(theme);
            topBar.ApplyTheme(theme);
            foreach (KeyValuePair<string, IShellPage> p in shellPages) p.Value.ApplyTheme(theme);
            if (palette != null) palette.ApplyTheme(theme);
        }

        // ---------- chrome ----------

        // Only the chrome: the header, the tabs and the filter bar go, the sidebar and the top bar come, and the buttons
        // and the search box move into the top bar. What fills the window is not touched.
        // In the new layout the chips wrap onto a second row when the page is narrow, so none is cut off.
        bool fittingChips;
        void FitChips()
        {
            if (!newLayout || fittingChips || chips.Width <= 0) return;
            fittingChips = true;
            try
            {
                int h = chips.GetPreferredSize(new Size(chips.Width, 0)).Height;
                h = Math.Max(h, Dpi.S(78));
                if (chips.Height != h) chips.Height = h;
            }
            finally { fittingChips = false; }
        }

        void ShowNewChrome(bool toNew)
        {
            if (newLayout == toNew && sidebar.Visible == toNew) return;
            newLayout = toNew;
            AboutDialog.LayoutKeys = toNew;
            Wording.NewLayout = toNew;
            machines.Fluid = requests.Fluid = flags.Fluid = activity.Fluid = toNew;
            SuspendLayout();
            try
            {
                if (toNew)
                {
                    foreach (FlatButton b in new FlatButton[] { bWatch, bRefresh, bReset, bExport, bTheme }) toolbar.Controls.Remove(b);
                    topBar.Take(bWatch, bRefresh, bReset, bExport, bTheme);
                    filtersFlow.Controls.Remove(search);
                    topBar.Search.Hold();
                    chips.WrapContents = true;
                    FitChips();
                }
                else
                {
                    topBar.Search.Release();
                    topBar.GiveBack();
                    filtersFlow.Controls.Add(search);
                    filtersFlow.Controls.SetChildIndex(search, 0);
                    search.Width = Dpi.S(360);
                    search.Margin = new Padding(0, Dpi.S(6), Dpi.S(10), 0);
                    foreach (FlatButton b in new FlatButton[] { bWatch, bRefresh, bReset, bExport, bTheme }) toolbar.Controls.Add(b);
                    // The buttons are in the order of headerButtons again.
                    for (int i = 0; i < headerButtons.Length; i++) toolbar.Controls.SetChildIndex(headerButtons[i], i);
                    chips.WrapContents = false;
                    chips.Height = Dpi.S(78);
                    chips.Visible = true;
                }
                header.Visible = !toNew;
                tabs.Visible = !toNew;
                filtersBar.Visible = !toNew;
                sidebar.Visible = toNew;
                topBar.Visible = toNew;
                if (toNew) chips.Visible = false;
            }
            finally { ResumeLayout(true); }
            ApplyButtonLabels();
            SetLayoutButton();
            if (toNew) FitSidebar();
            else FitHeader();
            ApplyTheme();
        }

        // The buttons keep their words in the classic header and in a wide top bar; a narrow top bar shows only icons.
        void ApplyButtonLabels()
        {
            bool icons = Fonts.Icons != null;
            bool labels = !newLayout || topBar.Mode == TopBarFit.Full || !icons;
            bRefresh.Text = labels ? "Refresh" : "";
            bWatch.Text = labels ? (watching ? "Watching" : "Watch") : "";
            bReset.Text = labels ? "Reset" : "";
            bExport.Text = labels ? "Export" : "";
            bTheme.Text = icons ? "" : "Theme";
            bRefresh.AccessibleName = "Refresh";
            bWatch.AccessibleName = "Watch";
            bReset.AccessibleName = "Reset";
            bExport.AccessibleName = "Export";
            bTheme.AccessibleName = "Theme";
            foreach (FlatButton b in new FlatButton[] { bRefresh, bWatch, bReset, bExport, bTheme }) b.AutoWidth();
            if (topBar != null) topBar.Refit();
        }

        void SetLayoutButton()
        {
            overview.SetLayoutButton(newLayout ? "Classic layout" : "New layout", LayoutChoice.CanSwitch(layoutPolicy));
        }

        // Narrower than 1000 px, the sidebar folds by itself. Wider, it follows the saved choice.
        void FitSidebar()
        {
            if (sidebar == null || !newLayout) return;
            sidebar.Folded = ShellFold.ShouldFold(ClientSize.Width, sidebarFolded, Dpi.Scale, openedNarrow);
        }

        // Ctrl+B and Fold to icons work at every width: in a narrow window they open or close the folded sidebar for this
        // session, in a wide one they change the saved choice.
        void ToggleSidebar()
        {
            if (!newLayout) return;
            if (ShellFold.IsNarrow(ClientSize.Width, Dpi.Scale)) openedNarrow = !openedNarrow;
            else
            {
                sidebarFolded = !sidebar.Folded;
                Prefs.SetBool("SidebarFolded", sidebarFolded);
            }
            FitSidebar();
        }

        void SidebarPicked(string id)
        {
            if (ShellPages.Is(id))
            {
                ShowShellPage(id, null, true);
                if (activePage != null) activePage.FocusFirst();
                return;
            }
            Rectangle r = sidebar.BoundsOf(id);
            Point at = new Point(r.Right + Dpi.S(4), r.Top);
            switch (id)
            {
                case ShellSidebar.Tools: ToolsMenu().Show(sidebar, at); break;
                case ShellSidebar.PxeLog: PxeLogMenu(null, sidebar, at); break;
                case ShellSidebar.WatchWindow: OpenWatchWindow(); break;
                case ShellSidebar.ActivityLog: OpenInLogVice(ActivityLog.FilePath); break;
                case ShellSidebar.Help: HelpMenu(sidebar, at); break;
                case ShellSidebar.Fold: ToggleSidebar(); break;
            }
        }

        // The tools in one menu, when the sidebar is too low to list them.
        ContextMenuStrip ToolsMenu()
        {
            ContextMenuStrip m = Menus.New(theme);
            Menus.Add(m, "SMSPXE.log in LogVice…   Ctrl+L", delegate { PxeLogMenuHere(); });
            Menus.Add(m, "Watch window   Ctrl+Shift+W", delegate { OpenWatchWindow(); });
            Menus.Add(m, "Activity log in LogVice", delegate { OpenInLogVice(ActivityLog.FilePath); });
            return m;
        }

        // The Watch window is made by the operations part, which answers Ctrl+Shift+W.
        void OpenWatchWindow()
        {
            bool handled = false;
            OpsKey(Keys.Control | Keys.Shift | Keys.W, ref handled);
            if (!handled) Status("The Watch window is not in this version of PxeVice.");
        }

        // ---------- switching the layout ----------

        // Always through BeginInvoke from a page or a settings handler, never on the stack of one.
        void SetLayoutLater(bool toNew, bool save)
        {
            try { BeginInvoke((MethodInvoker)delegate { Safe.Run(delegate { SetLayout(toNew, save); }); }); }
            catch (Exception) { }
        }

        // Switches the layout without a restart. The lists, the history, the reads and the timers are the same in both, so
        // nothing is read again.
        void SetLayout(bool toNew, bool save)
        {
            if (!LayoutChoice.CanSwitch(layoutPolicy)) return;
            if (save) Prefs.Set(LayoutChoice.PrefKey, toNew ? LayoutChoice.New : LayoutChoice.Classic);
            if (toNew == newLayout) return;
            int tab = CurrentTab();
            if (toNew) UsageCounter.Add("layout_new");
            if (activePage != null) { Visited(); LeaveActive(); }
            ShowNewChrome(toNew);
            if (toNew)
            {
                ShowShellPage(ShellPages.NewPageOf(tab < 0 ? TabOverview : tab), null, true);
            }
            else
            {
                activePage = null;
                activeId = null;
                foreach (Control v in pageViews) v.Visible = false;
                chips.Visible = true;
                int want = tab < 0 ? TabOverview : tab;
                int before = tabs.Selected;
                tabs.Selected = want;
                if (before == want) ShowView();
                Visited();
            }
            Status(toNew ? "New layout. Switch back with Classic layout on the Overview or in the Help menu." : "Classic layout.");
            Invalidate(true);
        }

        // The user changed the saved layout in Settings (or imported or reset it) while it was open: the window follows.
        void LayoutMayHaveChanged(string before)
        {
            if (!LayoutChoice.CanSwitch(layoutPolicy)) return;
            string now = Prefs.Get(LayoutChoice.PrefKey, null);
            if (string.Equals(before ?? "", now ?? "", StringComparison.Ordinal)) return;
            string want = LayoutChoice.Picked(newLayout ? LayoutChoice.New : LayoutChoice.Classic, now);
            if (want != null) SetLayoutLater(want == LayoutChoice.New, false);
        }

        // The Appearance subject changes the layout and the sidebar. Settings may also be wired by another part.
        void WireLayout(SettingsDialog d, bool embedded)
        {
            string before = Prefs.Get(LayoutChoice.PrefKey, null);
            d.SidebarChanged += delegate
            {
                sidebarFolded = Prefs.GetBool("SidebarFolded", false);
                FitSidebar();
            };
            // In the page the layout changes at once. The window of the classic layout changes it when it closes.
            if (embedded) d.LayoutChanged += delegate { LayoutMayHaveChanged(before); before = Prefs.Get(LayoutChoice.PrefKey, null); };
        }

        // ---------- pages ----------

        IShellPage PageFor(string id)
        {
            IShellPage p;
            if (shellPages.TryGetValue(id, out p)) return p;
            switch (id)
            {
                case ShellPages.Overview: p = new V3ViewPage(id, views[TabOverview], null, true, delegate { return null; }, delegate { overview.Focus(); }); break;
                case ShellPages.Machines: p = new V3ViewPage(id, views[TabMachines], chips, false, MachinesState, delegate { machines.Grid.Focus(); }); break;
                case ShellPages.Boots: p = new V3ViewPage(id, views[TabRequests], null, true, BootsState, delegate { requests.Grid.Focus(); }); break;
                case ShellPages.Flags: p = new V3ViewPage(id, views[TabFlags], null, false, delegate { return null; }, delegate { flags.Grid.Focus(); }); break;
                case ShellPages.Activity: p = new V3ViewPage(id, views[TabActivity], null, false, delegate { return null; }, delegate { activity.Grid.Focus(); }); break;
                case ShellPages.Health: p = new V3HealthPage(RunHealth); break;
                case ShellPages.Settings: p = new V3SettingsPage(MakeSettings, WireSettings, delegate (SettingsDialog d) { AfterSettings(d); }, delegate { OpenSettingsWindow(); }, delegate (SettingsDialog d) { WireLayout(d, true); }); break;
                default: return null;
            }
            shellPages[id] = p;
            Control v = p.View;
            if (!Array.Exists(views, delegate (Control c) { return c == v; }))
            {
                v.Visible = false;
                v.Dock = DockStyle.Fill;
                content.Controls.Add(v);
                pageViews.Add(v);
            }
            IShellPage page = p;
            p.StateChanged += delegate { if (page == activePage) Visited(); };
            p.ApplyTheme(theme);
            return p;
        }

        SettingsDialog MakeSettings(string page)
        {
            UsageCounter.Add("settings");
            SettingsDialog d = new SettingsDialog(theme, site != null ? site.Info : null, page);
            d.LayoutNow = LayoutChoice.New;
            return d;
        }

        // The window of Settings, for when the page cannot host it.
        void OpenSettingsWindow()
        {
            OpenSettingsDialog(null, null);
        }

        void LeaveActive()
        {
            IShellPage p = activePage;
            if (p == null) return;
            activePage = null;
            try { p.Deactivate(); }
            catch (Exception ex) { Safe.Report(ex); }
            if (p.Head != null) p.Head.Visible = false;
        }

        // Shows a page of the new layout. record: Back goes here. In the classic layout every list is a tab, Health opens
        // the window of the PXE health and Settings its window.
        void ShowShellPage(string id, string state, bool record)
        {
            if (!ShellPages.Is(id)) return;
            if (!newLayout)
            {
                int t = ShellPages.ClassicTabOf(id);
                if (t >= 0) tabs.Selected = t;
                else if (id == ShellPages.Health) OpenHealth();
                else OpenSettings();
                return;
            }
            IShellPage p = PageFor(id);
            if (p == null) return;
            bool same = activePage == p;
            if (!same)
            {
                if (activePage != null) Visited();
                LeaveActive();
            }
            activePage = p;
            activeId = id;
            // The classic tab follows, so the code that asks which list is shown (the selected machine) still works.
            int tab = ShellPages.ClassicTabOf(id);
            if (tab >= 0 && tabs.Selected != tab) tabs.Selected = tab;
            foreach (Control v in views) v.Visible = v == p.View;
            foreach (Control v in pageViews) v.Visible = v == p.View;
            if (p.View != null) p.View.BringToFront();
            chips.Visible = p.Head == chips;
            if (p.Head != null && p.Head != chips) p.Head.Visible = true;
            if (id == ShellPages.Overview) RefreshOverview();
            if (state != null) ApplyPageState(id, state, null);
            if (!same || state != null) Safe.Run(delegate { p.Activate(shellCtx, state); });
            if (record && !navigating) Visited();
            SyncShell();
        }

        // After a page, a read or a selection: the sidebar, the top bar and Back and Forward follow what is shown.
        void SyncShell()
        {
            if (sidebar == null || !newLayout) return;
            sidebar.Selected = activeId;
            SyncNav();
            bool range = activePage != null && activePage.UsesRange;
            topBar.SetRangeEnabled(range, "The range applies to the Overview and to PXE boots.");
            topBar.Range.Value = Math.Max(1, Prefs.GetInt("RequestHours", 24));
            string label = "Site", tip = "Switch between saved sites";
            if (site != null)
            {
                string server = site.Info.SiteServer ?? "";
                int dot = server.IndexOf('.');
                if (dot > 0) server = server.Substring(0, dot);
                label = (string.IsNullOrEmpty(site.Info.SiteCode) ? "" : site.Info.SiteCode + " · ") + server;
                tip = subtitle.Text + ". Switch between saved sites.";
            }
            else if (demo) label = "Demo";
            topBar.SetSite(label, tip);
            string a = "", b = "";
            if (data != null)
            {
                int bad = 0;
                foreach (Machine m in data.Machines) if (m.NotServiced) bad++;
                a = data.Machines.Count + (data.Machines.Count == 1 ? " machine" : " machines");
                b = bad > 0 ? bad + " not serviced" : "";
                sidebar.SetBadge(ShellPages.Machines, data.Machines.Count.ToString(Inv), bad > 0);
                int boots = 0;
                DateTime now = DateTime.UtcNow;
                foreach (PxeRequest r in data.Requests) if (InWindow(r, now)) boots++;
                sidebar.SetBadge(ShellPages.Boots, boots.ToString(Inv), false);
                sidebar.SetBadge(ShellPages.Flags, data.Flags.Count.ToString(Inv), false);
            }
            sidebar.SetBadge(ShellPages.Activity, activities.Count > 0 ? activities.Count.ToString(Inv) : "", false);
            topBar.SetSummary(a, b);
        }

        // Back and Forward in the top bar follow the history.
        void SyncNav()
        {
            if (topBar == null || !newLayout) return;
            topBar.Back.Enabled = nav.CanBack;
            topBar.Forward.Enabled = nav.CanForward;
        }

        // The range of the top bar: how far back PXE boots are shown. It is the setting "PXE boots from the last".
        void SetRangeHours(int hours)
        {
            Prefs.Set("RequestHours", hours.ToString(Inv));
            Engine.RequestWindow = TimeSpan.FromHours(hours);
            requestSignature = "";
            topBar.Range.Value = hours;
            Status("PXE boots from the last " + hours + (hours == 1 ? " hour." : " hours."));
            if (data != null) Reload(false);
        }

        // ---------- the PXE health page ----------

        // Reads the PXE health of the site, once the site is not busy. done runs on the window's thread.
        void RunHealth(Action<List<HealthItem>, string> done)
        {
            if (site == null)
            {
                done(null, "PxeVice is not connected to a site yet.");
                return;
            }
            if (busy)
            {
                healthWaiting = done;
                return;
            }
            busy = true;
            busyBar.Running = true;
            UpdateResetState();
            ISite s = site;
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<HealthItem> items = null;
                string err = null;
                try { items = Health.Run(s, new CheckCache(), DateTime.UtcNow); }
                catch (Exception ex) { err = ex.Message; }
                try
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        busy = false;
                        busyBar.Running = false;
                        UpdateResetState();
                        done(items, err);
                        AfterRead();
                    });
                }
                catch (Exception) { }
            });
        }

        // A health check that waited for a read to end starts now.
        void StartHealthWaiting()
        {
            Action<List<HealthItem>, string> w = healthWaiting;
            if (w == null || busy) return;
            healthWaiting = null;
            RunHealth(w);
        }
    }
}
