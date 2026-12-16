namespace PxeVice
{
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using System.Drawing.Drawing2D;
    using System.Windows.Forms;

    // The icons of the new layout, from the icon fonts (Segoe Fluent Icons and Segoe MDL2 Assets).
    public static class ShellGlyphs
    {
        public const string Overview = "", Machines = "", Boots = "", Flags = "", Activity = "",
            Health = "", Settings = "", Help = "", Fold = "", Log = "", WatchWindow = "",
            ActivityLog = "", Tools = "", Back = "", Forward = "", Search = "", Clear = "";

        public static string Of(string pageId)
        {
            switch (pageId)
            {
                case ShellPages.Overview: return Overview;
                case ShellPages.Machines: return Machines;
                case ShellPages.Boots: return Boots;
                case ShellPages.Flags: return Flags;
                case ShellPages.Activity: return Activity;
                case ShellPages.Health: return Health;
                case ShellPages.Settings: return Settings;
                default: return null;
            }
        }
    }

    // The mark of PxeVice, drawn from its own shapes.
    public sealed class BrandMark : FlatControl
    {
        public BrandMark()
        {
            Size = new Size(Dpi.S(28), Dpi.S(28));
            TabStop = false;
            SetStyle(ControlStyles.Selectable, false);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Parent != null ? Parent.BackColor : T.Bg);
            Draw.Mark(e.Graphics, new RectangleF(0, 0, Width, Height));
        }
    }

    // The sidebar of the new layout: the pages, then the tools, and at the bottom Settings, Help and Fold.
    public sealed class ShellSidebar : FlatControl
    {
        public const string Tools = "tools", PxeLog = "pxelog", WatchWindow = "watchwindow", ActivityLog = "activitylog",
            Help = "help", Fold = "fold";

        sealed class Item
        {
            public string Id, Label, Glyph;
            public bool Bottom, Tool;
        }

        sealed class Row
        {
            public Item Item;
            public Rectangle R;
        }

        static Item I(string id, string label, string glyph, bool bottom, bool tool)
        {
            Item i = new Item();
            i.Id = id;
            i.Label = label;
            i.Glyph = glyph;
            i.Bottom = bottom;
            i.Tool = tool;
            return i;
        }

        static readonly Item[] pages =
        {
            I(ShellPages.Overview, ShellPages.Label(ShellPages.Overview), ShellGlyphs.Overview, false, false),
            I(ShellPages.Machines, ShellPages.Label(ShellPages.Machines), ShellGlyphs.Machines, false, false),
            I(ShellPages.Boots, ShellPages.Label(ShellPages.Boots), ShellGlyphs.Boots, false, false),
            I(ShellPages.Flags, ShellPages.Label(ShellPages.Flags), ShellGlyphs.Flags, false, false),
            I(ShellPages.Activity, ShellPages.Label(ShellPages.Activity), ShellGlyphs.Activity, false, false),
            I(ShellPages.Health, ShellPages.Label(ShellPages.Health), ShellGlyphs.Health, false, false),
        };

        static readonly Item[] tools =
        {
            I(PxeLog, "SMSPXE.log", ShellGlyphs.Log, false, true),
            I(WatchWindow, "Watch window", ShellGlyphs.WatchWindow, false, true),
            I(ActivityLog, "Activity log", ShellGlyphs.ActivityLog, false, true),
        };

        static readonly Item toolsRow = I(Tools, "Tools", ShellGlyphs.Tools, false, true);

        static readonly Item[] bottom =
        {
            I(ShellPages.Settings, ShellPages.Label(ShellPages.Settings), ShellGlyphs.Settings, true, false),
            I(Help, "Help", ShellGlyphs.Help, true, false),
            I(Fold, "Fold to icons", ShellGlyphs.Fold, true, false),
        };

        public static int OpenWidth { get { return Dpi.S(208); } }
        public static int FoldedWidth { get { return Dpi.S(56); } }

        readonly ToolTip tip = new ToolTip();
        readonly BrandMark brand = new BrandMark();
        readonly Dictionary<string, string> badges = new Dictionary<string, string>();
        readonly Dictionary<string, bool> alerts = new Dictionary<string, bool>();
        readonly List<Row> rows = new List<Row>();
        Rectangle toolsLabel = Rectangle.Empty;
        string selected = ShellPages.Overview;
        int hot = -1, cursor, rowH, laidHeight = -1, laidWidth = -1;
        bool folded, toolsCollapsed;
        public event Action<string> Picked;

        public ShellSidebar()
        {
            TabStop = true;
            Cursor = Cursors.Hand;
            AccessibleName = "Main";
            AccessibleRole = AccessibleRole.List;
            Dock = DockStyle.Left;
            Width = OpenWidth;
            Controls.Add(brand);
            brand.Cursor = Cursors.Default;
            LayoutBrand();
        }

        public bool Folded
        {
            get { return folded; }
            set
            {
                if (folded == value && Width == (value ? FoldedWidth : OpenWidth)) return;
                folded = value;
                Width = folded ? FoldedWidth : OpenWidth;
                laidWidth = -1;
                LayoutBrand();
                Invalidate();
            }
        }

        public string Selected
        {
            get { return selected; }
            set { if (selected == value) return; selected = value; Invalidate(); }
        }

        // A short text at the right of a page, such as the number of machines. alert: in the colour of a problem.
        public void SetBadge(string id, string text, bool alert)
        {
            string old;
            badges.TryGetValue(id, out old);
            bool oldAlert;
            alerts.TryGetValue(id, out oldAlert);
            if ((old ?? "") == (text ?? "") && oldAlert == alert) return;
            badges[id] = text ?? "";
            alerts[id] = alert;
            Invalidate();
        }

        void LayoutBrand()
        {
            brand.Location = new Point(folded ? (FoldedWidth - brand.Width) / 2 : Dpi.S(20), Dpi.S(14));
        }

        // The rows and where they are. Made again when the size changes.
        void Rows()
        {
            if (laidHeight == Height && laidWidth == Width) return;
            laidHeight = Height;
            laidWidth = Width;
            SidebarFit.Fit(Height, Dpi.Scale, out rowH, out toolsCollapsed);
            rows.Clear();
            toolsLabel = Rectangle.Empty;
            int w = Math.Max(0, Width - Dpi.S(16));
            int y = Dpi.S(14) + brand.Height + Dpi.S(18);
            foreach (Item it in pages)
            {
                Row r = new Row();
                r.Item = it;
                r.R = new Rectangle(Dpi.S(8), y, w, rowH - Dpi.S(4));
                rows.Add(r);
                y += rowH;
            }
            if (toolsCollapsed)
            {
                Row r = new Row();
                r.Item = toolsRow;
                r.R = new Rectangle(Dpi.S(8), y + Dpi.S(4), w, rowH - Dpi.S(4));
                rows.Add(r);
            }
            else
            {
                y += Dpi.S(6);
                toolsLabel = new Rectangle(Dpi.S(8), y, w, Dpi.S(20));
                y += Dpi.S(20);
                foreach (Item it in tools)
                {
                    Row r = new Row();
                    r.Item = it;
                    r.R = new Rectangle(Dpi.S(8), y, w, rowH - Dpi.S(4));
                    rows.Add(r);
                    y += rowH;
                }
            }
            int by = Height - Dpi.S(10) - bottom.Length * rowH;
            foreach (Item it in bottom)
            {
                Row r = new Row();
                r.Item = it;
                r.R = new Rectangle(Dpi.S(8), by, w, rowH - Dpi.S(4));
                rows.Add(r);
                by += rowH;
            }
        }

        public Rectangle BoundsOf(string id)
        {
            Rows();
            foreach (Row r in rows) if (r.Item.Id == id) return r.R;
            return Rectangle.Empty;
        }

        // The tools, in the order they show, with their ids and labels, for the menu of the folded tools.
        public static string[][] ToolList()
        {
            string[][] l = new string[tools.Length][];
            for (int i = 0; i < tools.Length; i++) l[i] = new string[] { tools[i].Id, tools[i].Label };
            return l;
        }

        int IndexAt(Point p)
        {
            Rows();
            for (int i = 0; i < rows.Count; i++) if (rows[i].R.Contains(p)) return i;
            return -1;
        }

        int SelectedIndex
        {
            get
            {
                Rows();
                for (int i = 0; i < rows.Count; i++) if (rows[i].Item.Id == selected) return i;
                return -1;
            }
        }

        string LabelOf(Item it)
        {
            return it.Id == Fold && folded ? "Unfold" : it.Label;
        }

        void Pick(int i)
        {
            Rows();
            if (i < 0 || i >= rows.Count) return;
            cursor = i;
            if (Picked != null) Picked(rows[i].Item.Id);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            laidWidth = -1;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Rows();
            g.Clear(T.Bg);
            using (Pen p = new Pen(T.Divider)) g.DrawLine(p, Width - 1, 0, Width - 1, Height);
            bool icons = Fonts.Icons != null;
            if (!folded) Draw.Text(g, "PxeVice", Fonts.Title, new Rectangle(brand.Right + Dpi.S(10), brand.Top, Width - brand.Right - Dpi.S(16), brand.Height), T.Text, Draw.Line);
            if (!toolsLabel.IsEmpty)
            {
                if (folded) using (Pen p = new Pen(T.Divider)) g.DrawLine(p, Dpi.S(16), toolsLabel.Y + toolsLabel.Height / 2, Width - Dpi.S(17), toolsLabel.Y + toolsLabel.Height / 2);
                else Draw.Text(g, "TOOLS", Fonts.SmallSemibold, new Rectangle(toolsLabel.X + Dpi.S(14), toolsLabel.Y, toolsLabel.Width - Dpi.S(14), toolsLabel.Height), T.Text3, Draw.Line);
            }
            for (int i = 0; i < rows.Count; i++)
            {
                Item it = rows[i].Item;
                Rectangle r = rows[i].R;
                bool sel = it.Id == selected;
                if (sel)
                {
                    Shapes.Fill(g, r, Dpi.S(8), Theme.Mix(T.Bg, T.Accent, T.IsDark ? 0.22f : 0.13f));
                    Shapes.Fill(g, new RectangleF(r.X, r.Y + Dpi.S(10), Dpi.S(3), r.Height - Dpi.S(20)), 1.5f, T.Accent);
                }
                else if (i == hot) Shapes.Fill(g, r, Dpi.S(8), T.Hover);
                Color fg = sel ? T.Text : T.Text2;
                Font f = sel ? Fonts.UiSemibold : Fonts.Ui;
                string label = LabelOf(it);
                bool fold = it.Id == Fold;
                if (folded)
                {
                    if (fold) Draw.Text(g, "»", f, r, fg, Draw.Line | TextFormatFlags.HorizontalCenter);
                    else if (icons) Draw.Glyph(g, it.Glyph, r, sel ? T.Accent : fg);
                    else Draw.Text(g, label.Substring(0, 1), f, r, sel ? T.Accent : fg, Draw.Line | TextFormatFlags.HorizontalCenter);
                    string bt;
                    if (badges.TryGetValue(it.Id, out bt) && bt.Length > 0 && alerts[it.Id])
                    {
                        int d = Dpi.S(8);
                        using (SolidBrush b = new SolidBrush(T.ErrFg)) { g.SmoothingMode = SmoothingMode.AntiAlias; g.FillEllipse(b, r.Right - d - Dpi.S(6), r.Y + Dpi.S(6), d, d); }
                    }
                }
                else if (fold)
                {
                    Draw.Text(g, "« " + label, f, new Rectangle(r.X + Dpi.S(14), r.Y, r.Width - Dpi.S(20), r.Height), T.Text3, Draw.Line);
                }
                else
                {
                    int x = r.X + Dpi.S(14);
                    if (icons)
                    {
                        Draw.Glyph(g, it.Glyph, new Rectangle(x - Dpi.S(2), r.Y, Dpi.S(20), r.Height), sel ? T.Accent : fg);
                        x += Dpi.S(30);
                    }
                    int right = r.Right - Dpi.S(8);
                    string badge;
                    if (badges.TryGetValue(it.Id, out badge) && badge.Length > 0)
                    {
                        int bw = Draw.Measure(badge, Fonts.Small).Width + Dpi.S(4);
                        Draw.Text(g, badge, Fonts.Small, new Rectangle(right - bw, r.Y, bw, r.Height), alerts[it.Id] ? T.ErrFg : T.Text3, Draw.Line | TextFormatFlags.Right);
                        right -= bw + Dpi.S(6);
                    }
                    Draw.Text(g, label, f, new Rectangle(x, r.Y, Math.Max(0, right - x), r.Height), fg, Draw.Line);
                }
            }
            if (Focused && ShowFocusCues && cursor >= 0 && cursor < rows.Count) Shapes.Stroke(g, rows[cursor].R, Dpi.S(8), T.Text, 2f);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int i = IndexAt(e.Location);
            if (i != hot)
            {
                hot = i;
                Invalidate();
                tip.SetToolTip(this, folded && i >= 0 ? LabelOf(rows[i].Item) : null);
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hot = -1;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            Pick(IndexAt(e.Location));
            base.OnMouseClick(e);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            Keys k = keyData & Keys.KeyCode;
            return k == Keys.Up || k == Keys.Down || k == Keys.Enter || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Up) { MoveCursor(-1); e.Handled = true; }
            else if (e.KeyCode == Keys.Down) { MoveCursor(1); e.Handled = true; }
            else if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) { Pick(cursor); e.Handled = true; }
            base.OnKeyDown(e);
        }

        // The arrow keys move the cursor; a screen reader hears the item it is on.
        void MoveCursor(int d)
        {
            Rows();
            cursor = Math.Max(0, Math.Min(rows.Count - 1, cursor + d));
            Invalidate();
            if (IsHandleCreated && cursor < rows.Count) AccessibilityNotifyClients(AccessibleEvents.Focus, cursor);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            int s = SelectedIndex;
            if (s >= 0) cursor = s;
            Invalidate();
            base.OnGotFocus(e);
        }

        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void Dispose(bool disposing)
        {
            if (disposing) tip.Dispose();
            base.Dispose(disposing);
        }
    }

    // A field with a chevron that opens a menu, drawn like the field of the search. Greys out when it does not apply.
    public class ShellDrop : FlatControl
    {
        public int MinWidth;
        // The range button carries the accent.
        public bool Accented;

        public ShellDrop(string text)
        {
            Text = text;
            AccessibleRole = AccessibleRole.ButtonDropDown;
            Cursor = Cursors.Hand;
            Height = Dpi.S(32);
            TabStop = true;
            Fit();
        }

        public void Fit()
        {
            Width = Math.Max(MinWidth, Dpi.S(12) + Draw.Measure(Text, Fonts.Ui).Width + Dpi.S(14) + Dpi.S(10) + Dpi.S(10));
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            Fit();
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            TabStop = Enabled;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : T.Bg);
            bool on = Enabled;
            bool focus = on && Focused && ShowFocusCues;
            float w = focus ? 1.5f : 1f;
            RectangleF r = new RectangleF(w / 2, w / 2, Width - w - 0.5f, Height - w - 0.5f);
            Color fill = !on ? T.Bg : Accented ? Theme.Mix(T.Field, T.Accent, T.IsDark ? 0.18f : 0.1f) : down ? T.Pressed : hover ? Theme.Mix(T.Field, T.Hover, 0.8f) : T.Field;
            Shapes.Fill(g, r, Dpi.S(8), fill);
            Shapes.Stroke(g, r, Dpi.S(8), focus ? T.Accent : !on ? T.Divider : Accented ? T.Accent : hover ? T.Text3 : T.FieldStroke, w);
            Color fg = on ? T.Text : T.Text3;
            int cw = Dpi.S(10);
            Draw.Text(g, Text, Accented && on ? Fonts.UiSemibold : Fonts.Ui, new Rectangle(Dpi.S(12), 0, Width - Dpi.S(12) - cw - Dpi.S(20), Height), fg, Draw.Line);
            float cx = Width - Dpi.S(12) - cw / 2f, cy = Height / 2f;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen p = new Pen(on ? T.Text2 : T.Text3, Math.Max(1.25f, Dpi.S(1.5f))))
            {
                p.StartCap = p.EndCap = LineCap.Round;
                p.LineJoin = LineJoin.Round;
                g.DrawLines(p, new PointF[] { new PointF(cx - cw / 2f, cy - cw / 4f), new PointF(cx, cy + cw / 4f), new PointF(cx + cw / 2f, cy - cw / 4f) });
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter || e.KeyCode == Keys.Down) { OnClick(EventArgs.Empty); e.Handled = true; }
            base.OnKeyDown(e);
        }

        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
    }

    // "PXE boots from the last 24 hours", for the Overview and the PXE boots page. The window changes the setting.
    public sealed class RangeButton : ShellDrop
    {
        public static readonly int[] Hours = { 1, 4, 24, 72 };

        int hours = 24;
        bool shortText;
        public Action<int> Chosen;
        readonly Func<Theme> theme;

        public RangeButton(Func<Theme> theme) : base(LabelOf(24, false))
        {
            this.theme = theme;
            Accented = true;
            MinWidth = Dpi.S(130);
            AccessibleName = "PXE boots from the last";
            Fit();
            Click += Safe.Wrap(delegate { Menu().Show(this, new Point(0, Height)); });
        }

        public static string LabelOf(int h, bool shortForm)
        {
            if (shortForm) return h % 24 == 0 ? (h / 24) + " d" : h + " h";
            if (h == 1) return "Last hour";
            return h % 24 == 0 ? (h == 24 ? "Last 24 hours" : "Last " + (h / 24) + " days") : "Last " + h + " hours";
        }

        public int Value
        {
            get { return hours; }
            set { hours = value; Text = LabelOf(hours, shortText); }
        }

        public bool Short
        {
            get { return shortText; }
            set { shortText = value; Text = LabelOf(hours, shortText); }
        }

        ContextMenuStrip Menu()
        {
            ContextMenuStrip m = Menus.New(theme());
            foreach (int h in Hours)
            {
                int pick = h;
                Menus.Add(m, LabelOf(pick, false), delegate { if (Chosen != null) Chosen(pick); }).Checked = pick == hours;
            }
            return m;
        }
    }

    // The search of the top bar: it holds the search box of the window, so the same text filters both lists.
    public sealed class ShellSearch : FlatControl
    {
        public const string Label = "Search machines and PXE boots";
        readonly TextBox box;
        Rectangle clear = Rectangle.Empty;
        bool overClear;

        public ShellSearch(TextBox box)
        {
            this.box = box;
            Height = Dpi.S(32);
            TabStop = false;
            Cursor = Cursors.IBeam;
            AccessibleName = "Search";
            box.TextChanged += delegate { Place(); Invalidate(); };
            box.GotFocus += delegate { Invalidate(); };
            box.LostFocus += delegate { Invalidate(); };
        }

        public TextBox Box { get { return box; } }

        // Takes the box in (or gives it back to the caller, who puts it elsewhere).
        public void Hold()
        {
            if (box.Parent != this) Controls.Add(box);
            box.BorderStyle = BorderStyle.None;
            box.Margin = Padding.Empty;
            Place();
        }

        public void Release()
        {
            if (box.Parent == this) Controls.Remove(box);
            box.BorderStyle = BorderStyle.FixedSingle;
        }

        public override void ApplyTheme(Theme t)
        {
            base.ApplyTheme(t);
            box.BackColor = t.Field;
            box.ForeColor = t.Text;
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Place();
        }

        // The box is only as wide as the caret while it is empty, so the hint can be drawn beside it.
        void Place()
        {
            if (box.Parent != this) return;
            int left = Dpi.S(32);
            int room = Math.Max(Dpi.S(8), Width - left - Dpi.S(30));
            int h = box.PreferredHeight;
            box.SetBounds(left, (Height - h) / 2, box.Text.Length == 0 ? Dpi.S(4) : room, h);
            clear = box.Text.Length > 0 ? new Rectangle(Width - Dpi.S(28), (Height - Dpi.S(22)) / 2, Dpi.S(22), Dpi.S(22)) : Rectangle.Empty;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (!clear.IsEmpty && clear.Contains(e.Location)) { box.Text = ""; box.Focus(); return; }
            box.Focus();
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            bool over = !clear.IsEmpty && clear.Contains(e.Location);
            if (over != overClear) { overClear = over; Cursor = over ? Cursors.Hand : Cursors.IBeam; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : T.Bg);
            bool focus = box.Focused;
            float w = focus ? 1.5f : 1f;
            RectangleF r = new RectangleF(w / 2, w / 2, Width - w - 0.5f, Height - w - 0.5f);
            Shapes.Fill(g, r, Dpi.S(8), T.Field);
            Shapes.Stroke(g, r, Dpi.S(8), focus ? T.Accent : hover ? T.Text3 : T.FieldStroke, w);
            Magnifier(g, new PointF(Dpi.S(17), Height / 2f - Dpi.S(1)), Dpi.S(5), focus || box.Text.Length > 0 ? T.Accent : T.Text3);
            if (box.Text.Length == 0)
            {
                string hint = Width >= Dpi.S(260) ? Label + " (Ctrl+F)" : Width >= Dpi.S(190) ? Label : "Search";
                int hx = box.Right + Dpi.S(2);
                Draw.Text(g, hint, Fonts.Ui, new Rectangle(hx, 0, Math.Max(0, Width - hx - Dpi.S(10)), Height), T.Text3, Draw.Line);
            }
            if (!clear.IsEmpty)
            {
                float cx = clear.X + clear.Width / 2f, cy = clear.Y + clear.Height / 2f, d = Dpi.S(4);
                if (overClear) Shapes.Fill(g, clear, Dpi.S(6), T.Hover);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (Pen p = new Pen(overClear ? T.Text : T.Text2, 1.5f))
                {
                    p.StartCap = p.EndCap = LineCap.Round;
                    g.DrawLine(p, cx - d, cy - d, cx + d, cy + d);
                    g.DrawLine(p, cx - d, cy + d, cx + d, cy - d);
                }
            }
        }

        // A magnifying glass, drawn so it does not need the icon font.
        public static void Magnifier(Graphics g, PointF c, float rad, Color color)
        {
            GraphicsState st = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen p = new Pen(color, 1.5f))
            {
                p.StartCap = p.EndCap = LineCap.Round;
                g.DrawEllipse(p, c.X - rad, c.Y - rad, rad * 2, rad * 2);
                float k = rad * 0.72f;
                g.DrawLine(p, c.X + k, c.Y + k, c.X + rad * 1.75f, c.Y + rad * 1.75f);
            }
            g.Restore(st);
        }
    }

    // The bar over every page of the new layout: Back and Forward, the site, one search, the range, and the main buttons.
    public sealed class ShellTopBar : Panel, IThemed
    {
        public readonly FlatButton Back = new FlatButton("", ShellGlyphs.Back);
        public readonly FlatButton Forward = new FlatButton("", ShellGlyphs.Forward);
        public readonly FlatButton Commands = new FlatButton("", ShellGlyphs.Search);
        public readonly ShellDrop SiteDrop = new ShellDrop("Site");
        public readonly ShellSearch Search;
        public readonly RangeButton Range;
        // Buttons the window owns, from left to right: Watch, Refresh, Reset, Export, Theme.
        readonly List<FlatButton> buttons = new List<FlatButton>();
        readonly ToolTip tip = new ToolTip();
        Theme theme = Theme.Light();
        string sumA = "", sumB = "";
        Rectangle sumRect = Rectangle.Empty;
        int mode = TopBarFit.Full;
        bool placing;

        public ShellTopBar(TextBox searchBox, Func<Theme> themeOf)
        {
            Dock = DockStyle.Top;
            Height = Dpi.S(52);
            Visible = false;
            DoubleBuffered = true;
            AccessibleName = "Top bar";
            Search = new ShellSearch(searchBox);
            Range = new RangeButton(themeOf);
            SiteDrop.MinWidth = Dpi.S(110);
            SiteDrop.AccessibleName = "Site";
            SiteDrop.Fit();
            if (Fonts.Icons == null) { Back.Text = "‹"; Forward.Text = "›"; Commands.Text = "Commands"; }
            foreach (FlatButton b in new FlatButton[] { Back, Forward, Commands }) { b.Compact = true; b.AutoWidth(); }
            Back.AccessibleName = "Back";
            Forward.AccessibleName = "Forward";
            Commands.AccessibleName = "Commands";
            tip.SetToolTip(Back, "Back (Alt+Left, or the mouse back button)");
            tip.SetToolTip(Forward, "Forward (Alt+Right)");
            tip.SetToolTip(Commands, "Search and commands: a machine, an action, a page or a setting (Ctrl+K)");
            tip.SetToolTip(SiteDrop, "The site PxeVice reads. Switch between saved sites.");
            Controls.Add(Back);
            Controls.Add(Forward);
            Controls.Add(SiteDrop);
            Controls.Add(Search);
            Controls.Add(Range);
            Controls.Add(Commands);
            Place();
        }

        // The buttons of the window that live in the bar while the new layout shows.
        public void Take(params FlatButton[] list)
        {
            foreach (FlatButton b in list)
            {
                buttons.Add(b);
                Controls.Add(b);
            }
            Place();
        }

        public void GiveBack()
        {
            foreach (FlatButton b in buttons) Controls.Remove(b);
            buttons.Clear();
        }

        public int Mode
        {
            get { return mode; }
        }

        // The width of the bar changed how much of it shows (TopBarFit). The window makes its buttons shorter or longer.
        public event EventHandler ModeChanged;

        // Lays the bar out again, after a button got another text.
        public void Refit()
        {
            Place();
        }

        public void SetSite(string text, string tooltip)
        {
            SiteDrop.Text = text;
            tip.SetToolTip(SiteDrop, tooltip);
            Place();
        }

        // The summary between the search and the range: "8 machines" and, in red, "4 not serviced".
        public void SetSummary(string a, string b)
        {
            a = a ?? "";
            b = b ?? "";
            if (a == sumA && b == sumB) return;
            sumA = a;
            sumB = b;
            Place();
            Invalidate();
        }

        public string SummaryText { get { return sumB.Length == 0 ? sumA : sumA + " · " + sumB; } }

        public void SetRangeEnabled(bool on, string why)
        {
            Range.Enabled = on;
            tip.SetToolTip(Range, on ? "How far back PXE boots are shown" : why);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            int m = TopBarFit.Mode(Width, Dpi.Scale);
            if (m != mode)
            {
                mode = m;
                if (ModeChanged != null) ModeChanged(this, EventArgs.Empty);
            }
            Place();
        }

        // Left: Back, Forward, the site. Right: the range and the buttons. The search takes what is left, and when it
        // would be too small the least needed things go: Commands, Theme, the range, the site, Export.
        void Place()
        {
            if (placing || Search == null || Range == null || Width <= 0) return;
            placing = true;
            try
            {
                int pad = Dpi.S(16), gap = Dpi.S(6), y = (Height - Dpi.S(32)) / 2;
                bool tight = mode == TopBarFit.Tight;
                // What can go, the first to go first.
                List<Control> order = new List<Control>();
                // Export is an action, so it stays longer than the theme, which is in the command palette and on Ctrl+K as well.
                order.Add(Commands);
                foreach (FlatButton b in buttons) if (b.Tag != null && "theme".Equals(b.Tag)) order.Add(b);
                order.Add(Range);
                order.Add(SiteDrop);
                foreach (FlatButton b in buttons) if (b.Tag != null && "export".Equals(b.Tag)) order.Add(b);
                List<Control> hidden = new List<Control>();
                if (tight) hidden.AddRange(order);
                int minSearch = Dpi.S(mode == TopBarFit.Full ? 160 : 120), maxSearch = Dpi.S(420);
                int guard = 0;
                while (true)
                {
                    int x = pad;
                    Back.SetBounds(x, (Height - Back.Height) / 2, Back.Width, Back.Height);
                    x = Back.Right + Dpi.S(2);
                    Forward.SetBounds(x, (Height - Forward.Height) / 2, Forward.Width, Forward.Height);
                    x = Forward.Right + gap + Dpi.S(4);
                    if (!hidden.Contains(SiteDrop)) { SiteDrop.Location = new Point(x, y); x = SiteDrop.Right + gap; }
                    int right = Width - pad;
                    // Right to left: Commands, the buttons from the last, the range.
                    if (!hidden.Contains(Commands)) { Commands.Location = new Point(right - Commands.Width, (Height - Commands.Height) / 2); right = Commands.Left - gap; }
                    for (int i = buttons.Count - 1; i >= 0; i--)
                    {
                        FlatButton b = buttons[i];
                        if (hidden.Contains(b)) continue;
                        b.Location = new Point(right - b.Width, (Height - b.Height) / 2);
                        right = b.Left - gap;
                    }
                    if (!hidden.Contains(Range)) { Range.Location = new Point(right - Range.Width, y); right = Range.Left - gap; }
                    int sumW = sumA.Length + sumB.Length == 0 ? 0 : Draw.Measure(SummaryText, Fonts.Ui).Width + Dpi.S(8);
                    int room = right - x;
                    bool showSum = sumW > 0 && room - sumW - gap >= minSearch;
                    if (showSum) room -= sumW + gap;
                    if (room < minSearch && guard < order.Count)
                    {
                        Control next = null;
                        foreach (Control c in order) if (!hidden.Contains(c)) { next = c; break; }
                        if (next != null) { hidden.Add(next); guard++; continue; }
                    }
                    int sw = Math.Max(Dpi.S(60), Math.Min(maxSearch, room));
                    Search.SetBounds(x, y, sw, Dpi.S(32));
                    sumRect = showSum ? new Rectangle(Search.Right + gap, 0, sumW, Height) : Rectangle.Empty;
                    break;
                }
                foreach (Control c in new Control[] { SiteDrop, Range, Commands }) c.Visible = !hidden.Contains(c);
                foreach (FlatButton b in buttons) b.Visible = !hidden.Contains(b);
                Invalidate();
            }
            finally { placing = false; }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(theme.Bg);
            using (Pen p = new Pen(theme.Divider)) g.DrawLine(p, 0, Height - 1, Width, Height - 1);
            if (sumRect.IsEmpty) return;
            Rectangle r = sumRect;
            int wa = sumA.Length > 0 ? Draw.Measure(sumA, Fonts.Ui).Width : 0;
            if (sumA.Length > 0) Draw.Text(g, sumA, Fonts.Ui, new Rectangle(r.X, r.Y, wa + Dpi.S(4), r.Height), theme.Text2, Draw.Line);
            if (sumB.Length > 0)
            {
                string t = (sumA.Length > 0 ? "· " : "") + sumB;
                Draw.Text(g, t, Fonts.Ui, new Rectangle(r.X + wa + Dpi.S(6), r.Y, Math.Max(0, r.Width - wa - Dpi.S(6)), r.Height), theme.ErrFg, Draw.Line);
            }
        }

        public void ApplyTheme(Theme t)
        {
            theme = t;
            BackColor = t.Bg;
            ForeColor = t.Text;
            foreach (Control c in Controls) { IThemed th = c as IThemed; if (th != null) th.ApplyTheme(t); }
            Invalidate(true);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) tip.Dispose();
            base.Dispose(disposing);
        }
    }
}
