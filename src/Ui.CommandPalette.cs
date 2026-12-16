namespace PxeVice
{
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using System.Drawing.Drawing2D;
    using System.Windows.Forms;

    public static class PaletteText
    {
        public const string Hint = "Search, jump or act\u2026";
    }

    // The command palette: a text box and grouped results in a card over the dimmed window. Up and Down move, Enter does
    // it, Esc closes, and the mouse hovers and clicks. A click beside the card closes it.
    public sealed class CommandPaletteView : FlatControl
    {
        sealed class Line
        {
            public bool Header;
            public string Text;
            public CommandEntry E;
            // In the card, from its top left corner.
            public Rectangle R;
        }

        // The entries for what is typed, ranked, at most as many as the number says.
        public Func<string, int, List<CommandEntry>> Source;
        public event Action<CommandEntry> Chosen;
        public event EventHandler Dismissed;
        public bool Animate = true;

        readonly TextBox box = new TextBox();
        readonly List<Line> lines = new List<Line>();
        readonly System.Windows.Forms.Timer slide = new System.Windows.Forms.Timer();
        Bitmap backdrop;
        Rectangle card;
        string query = "";
        int selected = -1, step, restTop, maxRows = CommandSearch.MaxResults;
        Point lastMouse = new Point(-1, -1);

        const int SlideSteps = 8;

        int InputH { get { return Dpi.S(56); } }
        int RowH { get { return Dpi.S(36); } }
        int HeadH { get { return Dpi.S(30); } }
        int FootH { get { return Dpi.S(34); } }
        int Pad { get { return Dpi.S(8); } }
        int BoxLeft { get { return Dpi.S(48); } }

        public CommandPaletteView()
        {
            Visible = false;
            TabStop = false;
            // Clicking a result must not take the focus from the text box, because losing it closes the palette.
            SetStyle(ControlStyles.Selectable, false);
            box.BorderStyle = BorderStyle.None;
            box.Font = new Font(Fonts.Ui.FontFamily, 12f);
            box.KeyDown += OnBoxKeyDown;
            box.TextChanged += delegate { query = box.Text; Rebuild(); };
            box.LostFocus += delegate { if (Visible) Dismiss(); };
            Controls.Add(box);
            slide.Interval = 15;
            slide.Tick += delegate
            {
                step++;
                // Ease out: fast at first, then it settles.
                double left = Math.Pow(1 - Math.Min(1.0, step / (double)SlideSteps), 3);
                PlaceCard(restTop - (int)Math.Round(Dpi.S(10) * left));
                if (step >= SlideSteps) slide.Stop();
            };
        }

        public override void ApplyTheme(Theme t)
        {
            base.ApplyTheme(t);
            box.BackColor = t.Card;
            box.ForeColor = t.Text;
        }

        public bool IsOpen
        {
            get { return Visible; }
        }

        public string Query
        {
            get { return query; }
        }

        public CommandEntry Current
        {
            get { return selected >= 0 && selected < lines.Count ? lines[selected].E : null; }
        }

        // Shows the palette over the host: the window as it is now, dimmed, and the card in the upper middle.
        public void Open(Control host, string text)
        {
            Size client = host.ClientSize;
            int w = Math.Min(Dpi.S(640), Math.Max(Dpi.S(280), client.Width - Dpi.S(32)));
            int top = Math.Max(Dpi.S(48), Math.Min(Dpi.S(120), client.Height / 8));
            // As many lines as the window has room for: three headings at the most, and some air below.
            int room = client.Height - top - Dpi.S(16) - InputH - FootH - HeadH * 3 - Dpi.S(10);
            maxRows = Math.Max(3, Math.Min(CommandSearch.MaxResults, room / RowH));
            Snapshot(host);
            if (backdrop != null) Bounds = new Rectangle(Point.Empty, client);
            else Bounds = new Rectangle((client.Width - w) / 2, top, w, Dpi.S(100));
            card = new Rectangle(backdrop != null ? (client.Width - w) / 2 : 0, backdrop != null ? top : 0, w, Dpi.S(100));
            restTop = card.Y;
            lastMouse = new Point(-1, -1);
            box.Text = text ?? "";
            query = box.Text;
            Rebuild();
            Visible = true;
            BringToFront();
            box.Focus();
            box.SelectionStart = box.Text.Length;
            bool motion = Animate && backdrop != null;
            try { motion = motion && SystemInformation.UIEffectsEnabled; } catch (Exception) { }
            if (motion) { step = 0; PlaceCard(restTop - Dpi.S(10)); slide.Start(); }
        }

        // The window as it looks now, dimmed. Without it (no screen to copy from) the card shows alone.
        void Snapshot(Control host)
        {
            DropBackdrop();
            try
            {
                Size s = host.ClientSize;
                if (s.Width <= 0 || s.Height <= 0) return;
                host.Update();
                Bitmap b = new Bitmap(s.Width, s.Height);
                using (Graphics g = Graphics.FromImage(b))
                {
                    g.CopyFromScreen(host.PointToScreen(Point.Empty), Point.Empty, s);
                    bool dark = T.Bg.GetBrightness() < 0.5f;
                    using (SolidBrush dim = new SolidBrush(dark ? Color.FromArgb(130, 0, 0, 0) : Color.FromArgb(72, 16, 18, 28))) g.FillRectangle(dim, 0, 0, s.Width, s.Height);
                }
                backdrop = b;
            }
            catch (Exception) { DropBackdrop(); }
        }

        void DropBackdrop()
        {
            if (backdrop != null) backdrop.Dispose();
            backdrop = null;
        }

        public void Dismiss()
        {
            if (!Visible) return;
            slide.Stop();
            Visible = false;
            DropBackdrop();
            if (Dismissed != null) Dismissed(this, EventArgs.Empty);
        }

        void PlaceCard(int top)
        {
            card.Y = top;
            PlaceBox();
            Invalidate();
        }

        // The text box is only as wide as the caret while it is empty, so the hint can be drawn beside it.
        void PlaceBox()
        {
            int full = card.Width - BoxLeft - Dpi.S(18);
            box.SetBounds(card.X + BoxLeft, card.Y + (InputH - box.Height) / 2 + Dpi.S(1), box.Text.Length == 0 ? Dpi.S(4) : full, box.Height);
        }

        void Rebuild()
        {
            List<CommandEntry> rows = Source != null ? Source(query, maxRows) : new List<CommandEntry>();
            CommandEntry keep = Current;
            lines.Clear();
            string group = null;
            int y = InputH + Dpi.S(2);
            foreach (CommandEntry e in rows)
            {
                if (e.Group != group)
                {
                    group = e.Group;
                    Line h = new Line();
                    h.Header = true;
                    h.Text = (e.GroupLabel ?? group).ToUpperInvariant();
                    h.R = new Rectangle(0, y, card.Width, HeadH);
                    lines.Add(h);
                    y += HeadH;
                }
                Line l = new Line();
                l.E = e;
                l.R = new Rectangle(Pad, y, card.Width - Pad * 2, RowH);
                lines.Add(l);
                y += RowH;
            }
            if (rows.Count == 0) y += Dpi.S(72);
            selected = -1;
            // What is typed changed: the best match is the one to do, so the first line is taken again.
            if (query.Trim().Length == 0)
                for (int i = 0; i < lines.Count; i++) if (lines[i].E != null && lines[i].E == keep) selected = i;
            if (selected < 0) Step(1, -1);
            card.Height = y + Dpi.S(8) + FootH;
            if (backdrop == null) Height = card.Height;
            PlaceBox();
            Invalidate();
        }

        void Step(int dir, int from)
        {
            int n = lines.Count;
            if (n == 0) { selected = -1; return; }
            int i = from;
            for (int k = 0; k < n; k++)
            {
                i = ((i + dir) % n + n) % n;
                if (lines[i].E != null) { selected = i; Invalidate(); return; }
            }
            selected = -1;
        }

        public void MoveBy(int dir)
        {
            Step(dir, selected < 0 && dir < 0 ? 0 : selected);
        }

        void Edge(bool last)
        {
            selected = -1;
            if (last) Step(-1, 0);
            else Step(1, -1);
            Invalidate();
        }

        void OnBoxKeyDown(object sender, KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.Down: Step(1, selected); break;
                case Keys.Up: MoveBy(-1); break;
                case Keys.PageDown: Edge(true); break;
                case Keys.PageUp: Edge(false); break;
                case Keys.Enter: Choose(Current); break;
                case Keys.Escape: Dismiss(); break;
                default: return;
            }
            e.Handled = e.SuppressKeyPress = true;
        }

        void Choose(CommandEntry e)
        {
            if (e == null) return;
            Dismiss();
            if (Chosen != null) Chosen(e);
        }

        Rectangle InCard(Rectangle r)
        {
            return new Rectangle(card.X + r.X, card.Y + r.Y, r.Width, r.Height);
        }

        int LineAt(Point p)
        {
            for (int i = 0; i < lines.Count; i++) if (lines[i].E != null && InCard(lines[i].R).Contains(p)) return i;
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            // Only a pointer that moves chooses: one that just happens to be over the card when it opens does not.
            bool first = lastMouse.X < 0;
            bool moved = !first && e.Location != lastMouse;
            lastMouse = e.Location;
            int i = LineAt(e.Location);
            if (moved && i >= 0 && i != selected) { selected = i; Invalidate(); }
            Cursor = i >= 0 ? Cursors.Hand : Cursors.Default;
            base.OnMouseMove(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!card.Contains(e.Location)) { Dismiss(); return; }
            if (e.Button != MouseButtons.Left) return;
            int i = LineAt(e.Location);
            if (i >= 0 && i != selected) { selected = i; Invalidate(); }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left || !Visible) return;
            int i = LineAt(e.Location);
            if (i >= 0 && i == selected) Choose(lines[i].E);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            if (backdrop != null) g.DrawImageUnscaled(backdrop, 0, 0);
            else g.Clear(Parent != null ? Parent.BackColor : T.Bg);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF c = new RectangleF(card.X + 0.5f, card.Y + 0.5f, card.Width - 1f, card.Height - 1f);
            if (backdrop != null)
            {
                // A soft edge of shade around the card, so it lifts from the window without a heavy shadow.
                for (int i = 4; i >= 1; i--)
                    Shapes.Stroke(g, new RectangleF(c.X - i, c.Y - i + Dpi.S(2), c.Width + i * 2, c.Height + i * 2), Dpi.S(12) + i, Color.FromArgb(10 + (4 - i) * 6, 0, 0, 0), 1.5f);
            }
            Shapes.Fill(g, c, Dpi.S(12), T.Card);
            Shapes.Stroke(g, c, Dpi.S(12), T.Stroke, 1f);
            ShellSearch.Magnifier(g, new PointF(card.X + Dpi.S(27), card.Y + InputH / 2f - Dpi.S(1)), Dpi.S(6.5f), box.Text.Length > 0 ? T.Accent : T.Text3);
            using (Pen p = new Pen(T.Divider, 1f)) g.DrawLine(p, card.X + 1, card.Y + InputH, card.Right - 2, card.Y + InputH);
            TextFormatFlags one = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
            if (box.Text.Length == 0)
                TextRenderer.DrawText(g, PaletteText.Hint, box.Font, new Rectangle(box.Right + Dpi.S(1), box.Top, card.Right - box.Right - Dpi.S(18), box.Height), T.Text3, TextFormatFlags.Left | one);
            for (int i = 0; i < lines.Count; i++)
            {
                Line l = lines[i];
                Rectangle r = InCard(l.R);
                if (l.Header)
                {
                    TextRenderer.DrawText(g, l.Text, Fonts.SmallSemibold, new Rectangle(r.X + Pad + Dpi.S(14), r.Y + Dpi.S(8), r.Width - Pad * 2 - Dpi.S(28), r.Height - Dpi.S(8)), T.Text3, TextFormatFlags.Left | one);
                    continue;
                }
                PaintEntry(g, l.E, r, i == selected, one);
            }
            if (lines.Count == 0)
            {
                Rectangle none = new Rectangle(card.X + Dpi.S(24), card.Y + InputH + Dpi.S(14), card.Width - Dpi.S(48), Dpi.S(22));
                TextRenderer.DrawText(g, "Nothing matches \u201C" + query.Trim() + "\u201D", Fonts.UiSemibold, none, T.Text2, TextFormatFlags.HorizontalCenter | one);
                none.Offset(0, Dpi.S(22));
                TextRenderer.DrawText(g, "Try a machine name, a MAC address, an action or the name of a setting.", Fonts.Small, none, T.Text3, TextFormatFlags.HorizontalCenter | one);
            }
            int fy = card.Bottom - FootH;
            using (Pen p = new Pen(T.Divider, 1f)) g.DrawLine(p, card.X + 1, fy, card.Right - 2, fy);
            Rectangle foot = new Rectangle(card.X + Dpi.S(16), fy, card.Width - Dpi.S(32), FootH);
            int fx = foot.X;
            fx = FootKey(g, "\u2191\u2193", "move", fx, foot, one);
            fx = FootKey(g, "Enter", Current != null ? Verb(Current) : "open", fx, foot, one);
            if (card.Width >= Dpi.S(420)) FootKey(g, "Esc", "close", fx, foot, one);
            if (card.Width >= Dpi.S(520))
            {
                int n = 0;
                foreach (Line l in lines) if (l.E != null) n++;
                string count = n == 0 ? "" : query.Trim().Length == 0 ? "Type to search everything" : n == 1 ? "1 result" : n + " results";
                TextRenderer.DrawText(g, count, Fonts.Small, foot, T.Text3, TextFormatFlags.Right | one);
            }
        }

        static string Verb(CommandEntry e)
        {
            return e.Group == CommandGroups.Actions ? "run" : "open";
        }

        int FootKey(Graphics g, string key, string what, int x, Rectangle foot, TextFormatFlags one)
        {
            x += KeyCap(g, key, x, foot.Y + foot.Height / 2, false) + Dpi.S(6);
            int w = TextRenderer.MeasureText(what, Fonts.Small, Size.Empty, TextFormatFlags.NoPadding).Width;
            TextRenderer.DrawText(g, what, Fonts.Small, new Rectangle(x, foot.Y, w + Dpi.S(2), foot.Height), T.Text3, TextFormatFlags.Left | one);
            return x + w + Dpi.S(16);
        }

        // A key in a small outlined box, from x to the right, or ending at x. Gives its width.
        int KeyCap(Graphics g, string key, int x, int cy, bool rightAligned)
        {
            int w = TextRenderer.MeasureText(key, Fonts.Small, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width + Dpi.S(12);
            int h = Dpi.S(18);
            if (rightAligned) x -= w;
            RectangleF k = new RectangleF(x + 0.5f, cy - h / 2 + 0.5f, w - 1f, h - 1f);
            Shapes.Fill(g, k, Dpi.S(5), T.Bg);
            Shapes.Stroke(g, k, Dpi.S(5), T.Divider, 1f);
            TextRenderer.DrawText(g, key, Fonts.Small, new Rectangle(x, cy - h / 2, w, h), T.Text2, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            return w;
        }

        void PaintEntry(Graphics g, CommandEntry e, Rectangle r, bool on, TextFormatFlags one)
        {
            if (on)
            {
                Shapes.Fill(g, r, Dpi.S(8), T.AccentSoft);
                Shapes.Fill(g, new RectangleF(r.X, r.Y + Dpi.S(9), Dpi.S(3), r.Height - Dpi.S(18)), Dpi.S(1.5f), T.Accent);
            }
            int cy = r.Y + r.Height / 2;
            // The mark of the line, centred in a slot: an icon, or a dot.
            int slot = Dpi.S(18), sx = r.X + Dpi.S(14);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (Fonts.Icons != null && !string.IsNullOrEmpty(e.Glyph))
                TextRenderer.DrawText(g, e.Glyph, Fonts.Icons, new Rectangle(sx - Dpi.S(2), r.Y, slot + Dpi.S(4), r.Height), on ? T.Accent : T.Text3, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            else
            {
                int d = Dpi.S(4);
                using (SolidBrush b = new SolidBrush(on ? T.Accent : T.Text3)) g.FillEllipse(b, sx + (slot - d) / 2, cy - d / 2, d, d);
            }
            int x = sx + slot + Dpi.S(10);
            int right = r.Right - Dpi.S(12);
            if (!string.IsNullOrEmpty(e.Hint)) right -= KeyCap(g, e.Hint, right, cy, true) + Dpi.S(14);
            Font tf = Fonts.Ui;
            int room = Math.Max(0, right - x);
            int tw = Math.Min(TextRenderer.MeasureText(e.Title, tf, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width, room);
            TextRenderer.DrawText(g, e.Title, tf, new Rectangle(x, r.Y, room, r.Height), T.Text, TextFormatFlags.Left | one);
            if (!string.IsNullOrEmpty(e.Detail) && room - tw > Dpi.S(70))
                TextRenderer.DrawText(g, e.Detail, Fonts.Small, new Rectangle(x + tw + Dpi.S(10), r.Y + Dpi.S(1), room - tw - Dpi.S(10), r.Height), on ? T.Text2 : T.Text3, TextFormatFlags.Left | one);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { slide.Dispose(); DropBackdrop(); }
            base.Dispose(disposing);
        }
    }

    // The command palette of the main window: Ctrl+K, Ctrl+P or the Commands button of the top bar. It only starts what the
    // window already does: it opens a machine, a page or a setting, or runs an action.
    public sealed partial class MainForm
    {
        CommandPaletteView palette;
        List<CommandEntry> paletteEntries = new List<CommandEntry>();
        Control paletteFocus;

        void BuildPalette()
        {
            palette = new CommandPaletteView();
            palette.Source = PaletteFor;
            palette.Chosen += delegate (CommandEntry e)
            {
                Action run = e.Run;
                if (run == null) return;
                // After the palette is gone, so a window it opens does not open over it.
                BeginInvoke((MethodInvoker)delegate { Safe.Run(run); });
            };
            palette.Dismissed += delegate
            {
                try { if (paletteFocus != null && !paletteFocus.IsDisposed && paletteFocus.CanFocus) paletteFocus.Focus(); } catch (Exception) { }
                paletteFocus = null;
            };
            themed.Add(palette);
            Controls.Add(palette);
            // The picture of the window behind it no longer fits when the window changes.
            Resize += delegate { if (palette.IsOpen) palette.Dismiss(); };
        }

        void TogglePalette()
        {
            if (palette == null) return;
            if (palette.IsOpen) palette.Dismiss();
            else OpenPalette("");
        }

        // The keys of the open palette that never reach its text box. Tab moves like the arrows, and does not leave it.
        bool PaletteKey(Keys keyData)
        {
            switch (keyData)
            {
                case Keys.Control | Keys.K: case Keys.Control | Keys.P: case Keys.Escape: palette.Dismiss(); return true;
                case Keys.Tab: palette.MoveBy(1); return true;
                case Keys.Shift | Keys.Tab: palette.MoveBy(-1); return true;
                case Keys.F1: case Keys.F5: return true;
            }
            return false;
        }

        void OpenPalette(string text)
        {
            if (palette == null) return;
            paletteEntries = PaletteEntries();
            paletteFocus = ActiveControl;
            palette.Animate = Program.Start.Shot == null;
            try { tips.Hide(search); } catch (Exception) { }
            UsageCounter.Add("palette");
            palette.Open(this, text);
        }

        List<CommandEntry> PaletteFor(string query, int max)
        {
            List<CommandEntry> all = new List<CommandEntry>(paletteEntries);
            if (CommandSearch.Words(query).Length > 0)
            {
                // The machines that match, by name, MAC address, SMBIOS GUID or deployment.
                int n = 0;
                if (data != null)
                {
                    foreach (Machine m in data.Machines)
                    {
                        if (!Matches(m, query.Trim())) continue;
                        if (++n > 8) break;
                        Machine found = m;
                        if (all.Exists(delegate (CommandEntry x) { return x.Group == CommandGroups.Machines && x.Tag as string == found.Key; })) continue;
                        CommandEntry e = MachineEntry(found);
                        e.Found = n;
                        all.Add(e);
                    }
                }
                n = 0;
                foreach (SettingDef d in SettingsCatalog.Search(query))
                {
                    if (++n > 8) break;
                    SettingDef def = d;
                    SettingPage sp = SettingsCatalog.Page(d.Page);
                    CommandEntry e = Entry(CommandGroups.Settings, d.Title, sp != null ? sp.Title : "", "", delegate { OpenSettingsAt(def.Page, def.Id); });
                    e.Found = n;
                    e.Glyph = ShellGlyphs.Settings;
                    all.Add(e);
                }
            }
            return CommandSearch.Search(query, all, Math.Min(max, CommandSearch.MaxResults));
        }

        static CommandEntry Entry(string group, string title, string detail, string keywords, Action run)
        {
            CommandEntry e = new CommandEntry();
            e.Group = group;
            e.Title = title;
            e.Detail = detail;
            e.Keywords = keywords;
            e.Run = run;
            return e;
        }

        CommandEntry MachineEntry(Machine m)
        {
            Machine one = m;
            List<string> det = new List<string>();
            if (!string.IsNullOrEmpty(m.Found) && m.Found != "Nothing") det.Add(m.Found);
            if (m.MacAddress != null) det.Add(m.MacAddress);
            CommandEntry e = Entry(CommandGroups.Machines, m.Name, string.Join(" \u00B7 ", det.ToArray()), (m.SmbiosGuid ?? "") + " " + m.AllMacs.Count + " " + string.Join(" ", m.AllMacs.ToArray()) + " " + m.Deployments, delegate { ShowMachineByKey(one.Key); });
            e.Tag = m.Key;
            e.Glyph = ShellGlyphs.Machines;
            return e;
        }

        List<CommandEntry> PaletteEntries()
        {
            List<CommandEntry> l = new List<CommandEntry>();
            CommandEntry a;
            // The machines opened lately, newest first. The ones the search finds are added for every search.
            foreach (RecentMachine r in RecentStore.Load(new PrefsSettingStore()))
            {
                string key = r.Key, name = r.Name;
                CommandEntry e = Entry(CommandGroups.Machines, name, "Opened lately", "recent", delegate { ShowMachineByKey(key); });
                e.Tag = key;
                e.Glyph = ShellGlyphs.Machines;
                l.Add(e);
            }
            List<Machine> sel = data != null ? machines.SelectedItems : null;
            int n = sel == null ? 0 : sel.Count;
            string who = n == 1 ? sel[0].Name : n > 1 ? n + " machines" : null;
            a = Entry(CommandGroups.Actions, "Refresh", "Read the site and SMSPXE.log again", "reload read again update", delegate { RefreshAll(); });
            a.Glyph = Glyphs.Refresh;
            a.Hint = "F5";
            a.Enabled = !busy;
            l.Add(a);
            a = Entry(CommandGroups.Actions, watching ? "Stop watching" : "Watch", watching ? "Stop reading again every few seconds" : "Read again every few seconds, and show new PXE boots as they come", "watch live follow new boots", delegate { SetWatch(!watching); });
            a.Glyph = Glyphs.Watch;
            a.Hint = "Ctrl+W";
            l.Add(a);
            a = Entry(CommandGroups.Actions, "Reset", who != null ? "Clear what is left of " + who : "Select a machine first", "clear flags clean pxe boot again unknown record", delegate { ResetSelected(); });
            a.Glyph = Glyphs2.Reset;
            a.Hint = "Ctrl+R";
            a.Enabled = n > 0 && !busy && !Offline;
            l.Add(a);
            a = Entry(CommandGroups.Actions, "Report for the ticket", "An HTML report of the selected machines", "export html save check ticket", delegate { ExportReport(); });
            a.Glyph = Glyphs.Export;
            a.Hint = "Ctrl+E";
            a.Enabled = n > 0 && site != null;
            l.Add(a);
            a = Entry(CommandGroups.Actions, "Copy the check", "The PXE check of the selected machine, as text for a ticket", "copy clipboard ticket text", delegate { CopyCheck(); });
            a.Glyph = Glyphs.Copy;
            a.Enabled = n == 1;
            l.Add(a);
            a = Entry(CommandGroups.Actions, "Open SMSPXE.log in LogVice", "The log of the PXE distribution point", "log logvice smspxe open", delegate { PxeLogMenuHere(); });
            a.Glyph = Glyphs.Log;
            a.Hint = "Ctrl+L";
            a.Enabled = site != null;
            l.Add(a);
            a = Entry(CommandGroups.Actions, "Open the activity log in LogVice", "Every change PxeVice made", "log logvice activity changes", delegate { OpenInLogVice(ActivityLog.FilePath); });
            a.Glyph = Glyphs.Log;
            l.Add(a);
            a = Entry(CommandGroups.Actions, "Check the PXE health of the site", "Points, services, unknown computer support, the deployment and the boot image", "health pxe point service wds check site", delegate { OpenHealth(); });
            a.Glyph = ShellGlyphs.Health;
            a.Enabled = site != null;
            l.Add(a);
            a = Entry(CommandGroups.Actions, "Switch the theme", "The next of the themes", "theme colour color dark light vice", delegate { CycleTheme(); });
            a.Glyph = Glyphs.Theme;
            l.Add(a);
            if (!demo)
            {
                string current = Prefs.Get("SiteName", null);
                string blocked = SiteSwitchBlocked();
                foreach (SavedSite saved in Sites.All())
                {
                    SavedSite one = saved;
                    a = Entry(CommandGroups.Actions, "Use the site " + saved.Name, saved.Describe(), "site switch saved connect customer", delegate { UseSite(one); });
                    a.Glyph = Glyphs3.Server;
                    a.Enabled = blocked == null && !string.Equals(saved.Name, current, StringComparison.OrdinalIgnoreCase);
                    if (blocked != null) a.Detail = blocked;
                    l.Add(a);
                }
            }
            if (who != null) foreach (CommandEntry x in l) if (x.Group == CommandGroups.Actions && (x.Title == "Reset" || x.Title == "Report for the ticket" || x.Title == "Copy the check")) x.GroupLabel = "Actions";

            // Pages. The numbers are the keys.
            string[] details = { "What the last day looked like and what needs a look", "Every machine with something left behind, or a PXE boot that was not serviced", "The PXE boots in SMSPXE.log, and what each one got", "The rows in LastPXEAdvertisement: the deployments offered through PXE", "What PxeVice changed in this session, and the next PXE boot after each reset", "What has to be in place for any machine to PXE boot" };
            string[] words = { "home start dashboard", "computers devices list", "requests log pxe boots", "advertisement flags", "changes history log resets", "health pxe points services boot image" };
            for (int i = 0; i < ShellPages.Numbered.Length; i++)
            {
                string id = ShellPages.Numbered[i];
                CommandEntry p = Entry(CommandGroups.Pages, ShellPages.Label(id), details[i], words[i], delegate { ShowShellPage(id, null, true); });
                p.Glyph = ShellGlyphs.Of(id);
                p.Hint = "Ctrl+" + (i + 1);
                if (!newLayout && i == 5) p.Hint = "";
                l.Add(p);
            }
            CommandEntry sp = Entry(CommandGroups.Pages, "Settings", "The subjects of Settings", "settings options preferences", delegate { OpenSettings(); });
            sp.Glyph = ShellGlyphs.Settings;
            sp.Hint = "Ctrl+,";
            l.Add(sp);
            foreach (SettingPage pg in SettingsCatalog.Pages)
            {
                string pid = pg.Id;
                CommandEntry c = Entry(CommandGroups.Pages, pg.Title, "Settings", "settings " + pg.Summary, delegate { OpenSettingsAt(pid, null); });
                c.Glyph = ShellGlyphs.Settings;
                l.Add(c);
            }
            if (LayoutChoice.CanSwitch(layoutPolicy))
            {
                CommandEntry lc = Entry(CommandGroups.Pages, newLayout ? "Use the classic layout" : "Use the new layout", newLayout ? "Back to the header and the tabs of PxeVice 2.0" : "A sidebar, one search and the same lists", "layout classic new sidebar switch try back", delegate { SetLayoutLater(!newLayout, true); });
                lc.Glyph = Glyphs.Theme;
                l.Add(lc);
            }
            if (newLayout)
            {
                CommandEntry f = Entry(CommandGroups.Pages, sidebar.Folded ? "Unfold the sidebar" : "Fold the sidebar", "Only icons in the sidebar", "sidebar fold collapse icons", delegate { ToggleSidebar(); });
                f.Glyph = ShellGlyphs.Fold;
                f.Hint = "Ctrl+B";
                l.Add(f);
            }

            // Help.
            a = Entry(CommandGroups.Help, "Keyboard shortcuts", "Every key, for the layout in use", "keys hotkeys help", delegate { ShowHelpPage(AboutDialog.ShortcutsPart); });
            a.Glyph = Glyphs2.Keyboard;
            l.Add(a);
            a = Entry(CommandGroups.Help, "Command line", "Every way to start PxeVice from a console or a script", "cli options switches args", delegate { ShowHelpPage(AboutDialog.CommandLinePart); });
            a.Glyph = Glyphs2.Code;
            l.Add(a);
            a = Entry(CommandGroups.Help, "About PxeVice", "The version, what PxeVice changes and the permissions it needs", "version about license", delegate { About(); });
            a.Glyph = Glyphs.Info;
            a.Hint = "F1";
            l.Add(a);
            a = Entry(CommandGroups.Help, "Report a problem", "Send what went wrong", "bug issue feedback", delegate { OpenProblem(); });
            a.Glyph = Glyphs2.Help;
            l.Add(a);
            a = Entry(CommandGroups.Help, "Suggest a feature", "Say what PxeVice should do", "idea request feedback", delegate { using (FeatureDialog d = new FeatureDialog(theme)) d.ShowDialog(this); });
            a.Glyph = Glyphs2.Help;
            l.Add(a);
            a = Entry(CommandGroups.Help, "PxeVice on GitHub", "The page of the project", "github web source releases", delegate { OpenUrl("https://github.com/" + Updater.Repo); });
            a.Glyph = Glyphs2.Help;
            l.Add(a);

            PaletteUpdate(l);
            PaletteSettings(l);
            PaletteOps(l);
            return l;
        }
    }
}
