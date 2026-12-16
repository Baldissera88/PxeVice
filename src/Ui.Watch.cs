namespace PxeVice
{
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using System.Windows.Forms;

    // Glyphs of the Watch window, by code point.
    public static class WatchGlyphs
    {
        public const string Pin = "", Open = "", Stop = "";
    }

    // The content of the Watch window: the site, the counts since it opened, the last hour as bars and the newest PXE boots.
    public sealed class WatchView : FlatControl
    {
        public readonly FlatButton Pin, Open, Stop;
        public int Boots, Served, NotServiced, RowsWanted = WatchOptions.DefaultRows;
        public DateTime Since = DateTime.Now;
        public bool Paused;
        public string Names = "";
        public HourBars Hour = new HourBars();
        public List<WatchRow> Rows = new List<WatchRow>();
        public DateTime HourEnd = DateTime.Now;
        public int Selected = -1;
        public event Action<WatchRow> OpenRow;
        readonly List<KeyValuePair<Rectangle, int>> rowRects = new List<KeyValuePair<Rectangle, int>>();

        public WatchView()
        {
            TabStop = true;
            SetStyle(ControlStyles.Selectable, true);
            AccessibleName = "PXE boots";
            Pin = new FlatButton("", WatchGlyphs.Pin);
            Pin.Name = "WatchPin";
            Pin.AccessibleName = "Keep on top";
            Open = new FlatButton("Open in PxeVice", WatchGlyphs.Open);
            Open.Name = "WatchOpen";
            Stop = new FlatButton("Stop watching", WatchGlyphs.Stop);
            Stop.Name = "WatchStop";
            if (Fonts.Icons == null) Pin.Text = "Pin";
            Controls.Add(Pin);
            Controls.Add(Open);
            Controls.Add(Stop);
        }

        public override void ApplyTheme(Theme t)
        {
            base.ApplyTheme(t);
            foreach (Control c in Controls)
            {
                IThemed th = c as IThemed;
                if (th != null) th.ApplyTheme(t);
            }
        }

        static int Pad { get { return Dpi.S(14); } }
        int ButtonsY { get { return Pad + Fonts.UiSemibold.Height + Fonts.Small.Height + Dpi.S(8); } }
        int CountsY { get { return ButtonsY + Dpi.S(38); } }
        int HourY { get { return CountsY + Dpi.S(36); } }
        int HourH { get { return Height < Dpi.S(330) ? Dpi.S(30) : Dpi.S(40); } }
        int RowsY { get { return HourY + Fonts.Small.Height + Dpi.S(4) + HourH + Dpi.S(10); } }
        int RowH { get { return Math.Max(Dpi.S(24), Fonts.Mono.Height + Dpi.S(8)); } }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (Pin == null) return;
            int x = Pad, y = ButtonsY;
            Pin.Height = Open.Height = Stop.Height = Dpi.S(30);
            Pin.AutoWidth();
            Pin.Width = Math.Max(Pin.Width, Dpi.S(36));
            Open.AutoWidth();
            Stop.AutoWidth();
            Pin.Location = new Point(x, y);
            x += Pin.Width + Dpi.S(6);
            Open.Location = new Point(x, y);
            x += Open.Width + Dpi.S(6);
            Stop.Location = new Point(x, y);
        }

        // How many rows fit under the hour.
        public int Fit
        {
            get { return Math.Max(1, (Height - RowsY - Pad) / RowH); }
        }

        int RowAt(Point p)
        {
            foreach (KeyValuePair<Rectangle, int> kv in rowRects) if (kv.Key.Contains(p)) return kv.Value;
            return -1;
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            Focus();
            int r = RowAt(e.Location);
            if (r >= 0) { Selected = r; Invalidate(); }
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            int r = RowAt(e.Location);
            if (r >= 0 && r < Rows.Count && OpenRow != null) OpenRow(Rows[r]);
        }

        // Up and Down move through the rows shown.
        public bool Step(int dir)
        {
            int n = Math.Min(Rows.Count, Math.Min(RowsWanted, Fit));
            if (n == 0) return false;
            Selected = Selected < 0 ? 0 : Math.Max(0, Math.Min(n - 1, Selected + dir));
            Invalidate();
            return true;
        }

        public WatchRow SelectedRow
        {
            get { return Selected >= 0 && Selected < Rows.Count ? Rows[Selected] : (Rows.Count > 0 ? Rows[0] : null); }
        }

        void Chip(Graphics g, ref int x, int y, string text, bool hot, Color hotBg, Color hotFg)
        {
            int ch = Dpi.S(26);
            int w = Draw.Measure(text, Fonts.UiSemibold).Width + Dpi.S(22);
            Shapes.Fill(g, new RectangleF(x, y, w, ch), Dpi.S(6), hot ? hotBg : T.Card);
            Draw.Text(g, text, Fonts.UiSemibold, new Rectangle(x + Dpi.S(11), y, w - Dpi.S(14), ch), hot ? hotFg : T.Text2, Draw.Line);
            x += w + Dpi.S(8);
        }

        // dp01.contoso.local shows as dp01.
        static string ShortHost(string host)
        {
            if (string.IsNullOrEmpty(host)) return "";
            int dot = host.IndexOf('.');
            return dot > 0 ? host.Substring(0, dot) : host;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(T.Bg);
            int w = Width - Pad * 2;
            Draw.Text(g, "Watching" + (Paused ? "  ·  alerts paused" : ""), Fonts.UiSemibold, new Rectangle(Pad, Pad, w, Fonts.UiSemibold.Height), T.Text, Draw.Line);
            Draw.Text(g, Names, Fonts.Small, new Rectangle(Pad, Pad + Fonts.UiSemibold.Height, w, Fonts.Small.Height + 2), T.Text2, Draw.Line);

            // The counts since the window opened.
            int x = Pad, cy = CountsY;
            Chip(g, ref x, cy, WatchData.Count(Boots, "PXE boot", "PXE boots"), false, T.Card, T.Text2);
            Chip(g, ref x, cy, Served.ToString("N0") + " served", Served > 0, T.AccentSoft, T.Text);
            Chip(g, ref x, cy, NotServiced.ToString("N0") + " not serviced", NotServiced > 0, T.ErrBg, T.ErrFg);
            if (x < Width - Pad)
                Draw.Text(g, "since " + Since.ToString("HH:mm:ss"), Fonts.Small, new Rectangle(x, cy, Width - Pad - x, Dpi.S(26)), T.Text3, Draw.Line);

            // The last hour, a bar for each minute.
            int hy = HourY;
            Draw.Text(g, "Last hour", Fonts.SmallSemibold, new Rectangle(Pad, hy, w / 2, Fonts.Small.Height + 2), T.Text3, Draw.Line);
            Draw.Text(g, HourEnd.ToString("HH:mm"), Fonts.Small, new Rectangle(Pad + w / 2, hy, w - w / 2, Fonts.Small.Height + 2), T.Text3, Draw.Line | TextFormatFlags.Right);
            Rectangle strip = new Rectangle(Pad, hy + Fonts.Small.Height + Dpi.S(4), w, HourH);
            Shapes.Fill(g, strip, Dpi.S(5), T.Card);
            if (Hour.Peak > 0)
            {
                float bw = (float)(strip.Width - Dpi.S(8)) / WatchData.Buckets;
                float full = strip.Height - Dpi.S(8);
                float bottom = strip.Bottom - Dpi.S(4);
                for (int b = 0; b < WatchData.Buckets; b++)
                {
                    int n = Hour.Served[b] + Hour.NotServiced[b];
                    if (n == 0) continue;
                    float bx = strip.X + Dpi.S(4) + b * bw;
                    float eh = Hour.NotServiced[b] > 0 ? Math.Max((float)Dpi.S(2), full * Hour.NotServiced[b] / Hour.Peak) : 0;
                    float sh = Hour.Served[b] > 0 ? Math.Max((float)Dpi.S(2), full * Hour.Served[b] / Hour.Peak) : 0;
                    using (SolidBrush br = new SolidBrush(T.ErrFg)) if (eh > 0) g.FillRectangle(br, bx, bottom - eh, Math.Max(1f, bw - 1f), eh);
                    using (SolidBrush br = new SolidBrush(T.OkFg)) if (sh > 0) g.FillRectangle(br, bx, bottom - eh - sh, Math.Max(1f, bw - 1f), sh);
                }
            }
            else Draw.Text(g, "No PXE boots in the last hour.", Fonts.Small, strip, T.Text3, Draw.Line | TextFormatFlags.HorizontalCenter);

            // The newest PXE boots, newest first.
            int y = RowsY;
            rowRects.Clear();
            int count = Math.Min(Rows.Count, Math.Min(RowsWanted, Fit));
            if (count == 0)
            {
                Draw.Text(g, "Nothing yet. New PXE boots show here as they happen.", Fonts.Ui, new Rectangle(Pad, y, w, RowH), T.Text3, Draw.Line);
                return;
            }
            int rh = RowH;
            int tw = Draw.Measure("00:00:00", Fonts.Mono).Width + Dpi.S(8);
            for (int k = 0; k < count; k++)
            {
                WatchRow row = Rows[k];
                Rectangle r = new Rectangle(Pad, y, w, rh);
                rowRects.Add(new KeyValuePair<Rectangle, int>(r, k));
                Color bg = row.NotServiced ? T.ErrBg : ((k & 1) == 1 ? T.Zebra : T.Card);
                if (k == Selected) bg = Theme.Mix(bg, T.Accent, T.IsDark ? 0.24f : 0.14f);
                Shapes.Fill(g, r, Dpi.S(3), bg);
                Color fg = row.NotServiced ? T.ErrFg : T.Text;
                Draw.Text(g, row.Time, Fonts.Mono, new Rectangle(r.X + Dpi.S(8), r.Y, tw, rh), row.NotServiced ? T.ErrFg : T.Text3, Draw.Line);
                int rest = r.Width - tw - Dpi.S(16);
                int nameW = rest * 34 / 100, serverW = rest * 16 / 100;
                int tx = r.X + Dpi.S(8) + tw;
                Draw.Text(g, row.Who, Fonts.Mono, new Rectangle(tx, r.Y, nameW - Dpi.S(6), rh), fg, Draw.Line);
                Draw.Text(g, ShortHost(row.Server), Fonts.Mono, new Rectangle(tx + nameW, r.Y, serverW - Dpi.S(6), rh), T.Text3, Draw.Line);
                Draw.Text(g, row.Result, Fonts.Mono, new Rectangle(tx + nameW + serverW, r.Y, rest - nameW - serverW, rh), fg, Draw.Line);
                y += rh + Dpi.S(1);
            }
        }
    }

    // The small window that follows the PXE boots. Closing it hides it when the tray is on, and otherwise stops watching.
    public sealed class WatchForm : Form
    {
        public const string BoundsPref = "WatchWindowBounds";
        public readonly WatchView View;
        Theme theme;
        public event EventHandler OpenRequested, StopRequested, CloseRequested;
        public bool Quit;

        public WatchForm(Theme t)
        {
            theme = t;
            Text = "Watch window";
            Font = Fonts.Ui;
            Icon appIcon = Program.AppIcon();
            if (appIcon != null) Icon = appIcon;
            FormBorderStyle = FormBorderStyle.SizableToolWindow;
            ShowInTaskbar = false;
            TopMost = true;
            KeyPreview = true;
            MinimizeBox = false;
            MaximizeBox = false;
            Size = new Size(Dpi.S(560), Dpi.S(440));
            MinimumSize = new Size(Dpi.S(380), Dpi.S(340));
            StartPosition = FormStartPosition.Manual;
            View = new WatchView();
            View.Dock = DockStyle.Fill;
            Controls.Add(View);
            View.Pin.Checked = true;
            View.Pin.Click += delegate { TopMost = !TopMost; View.Pin.Checked = TopMost; View.Pin.Invalidate(); };
            View.Open.Click += delegate { if (OpenRequested != null) OpenRequested(this, EventArgs.Empty); };
            View.Stop.Click += delegate { if (StopRequested != null) StopRequested(this, EventArgs.Empty); };
            View.OpenRow += delegate (WatchRow r) { if (OpenRequested != null) OpenRequested(r, EventArgs.Empty); };
            ApplyTheme(t);
            HandleCreated += delegate { Draw.TitleBar(Handle, theme); };
            ResizeEnd += delegate { SaveBounds(); };
            FormClosing += delegate (object s, FormClosingEventArgs e)
            {
                if (Quit) return;
                if (e.CloseReason == CloseReason.UserClosing)
                {
                    e.Cancel = true;
                    SaveBounds();
                    Hide();
                    if (CloseRequested != null) CloseRequested(this, EventArgs.Empty);
                }
            };
            RestoreSaved();
        }

        public void ApplyTheme(Theme t)
        {
            theme = t;
            BackColor = t.Bg;
            ForeColor = t.Text;
            View.ApplyTheme(t);
            if (IsHandleCreated) Draw.TitleBar(Handle, t);
            Invalidate(true);
        }

        public Theme CurrentTheme { get { return theme; } }

        void RestoreSaved()
        {
            int x, y, w, h;
            if (WatchData.ParseBounds(Prefs.Get(BoundsPref, null), out x, out y, out w, out h))
            {
                Rectangle r = new Rectangle(x, y, Math.Max(w, MinimumSize.Width), Math.Max(h, MinimumSize.Height));
                foreach (Screen sc in Screen.AllScreens)
                {
                    if (sc.WorkingArea.IntersectsWith(new Rectangle(r.X + Dpi.S(40), r.Y, Math.Max(1, r.Width - Dpi.S(80)), Dpi.S(40))))
                    {
                        Bounds = r;
                        return;
                    }
                }
            }
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(Math.Max(wa.Left, wa.Right - Width - Dpi.S(24)), Math.Max(wa.Top, wa.Bottom - Height - Dpi.S(24)));
        }

        public void SaveBounds()
        {
            if (WindowState != FormWindowState.Normal) return;
            Prefs.Set(BoundsPref, WatchData.BoundsText(Left, Top, Width, Height));
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape || keyData == (Keys.Control | Keys.Shift | Keys.W)) { Close(); return true; }
            if (keyData == Keys.Enter) { if (OpenRequested != null) OpenRequested(View.SelectedRow, EventArgs.Empty); return true; }
            if (keyData == Keys.Up && View.Step(-1)) return true;
            if (keyData == Keys.Down && View.Step(1)) return true;
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }

    // The icon in the notification area while PxeVice watches, and the balloons of the alerts.
    public sealed class WatchTray : IDisposable
    {
        readonly NotifyIcon icon = new NotifyIcon();
        readonly ContextMenuStrip menu;
        readonly ToolStripMenuItem pause;
        public event EventHandler ShowPxeVice, ShowWatch, PauseToggled, StopRequested, BalloonClicked;

        // Icons that are shown now. The icon must go when the process ends for any reason, or it stays in the notification
        // area until the pointer passes over it.
        static readonly List<WatchTray> live = new List<WatchTray>();
        static bool hooked;

        static void HideAll()
        {
            WatchTray[] all;
            lock (live) all = live.ToArray();
            foreach (WatchTray w in all)
            {
                try { w.icon.Visible = false; } catch (Exception) { }
            }
        }

        public WatchTray(Theme t, bool paused)
        {
            lock (live)
            {
                if (!hooked)
                {
                    hooked = true;
                    AppDomain.CurrentDomain.ProcessExit += delegate { HideAll(); };
                    AppDomain.CurrentDomain.UnhandledException += delegate { HideAll(); };
                    Application.ApplicationExit += delegate { HideAll(); };
                }
                live.Add(this);
            }
            menu = Menus.New(t);
            Menus.Add(menu, "Show PxeVice", delegate { if (ShowPxeVice != null) ShowPxeVice(this, EventArgs.Empty); });
            Menus.Add(menu, "Show the Watch window", delegate { if (ShowWatch != null) ShowWatch(this, EventArgs.Empty); });
            pause = Menus.Add(menu, "Pause alerts", delegate { if (PauseToggled != null) PauseToggled(this, EventArgs.Empty); });
            pause.Checked = paused;
            menu.ShowCheckMargin = true;
            Menus.Separator(menu);
            Menus.Add(menu, "Stop watching", delegate { if (StopRequested != null) StopRequested(this, EventArgs.Empty); });
            icon.ContextMenuStrip = menu;
            Icon appIcon = Program.AppIcon();
            icon.Icon = appIcon ?? SystemIcons.Application;
            icon.Text = "PxeVice Watch window";
            icon.MouseClick += delegate (object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left && ShowWatch != null) ShowWatch(this, EventArgs.Empty);
            };
            icon.BalloonTipClicked += delegate { if (BalloonClicked != null) BalloonClicked(this, EventArgs.Empty); };
            icon.Visible = true;
        }

        public void ApplyTheme(Theme t)
        {
            menu.Renderer = new ToolStripProfessionalRenderer(new MenuColors(t));
            menu.BackColor = t.Card;
            menu.ForeColor = t.Text;
            foreach (ToolStripItem i in menu.Items) i.ForeColor = t.Text;
        }

        public void SetPaused(bool paused)
        {
            pause.Checked = paused;
        }

        // The tooltip of the icon holds 63 characters at most.
        public void SetText(string text)
        {
            if (text.Length > 63) text = text.Substring(0, 62) + "…";
            try { icon.Text = text; } catch (Exception) { }
        }

        public void Balloon(string title, string text, bool problem)
        {
            try { icon.ShowBalloonTip(8000, title, text, problem ? ToolTipIcon.Warning : ToolTipIcon.Info); } catch (Exception) { }
        }

        public void Dispose()
        {
            lock (live) live.Remove(this);
            try { icon.Visible = false; icon.Dispose(); } catch (Exception) { }
            try { menu.Dispose(); } catch (Exception) { }
        }
    }
}
