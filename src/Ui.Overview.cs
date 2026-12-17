namespace PxeVice
{
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using System.Windows.Forms;

    // A scrolling column of cards, made again by Fill. The Overview and the Health page are built on it.
    public class ColumnView : Panel, IThemed
    {
        protected Theme theme;
        protected readonly List<Control> items = new List<Control>();
        protected readonly Panel col = new Panel();

        public ColumnView()
        {
            AutoScroll = true;
            DoubleBuffered = true;
            col.Location = new Point(0, 0);
            Controls.Add(col);
            Resize += delegate { Relayout(); };
            ThemedScroll.Attach(this, delegate { return theme ?? Theme.Light(); });
        }

        public virtual void ApplyTheme(Theme t)
        {
            theme = t;
            BackColor = col.BackColor = t.Bg;
            foreach (Control c in items) { IThemed th = c as IThemed; if (th != null) th.ApplyTheme(t); }
            Invalidate(true);
        }

        protected void Add(Control c)
        {
            items.Add(c);
            col.Controls.Add(c);
            IThemed th = c as IThemed;
            if (th != null && theme != null) th.ApplyTheme(theme);
        }

        protected void Clear()
        {
            col.SuspendLayout();
            foreach (Control c in items) { col.Controls.Remove(c); c.Dispose(); }
            items.Clear();
            col.ResumeLayout(false);
        }

        // Width taken from the first item at its right side, such as for a button that sits beside it.
        protected virtual int FirstItemRoom { get { return 0; } }

        public void Relayout()
        {
            int pad = Dpi.S(8);
            int w = Math.Max(Dpi.S(240), ClientSize.Width - pad * 2 - SystemInformation.VerticalScrollBarWidth);
            int y = Dpi.S(4);
            col.SuspendLayout();
            bool first = true;
            foreach (Control c in items)
            {
                IMeasured m = c as IMeasured;
                int cw = first ? Math.Max(Dpi.S(120), w - FirstItemRoom) : w;
                int h = m != null ? m.Measure(cw) : c.Height;
                if (c is SectionTitle && y > Dpi.S(8)) y += Dpi.S(10);
                c.SetBounds(0, y, cw, h);
                if (first) PlaceBesideFirst(w, y, h);
                first = false;
                y += h + (c is SectionTitle ? Dpi.S(2) : Dpi.S(6));
            }
            col.ResumeLayout(true);
            col.SetBounds(pad, AutoScrollPosition.Y, w, y + Dpi.S(16));
            AutoScrollMinSize = new Size(0, y + Dpi.S(16));
            foreach (Control c in items) c.Invalidate();
        }

        // Puts what sits beside the first item (the width given by FirstItemRoom) at the right of the column.
        protected virtual void PlaceBesideFirst(int columnWidth, int top, int height) { }

        protected FlatButton Small(string text, Action click)
        {
            FlatButton b = new FlatButton(text, null);
            b.Compact = true;
            b.AutoWidth();
            b.Width += Dpi.S(8);
            b.Click += Safe.Wrap(delegate { click(); });
            return b;
        }
    }

    // The home page: what the last day looked like, what needs a look, and where to go next.
    public sealed class OverviewView : ColumnView
    {
        readonly FlatButton bLayout = new FlatButton("New layout", null);

        public OverviewView()
        {
            bLayout.Compact = true;
            bLayout.AutoWidth();
            bLayout.Visible = false;
            bLayout.Click += Safe.Wrap(delegate { if (LayoutClicked != null) LayoutClicked(this, EventArgs.Empty); });
            col.Controls.Add(bLayout);
        }

        // The button at the top right that switches the layout was pressed.
        public event EventHandler LayoutClicked;

        // The text of that button ("New layout" or "Classic layout"), and whether it shows at all.
        public void SetLayoutButton(string text, bool visible)
        {
            bLayout.Text = text;
            bLayout.AutoWidth();
            bLayout.Visible = visible;
            if (theme != null) bLayout.ApplyTheme(theme);
            Relayout();
        }

        public bool LayoutButtonVisible { get { return bLayout.Visible; } }

        VersionCard card;
        Action<CardButton> cardClick;
        SettingRow cardRow;

        // The version card at the top of the page. Called when the state changes: the card is made again in its place, and the
        // rest of the page stays as it is.
        public void ShowVersion(VersionCard c, Action<CardButton> click)
        {
            card = c;
            cardClick = click;
            if (items.Count == 0) return;
            if (cardRow != null)
            {
                items.Remove(cardRow);
                col.Controls.Remove(cardRow);
                cardRow.Dispose();
            }
            cardRow = BuildCard();
            if (cardRow == null) { Relayout(); return; }
            items.Insert(0, cardRow);
            col.Controls.Add(cardRow);
            if (theme != null) cardRow.ApplyTheme(theme);
            Relayout();
        }

        // The card shown now, or null.
        public VersionCard Card { get { return card; } }

        SettingRow BuildCard()
        {
            if (card == null) return null;
            List<Control> bs = new List<Control>();
            foreach (CardButton b in card.Buttons())
            {
                CardButton which = b;
                FlatButton f = Small(VersionCard.Label(b), delegate { if (cardClick != null) cardClick(which); });
                f.Primary = b == CardButton.Install;
                f.Enabled = card.State != CardState.Checking;
                bs.Add(f);
            }
            string glyph = card.State == CardState.UpToDate ? Glyphs3.Accept : card.State == CardState.CouldNotCheck ? Glyphs3.Warning : card.State == CardState.Available ? Glyphs3.Play : Glyphs.Info;
            string status = card.StatusLine(DateTime.Now);
            return new SettingRow(glyph, card.FirstLine(), status.Length == 0 ? null : status, bs.Count == 0 ? null : new ButtonStrip(bs.ToArray()));
        }

        public override void ApplyTheme(Theme t)
        {
            base.ApplyTheme(t);
            bLayout.ApplyTheme(t);
        }

        protected override int FirstItemRoom
        {
            get { return bLayout.Visible ? bLayout.Width + Dpi.S(8) : 0; }
        }

        protected override void PlaceBesideFirst(int columnWidth, int top, int height)
        {
            if (!bLayout.Visible) return;
            bLayout.Location = new Point(columnWidth - bLayout.Width, top + Math.Max(0, (Dpi.S(34) - bLayout.Height) / 2));
            bLayout.BringToFront();
        }

        // Shows the page again. showMachine opens a machine by its key.
        public void Fill(OverviewData o, List<RecentMachine> recent, bool connected, Action<string> showMachine, Action<string> showFilter, Action health, Action settings, Action help)
        {
            Clear();
            cardRow = BuildCard();
            if (cardRow != null) Add(cardRow);
            if (!connected)
            {
                Add(new SettingRow(Glyphs3.Server, "Connect to a site", "PxeVice has not read a site yet. Check the site server under Site in Settings, or press Refresh.", new ButtonStrip(Small("Settings", settings))));
            }
            else
            {
                SettingRow head = new SettingRow(o.NeedAttention == 0 ? Glyphs3.Accept : Glyphs3.Warning, o.Headline, o.Lead, null);
                if (o.NotServiced > 0) { head.Danger = true; head.RiskTag = o.NotServiced + " not serviced"; }
                Add(head);

                if (o.Attention.Count > 0)
                {
                    Add(new SectionTitle("Needs a look"));
                    int shown = 0;
                    foreach (Machine m in o.Attention)
                    {
                        if (++shown > 6) break;
                        Machine one = m;
                        string when = m.LastSeenUtc.HasValue ? Txt.Ago(m.LastSeenUtc, DateTime.UtcNow) : "";
                        SettingRow r = new SettingRow(Glyphs2.Device, m.Name, m.Found + (when.Length > 0 ? " · " + when : "") + (m.MacAddress != null ? " · " + m.MacAddress : ""), new ButtonStrip(Small("Open", delegate { showMachine(one.Key); })));
                        if (m.NotServiced) { r.Danger = true; r.RiskTag = "Not serviced"; }
                        Add(r);
                    }
                    if (o.Attention.Count > 6)
                        Add(new SettingRow(Glyphs2.Folder, "All " + o.Attention.Count + " machines", "The other " + (o.Attention.Count - 6) + " are on " + Wording.Place("Machines") + ".", new ButtonStrip(Small("Show all", delegate { showFilter(null); }))));
                }

                if (o.Reasons.Count > 0)
                {
                    Add(new SectionTitle("What is left behind"));
                    int n = 0;
                    foreach (KeyValuePair<string, int> k in o.Reasons)
                    {
                        if (++n > 5) break;
                        string key = k.Key;
                        Add(new SettingRow(Glyphs3.History, k.Key, k.Value + (k.Value == 1 ? " machine" : " machines"), new ButtonStrip(Small("Show", delegate { showFilter(key); }))));
                    }
                }
            }

            if (recent.Count > 0)
            {
                Add(new SectionTitle("Opened lately"));
                foreach (RecentMachine r in recent)
                {
                    string key = r.Key;
                    Add(new SettingRow(Glyphs3.History, r.Name, "Open it again.", new ButtonStrip(Small("Open", delegate { showMachine(key); }))));
                }
            }

            Add(new SectionTitle("Start here"));
            Add(new SettingRow(Glyphs3.Network, "PXE health of the site", "Points, services, unknown computer support, the deployment to All Unknown Computers and the boot image. A single machine cannot boot while one of them is wrong.", new ButtonStrip(Small("Check", health))));
            Add(new SettingRow(Glyphs2.Help, "Why does a machine not PXE boot?", "Select it on " + Wording.Place("Machines") + ". PxeVice says in plain words what decides it, and what to do.", new ButtonStrip(Small("Help", help))));
            Relayout();
        }
    }
}

namespace PxeVice
{
    using System;
    using System.Collections.Generic;
    using System.Windows.Forms;

    public sealed partial class MainForm
    {
        string overviewSignature = "";
        const int WM_APPCOMMAND = 0x0319, AppBack = 1, AppForward = 2;

        // The mouse's back and forward buttons arrive as app commands, whatever control has the focus.
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_APPCOMMAND)
            {
                int cmd = (int)(((long)m.LParam >> 16) & 0xFFF);
                if (cmd == AppBack) { GoBack(); m.Result = (IntPtr)1; return; }
                if (cmd == AppForward) { GoForward(); m.Result = (IntPtr)1; return; }
            }
            base.WndProc(ref m);
        }

        // The tab of the classic layout that shows what the window shows now: the tab, or the tab of the page in the new
        // layout. -1 on a page without a tab (Health and Settings).
        int CurrentTab()
        {
            return newLayout ? ShellPages.ClassicTabOf(activeId) : tabs.Selected;
        }

        string SelectedKey()
        {
            if (CurrentTab() != TabMachines) return null;
            List<Machine> sel = machines.SelectedItems;
            return sel != null && sel.Count == 1 ? sel[0].Key : null;
        }

        // Where the window is now, for Back and Forward.
        NavEntry CurrentEntry()
        {
            if (!newLayout) return new NavEntry(tabs.Selected, SelectedKey());
            NavEntry e = new NavEntry(ShellPages.ClassicTabOf(activeId), SelectedKey());
            e.Page = activeId;
            e.State = activePage != null ? activePage.SaveState() : null;
            return e;
        }

        // Remembers where the user is, for Back and Forward. The same place takes the newer state.
        void Visited()
        {
            if (navigating) return;
            nav.Go(CurrentEntry());
            SyncNav();
        }

        // A machine was opened: it is remembered on the Overview.
        void OpenedMachine(List<Machine> sel)
        {
            if (sel == null || sel.Count != 1 || demo && Program.Start.Shot != null) return;
            RecentStore.Push(new PrefsSettingStore(), sel[0].Key, sel[0].Name);
        }

        void Go(NavEntry e)
        {
            if (e == null) return;
            navigating = true;
            try
            {
                string page = e.Page ?? ShellPages.NewPageOf(e.Tab);
                string state = e.State;
                if (state == null && e.Key != null) state = PlaceState.Make("view", "machines", "chip", "all", "sel", e.Key);
                if (newLayout)
                {
                    ShowShellPage(page, state, false);
                    ApplyPageState(page, state, e.Key);
                }
                else
                {
                    int tab = e.Tab >= 0 ? e.Tab : ShellPages.ClassicTabOf(page);
                    if (tab < 0) tab = TabOverview;
                    int before = tabs.Selected;
                    tabs.Selected = tab;
                    if (before == tab) ShowView();
                    ApplyPageState(ShellPages.NewPageOf(tab), state, e.Key);
                }
            }
            finally { navigating = false; }
            SyncNav();
        }

        void GoBack() { Go(nav.Back()); }
        void GoForward() { Go(nav.Forward()); }

        // What a page keeps for Back: the filter, the search and the selection.
        void ApplyPageState(string page, string state, string key)
        {
            if (page == ShellPages.Machines)
            {
                string chip = PlaceState.Get(state, "chip");
                if (chip != null || key != null || state != null)
                {
                    SetFilterState(chip == null || chip == "all" ? null : chip);
                    SetSearchQuiet(PlaceState.Get(state, "q") ?? "");
                    BindMachines();
                    BindRequests();
                    string sel = key ?? PlaceState.Get(state, "sel");
                    if (sel != null) foreach (Machine m in machines.Rows) if (m.Key == sel) { machines.Select(m); break; }
                }
            }
            else if (page == ShellPages.Boots && state != null)
            {
                SetSearchQuiet(PlaceState.Get(state, "q") ?? "");
                BindMachines();
                BindRequests();
                string sel = PlaceState.Get(state, "sel");
                if (sel != null) foreach (PxeRequest r in requests.Rows) if (RequestId(r) == sel) { requests.Select(r); break; }
            }
        }

        string MachinesState()
        {
            List<Machine> sel = machines.SelectedItems;
            return PlaceState.Make("view", "machines", "chip", chipFilter ?? "all", "q", search.Text.Trim(), "sel", sel != null && sel.Count == 1 ? sel[0].Key : null);
        }

        string BootsState()
        {
            PxeRequest cur = requests.Current;
            return PlaceState.Make("view", "boots", "q", search.Text.Trim(), "sel", cur != null ? RequestId(cur) : null);
        }

        void SetSearchQuiet(string text)
        {
            searchTimer.Stop();
            if (search.Text != text) search.Text = text;
            searchTimer.Stop();
        }

        void ShowMachineByKey(string key)
        {
            if (data == null) return;
            foreach (Machine m in data.Machines)
                if (m.Key == key) { SelectTab(TabMachines); Reveal(m); Visited(); return; }
            Status("That machine is not in the list now. Its PXE flags or records may have been cleared.");
        }

        void ShowFilterText(string text)
        {
            SelectTab(TabMachines);
            Filter(null);
            search.Text = text ?? "";
            searchTimer.Stop();
            BindMachines();
            Visited();
        }

        void RefreshOverview()
        {
            int hours = Math.Max(1, Prefs.GetInt("RequestHours", 24));
            OverviewData o = PxeOverview.From(data, DateTime.UtcNow, hours);
            List<RecentMachine> recent = RecentStore.Load(new PrefsSettingStore());
            // The page is only made again when it says something different, so it does not jump while the user scrolls.
            System.Text.StringBuilder sig = new System.Text.StringBuilder(o.Headline + "|" + o.Lead + "|" + (data != null));
            foreach (Machine m in o.Attention) sig.Append(m.Key).Append(m.Found).Append(';');
            foreach (System.Collections.Generic.KeyValuePair<string, int> k in o.Reasons) sig.Append(k.Key).Append(k.Value).Append(';');
            foreach (RecentMachine r in recent) sig.Append(r.Key).Append(r.Name).Append(';');
            if (sig.ToString() == overviewSignature) return;
            overviewSignature = sig.ToString();
            overview.Fill(o, recent, data != null, ShowMachineByKey, ShowFilterText, delegate { OpenHealth(); }, delegate { OpenSettings(); }, delegate { About(); });
        }
    }
}
