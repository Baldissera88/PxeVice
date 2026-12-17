namespace PxeVice
{
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using System.IO;
    using System.Runtime.InteropServices;
    using System.Windows.Forms;

    // Settings: the subjects on the left, one page on the right and a search over all of them.
    public sealed partial class SettingsDialog : PageForm
    {
        public event EventHandler ThemeChanged;
        // A setting was changed here, by hand, by Reset or by an import: its id. The main window uses what applies at once.
        public event Action<string> SettingChanged;
        public bool SiteChanged;
        // The site fields came from an import or a Reset, not from typing: the saved site in use is not changed by them.
        public bool SiteReplaced;
        public bool UseAccountNow;
        // Off for screenshots, so the subject shown is not saved.
        public static bool RememberPage = true;

        static readonly string[] PageGlyphs = { Glyphs2.Settings, Glyphs2.Palette, Glyphs3.Server, Glyphs.Shield, Glyphs.Watch, Glyphs3.Delete, Glyphs2.Sync, Glyphs2.Folder, Glyphs.Log, Glyphs.Info };

        readonly ISettingStore store = new PrefsSettingStore();
        readonly SiteInfo info;
        readonly SubjectList subjects;
        readonly Panel head = new Panel();
        readonly TextBox search = new TextBox();
        readonly Dictionary<string, List<Control>> built = new Dictionary<string, List<Control>>();
        readonly Dictionary<string, SettingsHeader> headers = new Dictionary<string, SettingsHeader>();
        readonly Dictionary<string, SettingRow> rows = new Dictionary<string, SettingRow>();
        readonly Dictionary<string, Control> cards = new Dictionary<string, Control>();
        readonly List<Control> results = new List<Control>();
        string current;
        SettingRow lit;
        Control pendingScroll;
        bool quiet;
        SettingRow logViceRow, pxeRow, accountRow, checkRow;
        bool appearanceReady;
        // The settings a policy sets, read once when Settings opens.
        readonly Dictionary<string, PolicyLock> locks = new Dictionary<string, PolicyLock>();
        readonly FlatButton changedButton = new FlatButton("Changed", null);
        bool showingChanged;
        // Embedded only: the "Locked by policy" chips, by row.
        readonly Dictionary<SettingRow, LockChip> chips = new Dictionary<SettingRow, LockChip>();

        public SettingsDialog(Theme t, SiteInfo info) : this(t, info, null)
        {
        }

        public SettingsDialog(Theme t, SiteInfo info, string page) : base("PxeVice settings", t)
        {
            this.info = info;
            // The Appearance subject is shown once something builds it.
            AppearanceReady(ref appearanceReady);
            List<SettingPage> shownPages = new List<SettingPage>();
            List<string> shownGlyphs = new List<string>();
            for (int i = 0; i < SettingsCatalog.Pages.Length; i++)
            {
                if (SettingsCatalog.Pages[i].Id == SettingsCatalog.Appearance && !appearanceReady) continue;
                shownPages.Add(SettingsCatalog.Pages[i]);
                shownGlyphs.Add(PageGlyphs[i]);
            }
            subjects = new SubjectList(shownPages.ToArray(), shownGlyphs.ToArray());
            subjects.AccessibleName = "Settings subjects";
            subjects.Dock = DockStyle.Left;
            subjects.Width = Dpi.S(208);
            subjects.ApplyTheme(t);
            subjects.Picked += Safe.Wrap(delegate
            {
                quiet = true;
                search.Text = "";
                quiet = false;
                ShowPage(subjects.Selected, null);
            });
            head.Dock = DockStyle.Top;
            head.Height = Dpi.S(52);
            search.BorderStyle = BorderStyle.FixedSingle;
            search.Font = Fonts.Ui;
            search.AccessibleName = "Search settings";
            head.Paint += delegate (object s, PaintEventArgs e)
            {
                if (Embedded) Draw.Text(e.Graphics, "Settings", Fonts.Title, new Rectangle(Dpi.S(20), 0, Math.Max(Dpi.S(40), search.Left - Dpi.S(28)), head.Height), theme.Text, Draw.Line);
                else Draw.Text(e.Graphics, SearchLabel, Fonts.Ui, new Rectangle(Dpi.S(16), 0, search.Left - Dpi.S(16), head.Height), theme.Text2, Draw.Line);
            };
            search.Location = new Point(Dpi.S(16) + Draw.Measure(SearchLabel, Fonts.Ui).Width + Dpi.S(12), Dpi.S(14));
            search.TextChanged += Safe.Wrap(delegate { if (!quiet) Searched(); });
            search.KeyDown += delegate (object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter && search.Text.Trim().Length > 0)
                {
                    e.Handled = e.SuppressKeyPress = true;
                    List<SettingDef> hits = Offered(SettingsCatalog.Search(search.Text));
                    if (hits.Count > 0) Open(hits[0]);
                }
                else if (e.KeyCode == Keys.Down) { e.Handled = true; subjects.Focus(); }
            };
            head.Controls.Add(search);
            changedButton.Compact = true;
            changedButton.AutoWidth();
            changedButton.ApplyTheme(t);
            changedButton.Click += Safe.Wrap(delegate { ShowChanged(); });
            head.Controls.Add(changedButton);
            foreach (PolicyDef def in SettingsPolicy.All)
            {
                PolicyLock k = SettingsPolicy.Lock(def.Setting);
                if (k != null) locks[def.Setting] = k;
            }
            HandleCreated += delegate
            {
                try { SendMessage(search.Handle, 0x1501, (IntPtr)1, "Name or description (Ctrl+F)"); } catch (Exception) { }
            };
            Controls.Add(subjects);
            Controls.Add(head);
            Resize += delegate { Fit(); };
            PaintChrome(t);
            Fit();
            ActiveControl = search;
            string first = SettingsCatalog.Page(page) != null ? SettingsCatalog.Page(page).Id : SettingsCatalog.Remembered(Prefs.Get(SettingsCatalog.LastPagePref, null));
            ShowPage(first, null);
        }

        const string SearchLabel = "Search";

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        public string CurrentPage
        {
            get { return current; }
        }

        // Raised when another subject is shown. The Settings page of the new layout keeps it in its navigation state.
        public event EventHandler PageShown;

        // After EmbedIn: the page title, the search and Changed at the right, no footer, "Locked by policy" chips.
        public void ApplyEmbeddedLook()
        {
            if (!Embedded) return;
            footer.Visible = false;
            head.Height = Dpi.S(60);
            search.Top = Dpi.S(16);
            Fit();
            foreach (KeyValuePair<string, SettingRow> kv in rows) ChipLocked(kv.Value);
            RefreshMarks();
        }

        // Clears the search box. False when it was already empty.
        public bool ClearSearch()
        {
            if (search.Text.Length == 0) return false;
            search.Text = "";
            return true;
        }

        public void FocusSearch()
        {
            search.Focus();
            search.SelectAll();
        }

        public bool SearchHasText
        {
            get { return search.Text.Length > 0; }
        }

        // The theme changed outside the dialog (the shell, or the page was made again). ThemeChanged is not raised.
        public void Follow(Theme t)
        {
            Retheme(t);
            PaintChrome(t);
            foreach (KeyValuePair<string, List<Control>> p in built)
                foreach (Control c in p.Value) { IThemed th = c as IThemed; if (th != null) th.ApplyTheme(t); }
            foreach (LockChip c in chips.Values) c.ApplyTheme(t);
        }

        // The list of changed settings, as Changed shows it.
        public void ShowChangedList()
        {
            ShowChanged();
        }

        // Settings file > Export and Import, for the command palette.
        public void ExportNow()
        {
            ExportSettings();
        }

        public void ImportNow()
        {
            ImportSettings();
        }

        void ChipLocked(SettingRow r)
        {
            if (!Embedded || !r.Locked || chips.ContainsKey(r)) return;
            LockChip c = new LockChip(r);
            c.ApplyTheme(theme);
            r.Controls.Add(c);
            chips[r] = c;
            c.Place();
        }

        void PaintChrome(Theme t)
        {
            head.BackColor = t.Bg;
            head.Invalidate();
            search.BackColor = t.Field;
            search.ForeColor = t.Text;
            subjects.ApplyTheme(t);
            changedButton.ApplyTheme(t);
        }

        void ApplyNewTheme(Theme t)
        {
            Retheme(t);
            PaintChrome(t);
            foreach (KeyValuePair<string, List<Control>> p in built)
                foreach (Control c in p.Value) { IThemed th = c as IThemed; if (th != null) th.ApplyTheme(t); }
            if (ThemeChanged != null) ThemeChanged(this, EventArgs.Empty);
        }

        // Narrow windows keep only the icons or first letters of the subjects.
        void Fit()
        {
            bool narrow = ClientSize.Width < Dpi.S(700);
            subjects.Compact = narrow;
            subjects.Width = narrow ? Dpi.S(60) : Dpi.S(208);
            if (Embedded)
            {
                // The search and Changed sit at the right edge, under the title of the page.
                changedButton.Location = new Point(Math.Max(Dpi.S(8), ClientSize.Width - changedButton.Width - Dpi.S(8)), search.Top + (search.Height - changedButton.Height) / 2);
                search.Width = Math.Max(Dpi.S(120), Math.Min(Dpi.S(320), changedButton.Left - Dpi.S(12) - Dpi.S(150)));
                search.Left = Math.Max(Dpi.S(150), changedButton.Left - Dpi.S(12) - search.Width);
                head.Invalidate();
                return;
            }
            search.Width = Math.Max(Dpi.S(120), Math.Min(Dpi.S(380), ClientSize.Width - search.Left - changedButton.Width - Dpi.S(28)));
            changedButton.Location = new Point(search.Right + Dpi.S(12), search.Top + (search.Height - changedButton.Height) / 2);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (pendingScroll != null) { ScrollTo(pendingScroll); pendingScroll = null; }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape && search.Text.Length > 0)
            {
                search.Text = "";
                return true;
            }
            if (keyData == (Keys.Control | Keys.F))
            {
                search.Focus();
                search.SelectAll();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        public void ShowPage(string id, string highlight)
        {
            if (SettingsCatalog.Page(id) == null || (id == SettingsCatalog.Appearance && !appearanceReady)) id = SettingsCatalog.General;
            if (lit != null) { lit.Highlight = false; lit.Invalidate(); lit = null; }
            current = id;
            showingChanged = false;
            changedButton.Checked = false;
            changedButton.Invalidate();
            subjects.Selected = id;
            ClearResults();
            ClearItems();
            foreach (Control c in Built(id)) Add(c);
            RefreshMarks();
            Relayout();
            if (RememberPage) Prefs.Set(SettingsCatalog.LastPagePref, id);
            if (PageShown != null) PageShown(this, EventArgs.Empty);
            SettingRow row;
            Control card;
            if (highlight != null && rows.TryGetValue(highlight, out row) && cards.TryGetValue(highlight, out card))
            {
                row.Highlight = true;
                row.Invalidate();
                lit = row;
                if (Visible) ScrollTo(card);
                else pendingScroll = card;
            }
        }

        List<Control> Built(string id)
        {
            List<Control> l;
            if (built.TryGetValue(id, out l)) return l;
            SettingPage p = SettingsCatalog.Page(id);
            SettingsHeader h = new SettingsHeader(p.Title, p.Summary);
            string page = id;
            h.Reset.Click += Safe.Wrap(delegate { ResetPage(page); });
            headers[id] = h;
            l = new List<Control>();
            l.Add(h);
            switch (id)
            {
                case SettingsCatalog.General: BuildGeneral(l); break;
                case SettingsCatalog.Appearance: BuildAppearance(l); break;
                case SettingsCatalog.Site: BuildSite(l); break;
                case SettingsCatalog.Account: BuildAccount(l); break;
                case SettingsCatalog.Watch: BuildWatch(l); break;
                case SettingsCatalog.Resets: BuildReset(l); break;
                case SettingsCatalog.Updates: BuildUpdates(l); break;
                case SettingsCatalog.LogVice: BuildLogVice(l); break;
                case SettingsCatalog.Data: BuildData(l); break;
                case SettingsCatalog.Needs: BuildNeeds(l); break;
            }
            // Rows that other parts of PxeVice make are matched by their title.
            foreach (Control c in l)
            {
                SettingRow r = RowOf(c);
                if (r == null || rows.ContainsValue(r)) continue;
                foreach (SettingDef d in SettingsCatalog.On(id))
                {
                    if ((d.Row ?? d.Title) != r.Title || rows.ContainsKey(d.Id)) continue;
                    rows[d.Id] = r;
                    cards[d.Id] = c;
                    r.WrapAccessory = true;
                    r.MoreToggled += delegate { Relayout(); };
                    if (d.Resettable) { string one = d.Id; r.ResetClicked += Safe.Wrap(delegate { ResetSetting(one); }); }
                    break;
                }
            }
            foreach (SettingDef d in SettingsCatalog.On(id))
            {
                SettingRow r;
                PolicyLock k;
                if (rows.TryGetValue(d.Id, out r) && locks.TryGetValue(d.Id, out k)) { ShowLock(d, r, k); ChipLocked(r); }
            }
            built[id] = l;
            return l;
        }

        // A setting a policy sets: the row says so first, and its control cannot be changed.
        static void ShowLock(SettingDef d, SettingRow r, PolicyLock k)
        {
            string desc = r.Desc ?? "";
            // A row that explains the policy in its own words gets the same words as every other locked row.
            if (desc.IndexOf(k.Policy.Name, StringComparison.Ordinal) >= 0) desc = d.Summary;
            r.Desc = SettingsPolicy.Text(k) + (desc.Length > 0 ? " " + desc : "");
            r.Locked = true;
            if (r.Accessory != null) r.Accessory.Enabled = false;
        }

        static SettingRow RowOf(Control c)
        {
            SettingRow r = c as SettingRow;
            if (r != null) return r;
            foreach (Control k in c.Controls) { r = k as SettingRow; if (r != null) return r; }
            return null;
        }

        // Registers the row of a setting, with its description from the catalog when the row has none.
        SettingRow Bind(string id, SettingRow row)
        {
            SettingDef d = SettingsCatalog.Find(id);
            if (row.Desc == null) row.Desc = d.Summary;
            if (row.More == null) row.More = d.More;
            string at = d.Resettable ? SettingsCatalog.ApplyText(d.Apply) : null;
            if (at != null && (row.Desc ?? "").IndexOf(at, StringComparison.Ordinal) < 0) row.Desc = (row.Desc ?? "") + " " + at;
            row.WrapAccessory = true;
            rows[id] = row;
            cards[id] = row;
            row.MoreToggled += delegate { Relayout(); };
            if (d.Resettable) row.ResetClicked += Safe.Wrap(delegate { ResetSetting(id); });
            Watch(id, row.Accessory);
            return row;
        }

        // The changed marks follow every change of a toggle, a choice or a field.
        void Watch(string id, Control c)
        {
            EventHandler changed = delegate { RefreshMarks(); Raise(id); };
            Toggle tg = c as Toggle;
            if (tg != null) { tg.Changed += changed; return; }
            Segmented sg = c as Segmented;
            if (sg != null) { sg.Changed += changed; return; }
            ThemePicker tp = c as ThemePicker;
            if (tp != null) { tp.Changed += changed; return; }
            TextBox tb = c as TextBox;
            if (tb != null) tb.TextChanged += changed;
        }

        void Raise(string id)
        {
            Action<string> h = SettingChanged;
            if (h != null) h(id);
        }

        void RefreshMarks()
        {
            foreach (SettingDef d in SettingsCatalog.All)
            {
                SettingRow r;
                if (!rows.TryGetValue(d.Id, out r)) continue;
                bool m = d.Changed(store);
                if (m != r.Marked) { r.Marked = m; r.Invalidate(); }
            }
            List<string> pages = new List<string>();
            foreach (SettingPage p in SettingsCatalog.Pages) if (SettingsCatalog.ChangedOn(p.Id, store).Count > 0) pages.Add(p.Id);
            subjects.SetChanged(pages);
            foreach (KeyValuePair<string, SettingsHeader> kv in headers) UpdateHeader(kv.Key, kv.Value);
            foreach (LockChip c in chips.Values) c.Place();
            int n = SettingsCatalog.ChangedAll(store).Count;
            string text = n == 0 ? "Changed" : (Embedded ? "Changed " + n : "Changed (" + n + ")");
            if (changedButton.Text != text)
            {
                changedButton.Text = text;
                changedButton.AutoWidth();
                Fit();
                changedButton.Invalidate();
            }
        }

        void UpdateHeader(string page, SettingsHeader h)
        {
            bool can = SettingsCatalog.Resettable(page);
            int n = SettingsCatalog.ChangedOn(page, store).Count;
            h.Reset.Visible = can;
            h.Reset.Enabled = n > 0;
            h.NoteMark = n > 0;
            if (!can) h.Note = page == SettingsCatalog.Data ? null : "Nothing here is reset. Saved sites have their own Remove buttons.";
            else if (n > 0) h.Note = "Changed from the default. Reset puts back the defaults of this page.";
            else h.Note = "Every setting here has its default.";
            h.Invalidate();
        }

        void ResetPage(string page)
        {
            // A setting a policy sets is not reset: its own value is kept for when the policy is removed.
            List<SettingDef> changed = new List<SettingDef>();
            foreach (SettingDef d in SettingsCatalog.ChangedOn(page, store)) if (!locks.ContainsKey(d.Id)) changed.Add(d);
            if (changed.Count == 0) return;
            List<string> names = new List<string>();
            foreach (SettingDef d in changed) names.Add(d.Title);
            string what = string.Join(", ", names.ToArray());
            if (MessageBox.Show(this, "Put back the default of " + what + "? Your account and your saved sites are not changed.", "Reset " + SettingsCatalog.Page(page).Title, MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
            foreach (SettingDef d in changed) d.Reset(store);
            Changed(changed, delegate { ShowPage(page, null); });
        }

        // Reset beside one changed setting, on its page or in the list of changes.
        void ResetSetting(string id)
        {
            SettingDef d = SettingsCatalog.Find(id);
            if (d == null || !d.Changed(store) || locks.ContainsKey(id)) return;
            d.Reset(store);
            List<SettingDef> one = new List<SettingDef>();
            one.Add(d);
            bool list = showingChanged;
            string page = current;
            Changed(one, delegate { if (list) ShowChanged(); else ShowPage(page, id); });
        }

        // After Reset or an import: what the changed settings drive is used at once, and their pages are made again
        // so their controls show the new values.
        void Changed(List<SettingDef> defs, MethodInvoker show)
        {
            bool themeChanged = false, layout = false, sidebar = false;
            List<string> pages = new List<string>();
            foreach (SettingDef d in defs)
            {
                if (!pages.Contains(d.Page)) pages.Add(d.Page);
                if (d.Id == "theme") themeChanged = true;
                else if (d.Id == "layout") layout = true;
                else if (d.Id == "sidebar") sidebar = true;
                if (d.Page == SettingsCatalog.Site) { SiteChanged = true; SiteReplaced = true; }
            }
            List<Control> old = new List<Control>();
            foreach (string page in pages)
            {
                List<Control> was;
                if (!built.TryGetValue(page, out was)) continue;
                built.Remove(page);
                headers.Remove(page);
                foreach (SettingDef d in SettingsCatalog.On(page)) { rows.Remove(d.Id); cards.Remove(d.Id); }
                old.AddRange(was);
            }
            foreach (SettingDef d in defs) Raise(d.Id);
            if (sidebar && SidebarChanged != null) SidebarChanged(this, EventArgs.Empty);
            // An imported or reset layout is used as a picked one. A policy keeps its layout.
            if (layout && !locks.ContainsKey("layout"))
            {
                LayoutPicked = LayoutChoice.Picked(LayoutNow, store.Get(LayoutChoice.PrefKey));
                if (LayoutChanged != null) LayoutChanged(this, EventArgs.Empty);
            }
            show();
            if (themeChanged) ApplyNewTheme(Theme.Named(Theme.SavedName()));
            foreach (Control c in old) c.Dispose();
            List<SettingRow> gone = new List<SettingRow>();
            foreach (KeyValuePair<SettingRow, LockChip> kv in chips) if (kv.Key.IsDisposed) gone.Add(kv.Key);
            foreach (SettingRow r in gone) chips.Remove(r);
        }

        // ---------- changed from the defaults ----------

        // Every setting that is not at its default, on one page, with its value, the default and Reset.
        void ShowChanged()
        {
            if (lit != null) { lit.Highlight = false; lit.Invalidate(); lit = null; }
            quiet = true;
            search.Text = "";
            quiet = false;
            subjects.Selected = null;
            ClearResults();
            ClearItems();
            showingChanged = true;
            changedButton.Checked = true;
            changedButton.Invalidate();
            List<SettingDef> changed = Offered(SettingsCatalog.ChangedAll(store));
            SettingsHeader h = new SettingsHeader("Changed from the defaults", changed.Count == 0
                ? "Every setting has its default."
                : (changed.Count == 1 ? "1 setting is" : changed.Count + " settings are") + " not at the default. Reset puts back the default of one; Show opens its page.");
            h.Reset.Visible = false;
            results.Add(h);
            foreach (SettingDef d in changed)
            {
                SettingDef one = d;
                SettingPage p = SettingsCatalog.Page(d.Page);
                FlatButton show = SmallButton("Show", delegate { Open(one); });
                FlatButton reset = SmallButton("Reset", delegate { ResetSetting(one.Id); });
                PolicyLock k;
                bool locked = locks.TryGetValue(d.Id, out k);
                reset.Enabled = !locked;
                string desc = p.Title + ". Now: " + SettingValues.Now(d, store) + ". Default: " + SettingValues.Default(d) + ".";
                if (locked) desc = SettingsPolicy.Text(k) + " " + desc + " Your own value is used when the policy is removed.";
                SettingRow r = new SettingRow(PageGlyphs[Array.IndexOf(SettingsCatalog.Pages, p)], d.Title, desc, new ButtonStrip(show, reset));
                r.Marked = true;
                r.Locked = locked;
                r.WrapAccessory = true;
                r.ApplyTheme(theme);
                results.Add(r);
            }
            foreach (Control c in results) Add(c);
            Relayout();
        }

        // ---------- search ----------

        void Searched()
        {
            string text = search.Text.Trim();
            if (text.Length == 0) { ShowPage(current, null); return; }
            if (lit != null) { lit.Highlight = false; lit.Invalidate(); lit = null; }
            subjects.Selected = null;
            showingChanged = false;
            changedButton.Checked = false;
            changedButton.Invalidate();
            ClearResults();
            ClearItems();
            List<SettingDef> hits = Offered(SettingsCatalog.Search(text));
            SettingsHeader h = new SettingsHeader("Search", hits.Count == 0
                ? "No setting matches “" + text + "”."
                : hits.Count + (hits.Count == 1 ? " setting matches “" : " settings match “") + text + "”. Enter opens the first.");
            h.Reset.Visible = false;
            results.Add(h);
            foreach (SettingDef d in hits)
            {
                SettingDef one = d;
                SettingPage p = SettingsCatalog.Page(d.Page);
                FlatButton show = SmallButton("Show", delegate { Open(one); });
                PolicyLock k;
                string lockText = locks.TryGetValue(d.Id, out k) ? SettingsPolicy.Text(k) + " " : "";
                SettingRow r = new SettingRow(PageGlyphs[Array.IndexOf(SettingsCatalog.Pages, p)], d.Title, lockText + p.Title + ": " + d.Summary, show);
                r.Marked = d.Changed(store);
                r.Locked = k != null;
                results.Add(r);
            }
            foreach (Control c in results) Add(c);
            Relayout();
        }

        void ClearResults()
        {
            if (results.Count == 0) return;
            ClearItems();
            foreach (Control c in results) c.Dispose();
            results.Clear();
        }

        void Open(SettingDef d)
        {
            quiet = true;
            search.Text = "";
            quiet = false;
            ShowPage(d.Page, d.Id);
        }


        // ---------- the pages ----------

        List<string> Found
        {
            get { return info == null ? null : info.FoundPxeServers; }
        }

        void BuildGeneral(List<Control> l)
        {
            ThemePicker segTheme = new ThemePicker(Palettes.Choices);
            segTheme.SelectedName = Theme.SavedName();
            segTheme.Changed += Safe.Wrap(delegate
            {
                Prefs.Set("Theme", segTheme.SelectedName);
                ApplyNewTheme(Theme.Named(segTheme.SelectedName));
            });
            l.Add(Bind("theme", new SettingRow(Glyphs2.Palette, "Theme", null, segTheme)));
            Toggle onStart = new Toggle();
            onStart.On = Prefs.GetBool("WatchOnStart", false);
            onStart.Changed += Safe.Wrap(delegate { Prefs.SetBool("WatchOnStart", onStart.On); });
            l.Add(Bind("watchonstart", new SettingRow(Glyphs.Watch, "Watch when PxeVice opens", null, onStart)));
        }

        void BuildSite(List<Control> l)
        {
            l.Add(Bind("siteserver", Field(Glyphs3.Server, "Site server", null, "SiteServer", info != null ? info.SiteServer : null)));
            l.Add(Bind("sqlserver", Field(Glyphs3.Server, "SQL Server", null, "SqlServer", info != null ? info.SqlServer : null)));
            l.Add(Bind("database", Field(Glyphs2.Code, "Site database", null, "Database", info != null ? info.Database : null)));
            Toggle find = new Toggle();
            find.On = Prefs.GetBool("FindPxeServers", true);
            find.Changed += Safe.Wrap(delegate
            {
                Prefs.SetBool("FindPxeServers", find.On);
                SiteChanged = true;
                if (pxeRow != null) { pxeRow.Title = find.On ? "More PXE distribution points" : "Only these PXE distribution points"; pxeRow.Desc = PxeDesc(find.On); }
                Relayout();
            });
            l.Add(Bind("findpxe", new SettingRow(Glyphs3.Network, "Find the PXE distribution points from the site", FoundText(), find)));
            pxeRow = Field(Glyphs3.Network, find.On ? "More PXE distribution points" : "Only these PXE distribution points", PxeDesc(find.On), "PxeServers", null);
            l.Add(Bind("pxeservers", pxeRow));
            pxeRow.Title = find.On ? "More PXE distribution points" : "Only these PXE distribution points";
            l.Add(Bind("pxelog", Field(Glyphs.Log, "SMSPXE.log", null, "PxeLogPath", null)));
            List<SavedSite> saved = Sites.All();
            if (saved.Count > 0)
            {
                l.Add(new SectionTitle("Saved sites"));
                foreach (SavedSite site in saved)
                {
                    SavedSite one = site;
                    SettingRow row = null;
                    FlatButton bRemove = SmallButton("Remove", delegate
                    {
                        Sites.Remove(one.Name);
                        row.Visible = false;
                        Relayout();
                    });
                    row = new SettingRow(Glyphs3.Server, site.Name, site.Describe() + (string.IsNullOrEmpty(site.PxeServers) ? "" : " \u00b7 PXE: " + site.PxeServers) + ". Switch with Site in the toolbar.", new ButtonStrip(bRemove));
                    l.Add(row);
                }
            }
        }

        void BuildAccount(List<Control> l)
        {
            TextBox account = new TextBox();
            account.Width = Dpi.S(260);
            account.Font = Fonts.Ui;
            account.BorderStyle = BorderStyle.FixedSingle;
            account.BackColor = theme.Field;
            account.ForeColor = theme.Text;
            account.Text = Prefs.Get(RunAs.UserPref, "");
            account.HandleCreated += delegate { MainForm.Cue(account, "DOMAIN\\svc-pxevice"); };
            account.TextChanged += Safe.Wrap(delegate
            {
                string v = account.Text.Trim();
                if (v != Prefs.Get(RunAs.UserPref, "")) Secret.Save(RunAs.PasswordPref, null);
                Prefs.Set(RunAs.UserPref, v.Length == 0 ? null : v);
            });
            l.Add(Bind("account", new SettingRow(Glyphs.Shield, "Account", null, account)));
            FlatButton bForget = SmallButton("Forget the password", delegate
            {
                Secret.Save(RunAs.PasswordPref, null);
                accountRow.Desc = AccountState();
                Relayout();
            });
            FlatButton bUse = SmallButton("Use it now", delegate
            {
                UseAccountNow = true;
                Close();
            });
            accountRow = new SettingRow(Glyphs3.Play, "Use the account", AccountState(), new ButtonStrip(bUse, bForget));
            l.Add(Bind("useaccount", accountRow));
        }

        void BuildWatch(List<Control> l)
        {
            string[] secs = { "5", "10", "30", "60" };
            Segmented segWatch = new Segmented(new string[] { "5 s", "10 s", "30 s", "60 s" });
            int wi = Array.IndexOf(secs, Prefs.GetInt("WatchSeconds", 10).ToString(System.Globalization.CultureInfo.InvariantCulture));
            segWatch.Selected = wi < 0 ? 1 : wi;
            segWatch.Changed += Safe.Wrap(delegate { Prefs.Set("WatchSeconds", secs[segWatch.Selected]); });
            Toggle afterReset = new Toggle();
            afterReset.On = Prefs.GetBool("WatchAfterReset", true);
            afterReset.Changed += Safe.Wrap(delegate { Prefs.SetBool("WatchAfterReset", afterReset.On); });
            string[] hours = { "1", "4", "24", "72" };
            Segmented segHours = new Segmented(new string[] { "1 h", "4 h", "24 h", "3 days" });
            int hi = Array.IndexOf(hours, Prefs.GetInt("RequestHours", 24).ToString(System.Globalization.CultureInfo.InvariantCulture));
            segHours.Selected = hi < 0 ? 2 : hi;
            segHours.Changed += Safe.Wrap(delegate { Prefs.Set("RequestHours", hours[segHours.Selected]); });
            l.Add(Bind("watchseconds", new SettingRow(Glyphs.Watch, "Read every", null, segWatch)));
            l.Add(Bind("watchafterreset", new SettingRow(Glyphs.Watch, "Watch after a reset", null, afterReset)));
            l.Add(Bind("requesthours", new SettingRow(Glyphs3.History, "PXE boots from the last", null, segHours)));
            BuildWatchWindowRows(l);
        }

        void BuildReset(List<Control> l)
        {
            Toggle unknown = new Toggle();
            unknown.On = Prefs.GetBool("DeleteUnknown", true);
            unknown.Changed += Safe.Wrap(delegate { Prefs.SetBool("DeleteUnknown", unknown.On); });
            Toggle restart = new Toggle();
            restart.On = Prefs.GetBool("RestartPxe", false);
            restart.Changed += Safe.Wrap(delegate { Prefs.SetBool("RestartPxe", restart.On); });
            List<string> rules = SettingsPolicy.ResetRules();
            if (rules.Count > 0)
            {
                SettingRow info = new SettingRow(Glyphs.Shield, "Rules set by your organization", string.Join("\n", rules.ToArray()), null);
                info.Locked = true;
                l.Add(info);
            }
            l.Add(Bind("deleteunknown", new SettingRow(Glyphs3.Delete, "Delete Unknown device records", null, unknown)));
            l.Add(Bind("restartpxe", new SettingRow(Glyphs3.Network, "Restart the PXE service", null, restart)));
        }

        void BuildLogVice(List<Control> l)
        {
            FlatButton bBrowse = SmallButton("Browse", delegate { Browse(); });
            FlatButton bClear = SmallButton("Clear", delegate
            {
                Prefs.Set("LogVicePath", null);
                UpdateLogVice();
                RefreshMarks();
            });
            logViceRow = new SettingRow(Glyphs2.Folder, "LogVice", "", new ButtonStrip(bBrowse, bClear));
            l.Add(Bind("logvice", logViceRow));
            UpdateLogVice();
        }

        void BuildNeeds(List<Control> l)
        {
            l.Add(Bind("needsread", new SettingRow(Glyphs3.Server, "Reading the site", null, null)));
            l.Add(Bind("needsdb", new SettingRow(Glyphs2.Code, "The site database", null, null)));
            l.Add(Bind("needslog", new SettingRow(Glyphs.Log, "SMSPXE.log", null, null)));
            l.Add(Bind("needsreset", new SettingRow(Glyphs3.Delete, "Resetting", null, null)));
        }

        void BuildData(List<Control> l)
        {
            SettingRow store = new SettingRow(Glyphs2.Settings, "Where settings are stored", Prefs.Location, null);
            store.MonoDesc = true;
            l.Add(Bind("settingsfile", store));
            FlatButton bFolder = SmallButton("Open folder", delegate { MainForm.OpenPath(ActivityLog.Folder); });
            SettingRow log = new SettingRow(Glyphs3.History, "Activity log", ActivityLog.FilePath + "\nEvery change PxeVice makes, with who made it, in the CMTrace format.", new ButtonStrip(bFolder));
            log.MonoDesc = true;
            l.Add(Bind("activitylog", log));
            l.Add(Bind("settingstransfer", new SettingRow(Glyphs2.Settings, "Settings file", null,
                new ButtonStrip(SmallButton("Export\u2026", delegate { ExportSettings(); }), SmallButton("Import\u2026", delegate { ImportSettings(); })))));
            BuildUsageRows(l);
        }

        void ExportSettings()
        {
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Filter = SettingsTransfer.FileFilter;
                d.FileName = "PxeVice-settings.json";
                d.Title = "Export settings";
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    File.WriteAllText(d.FileName, SettingsTransfer.Export(store, Cli.Version));
                    Safe.Say("Saved " + d.FileName + ". It holds your settings, but not the service account, passwords, saved sites or usage data.");
                }
                catch (Exception ex) { Safe.Say("The file was not saved: " + ex.Message); }
            }
        }

        void ImportSettings()
        {
            string text;
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Filter = SettingsTransfer.FileFilter;
                d.Title = "Import settings";
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    if (new FileInfo(d.FileName).Length > SettingsTransfer.MaxDocument) { Safe.Say("The file is too big for a settings file."); return; }
                    text = File.ReadAllText(d.FileName);
                }
                catch (Exception ex) { Safe.Say("The file could not be read: " + ex.Message); return; }
            }
            SettingsImport plan = SettingsTransfer.Plan(text, store);
            if (plan.Error != null || plan.Changes.Count == 0) { Safe.Say(SettingsTransfer.Describe(plan)); return; }
            string note = "";
            bool risky = false;
            foreach (SettingChange c in plan.Changes)
            {
                if (c.ChangesSite) { note = "Some of these change the site PxeVice connects to."; risky = true; }
                if (c.TurnsOnInstall || c.StartsProgram) risky = true;
            }
            string saved = Prefs.Get("SiteName", null);
            if (note.Length > 0 && !string.IsNullOrEmpty(saved)) note += " The saved site " + saved + " is not changed. PxeVice shows the server, not the name, after this.";
            // Enter must not be enough to take in a file that can point PxeVice at another site.
            if (MessageBox.Show(this, "Import these settings?\r\n\r\n" + SettingsTransfer.Describe(plan) + (note.Length > 0 ? "\r\n\r\n" + note : ""), "Import settings", MessageBoxButtons.OKCancel, MessageBoxIcon.Question, risky ? MessageBoxDefaultButton.Button2 : MessageBoxDefaultButton.Button1) != DialogResult.OK) return;
            SettingsTransfer.Apply(plan, store);
            UsageCounter.Add("settings_import");
            Changed(SettingsTransfer.Touched(plan), delegate { ShowPage(SettingsCatalog.Data, "settingstransfer"); });
        }

        // The settings of a search, without those of a subject that is not shown.
        List<SettingDef> Offered(List<SettingDef> hits)
        {
            hits.RemoveAll(delegate (SettingDef d) { return d.Page == SettingsCatalog.Appearance && !appearanceReady; });
            return hits;
        }

        // ---------- helpers ----------

        string FoundText()
        {
            string what = "Every distribution point with PXE turned on, from the site. PxeVice reads SMSPXE.log on all of them at the same time.";
            List<string> found = Found;
            if (found == null) return what;
            if (found.Count == 0) return what + " None was found on this site.";
            return what + " Found " + found.Count + ": " + string.Join(", ", found.ToArray()) + ".";
        }

        static string PxeDesc(bool find)
        {
            return find ? "Added to the ones found, such as a server the site does not list. Separate several with commas." : "PxeVice uses only these. Separate several with commas.";
        }
        static string AccountState()
        {
            string now = RunAs.Account != null ? "PxeVice runs with " + RunAs.Account + " on the network now. " : "PxeVice runs with your own account now. ";
            if (string.IsNullOrEmpty(Prefs.Get(RunAs.UserPref, null))) return now + "Write an account above to use it.";
            return now + (Secret.Load(RunAs.PasswordPref).Length > 0 ? "The password is remembered for your Windows user, encrypted with DPAPI." : "PxeVice asks for the password when it opens.") + " Use it now asks for the password and connects again with the account.";
        }
        SettingRow Field(string glyph, string title, string desc, string pref, string found)
        {
            TextBox box = new TextBox();
            box.Width = Dpi.S(260);
            box.Font = Fonts.Ui;
            box.BorderStyle = BorderStyle.FixedSingle;
            box.BackColor = theme.Field;
            box.ForeColor = theme.Text;
            box.Text = Prefs.Get(pref, "");
            if (box.Text.Length == 0 && !string.IsNullOrEmpty(found)) box.HandleCreated += delegate { MainForm.Cue(box, found); };
            box.TextChanged += Safe.Wrap(delegate
            {
                string v = box.Text.Trim();
                Prefs.Set(pref, v.Length == 0 ? null : v);
                SiteChanged = true;
            });
            return new SettingRow(glyph, title, desc, box);
        }

        // The status line of the version card, for the Version row.
        static string LastCheckText()
        {
            VersionCard c = UpdateHost.Card;
            if (c == null)
            {
                DateTime? last = Updater.LastChecked;
                if (Updater.CheckBlocked != null) return Updater.CheckBlocked;
                if (Updater.Last != null) return UpdateText(Updater.Last);
                return last.HasValue ? "Last checked " + Txt.Local(last.Value) + "." : "Not checked yet.";
            }
            return CardText(c);
        }

        static string UpdateText(UpdateInfo r)
        {
            return CardText(UpdateHost.CardFor(r));
        }

        static string CardText(VersionCard c)
        {
            string s = c.StatusLine(DateTime.Now);
            if (c.State == CardState.Gated) return Updater.CheckBlocked ?? "Updates are not checked here.";
            if (c.State == CardState.Available)
            {
                string why = Updater.WhyNotInstall(Updater.Last, Updater.IsInstalled(Program.Location));
                return s + ". Press Update." + (why == null ? " It can be installed from there." : " Install is not offered: " + why);
            }
            return s.EndsWith("\u2026") ? s : s + ".";
        }

        void UpdateLogVice()
        {
            string custom = Prefs.Get("LogVicePath", null);
            string found = LogViceLink.Find();
            if (!string.IsNullOrEmpty(custom)) logViceRow.Desc = "Chosen: " + custom + (found == custom ? "" : " (not found)");
            else if (found != null) logViceRow.Desc = "Found: " + found;
            else logViceRow.Desc = "Not found. PxeVice looks for the LogVice MSI install, App Paths and LogVice.exe next to PxeVice.exe. Browse to choose it.";
            if (IsHandleCreated) Relayout();
        }

        void Browse()
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Filter = "LogVice|LogVice.exe|Programs|*.exe";
                d.Title = "Locate LogVice";
                if (d.ShowDialog(this) != DialogResult.OK) return;
                Prefs.Set("LogVicePath", d.FileName);
            }
            UpdateLogVice();
        }
    }
}
