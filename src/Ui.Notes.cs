namespace PxeVice
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Drawing;
    using System.Text.RegularExpressions;
    using System.Windows.Forms;

    // Release notes as markdown, drawn in the theme: headings, paragraphs, bullets, table rows, code and links. The text is left
    // aligned, long words are broken to fit, and only https links can be clicked.
    public sealed class NotesView : FlatControl
    {
        sealed class Piece
        {
            public string Text;
            public Font Font;
            public int Tone;
            public Rectangle Bounds;
            public string Url;
        }

        static readonly Regex RxToken = new Regex(@"\S+|\s+");
        const TextFormatFlags Flags = TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoClipping;
        readonly List<Piece> pieces = new List<Piece>();
        readonly Dictionary<Font, Dictionary<string, int>> widths = new Dictionary<Font, Dictionary<string, int>>();
        List<NoteBlock> blocks = new List<NoteBlock>();
        string source = "";
        int laidOut = -1;
        string hotUrl;
        Font h1, h2;

        public NotesView()
        {
            TabStop = true;
        }

        public string Markdown
        {
            get { return source; }
            set
            {
                source = value ?? "";
                blocks = ReleaseNotes.Parse(source);
                laidOut = -1;
                LayoutNotes();
            }
        }

        Font H1
        {
            get { return h1 ?? (h1 = new Font(Fonts.UiSemibold.FontFamily, 13f, Fonts.UiSemibold.Style)); }
        }

        Font H2
        {
            get { return h2 ?? (h2 = new Font(Fonts.UiSemibold.FontFamily, 10.5f, Fonts.UiSemibold.Style)); }
        }

        // The heading fonts are this view's own; What's new makes one view for each version.
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (h1 != null) { h1.Dispose(); h1 = null; }
                if (h2 != null) { h2.Dispose(); h2 = null; }
                widths.Clear();
            }
            base.Dispose(disposing);
        }

        public override void ApplyTheme(Theme t)
        {
            base.ApplyTheme(t);
            BackColor = t.Card;
        }

        int TextWidth(string s, Font f)
        {
            Dictionary<string, int> d;
            if (!widths.TryGetValue(f, out d)) { d = new Dictionary<string, int>(StringComparer.Ordinal); widths[f] = d; }
            int w;
            if (!d.TryGetValue(s, out w))
            {
                w = s == " " ? Draw.Measure("a a", f).Width - Draw.Measure("aa", f).Width : Draw.Measure(s, f).Width;
                d[s] = w;
            }
            return w;
        }

        static int LineHeight(Font f)
        {
            return f.Height + Dpi.S(4);
        }

        public void LayoutNotes()
        {
            int w = ClientSize.Width;
            if (w <= 0) return;
            pieces.Clear();
            int y = Dpi.S(2);
            bool first = true;
            NoteKind prev = NoteKind.Paragraph;
            foreach (NoteBlock b in blocks)
            {
                if (!first && prev == NoteKind.Row && b.Kind != NoteKind.Row) y += Dpi.S(8);
                switch (b.Kind)
                {
                    case NoteKind.Heading:
                        if (!first) y += Dpi.S(20);
                        y = Flow(b.Runs, 0, w, y, H1, 0, true) + Dpi.S(6);
                        break;
                    case NoteKind.Subheading:
                        if (!first) y += Dpi.S(10);
                        y = Flow(b.Runs, 0, w, y, H2, 0, true) + Dpi.S(4);
                        break;
                    case NoteKind.Paragraph:
                        y = Flow(b.Runs, 0, w, y, Fonts.Ui, 0, false) + Dpi.S(8);
                        break;
                    case NoteKind.Bullet:
                        {
                            int indent = Dpi.S(20) * (b.Depth + 1);
                            Piece dot = new Piece();
                            dot.Text = b.Depth == 0 ? ((char)0x2022).ToString() : ((char)0x2013).ToString();
                            dot.Font = Fonts.Ui;
                            dot.Tone = 1;
                            dot.Bounds = new Rectangle(indent - Dpi.S(14), y, Dpi.S(12), LineHeight(Fonts.Ui));
                            pieces.Add(dot);
                            y = Flow(b.Runs, indent, w - indent, y, Fonts.Ui, 0, false) + Dpi.S(4);
                            break;
                        }
                    case NoteKind.Row:
                        {
                            int col = Math.Min(Dpi.S(150), w / 3);
                            int y1 = Flow(b.Cells[0], 0, col - Dpi.S(8), y, Fonts.Ui, 1, false);
                            List<NoteRun> rest = new List<NoteRun>();
                            for (int k = 1; k < b.Cells.Count; k++)
                            {
                                if (k > 1) { NoteRun gap = new NoteRun(); gap.Text = "   "; rest.Add(gap); }
                                rest.AddRange(b.Cells[k]);
                            }
                            int y2 = rest.Count > 0 ? Flow(rest, col, w - col, y, Fonts.Ui, 0, false) : y1;
                            y = Math.Max(y1, y2) + Dpi.S(2);
                            break;
                        }
                    case NoteKind.Code:
                        foreach (string line in b.Lines)
                        {
                            Piece p = new Piece();
                            p.Text = line;
                            p.Font = Fonts.MonoSmall;
                            p.Tone = 1;
                            p.Bounds = new Rectangle(Dpi.S(12), y, Math.Max(1, TextWidth(line.Length == 0 ? " " : line, Fonts.MonoSmall) + 2), LineHeight(Fonts.MonoSmall));
                            pieces.Add(p);
                            y += LineHeight(Fonts.MonoSmall);
                        }
                        y += Dpi.S(8);
                        break;
                }
                first = false;
                prev = b.Kind;
            }
            laidOut = w;
            int h = y + Dpi.S(6);
            if (Height != h) Height = h;
            Invalidate();
        }

        // Lays the words of the runs out from left to right, from x0, and wraps at x0 + width. The text is left aligned and the gaps
        // between words are the gaps of the font: all the words of a run on one line are drawn as one piece of text.
        int Flow(List<NoteRun> runs, int x0, int width, int y, Font baseFont, int tone, bool heading)
        {
            int line = LineHeight(baseFont);
            int x = x0;
            bool space = false;
            Piece cur = null;
            foreach (NoteRun r in runs)
            {
                Font f = r.Code ? Fonts.MonoSmall : r.Bold && !heading ? Fonts.UiSemibold : baseFont;
                int t = r.Url != null ? 2 : tone;
                foreach (Match m in RxToken.Matches(r.Text ?? ""))
                {
                    if (char.IsWhiteSpace(m.Value[0])) { space = true; continue; }
                    // A word wider than the line (a long path or address) is broken where it must, so no part is cut off.
                    List<string> parts;
                    if (TextWidth(m.Value, f) > width) parts = ReleaseNotes.BreakWord(m.Value, width, delegate (string part) { return TextWidth(part, f); });
                    else parts = new List<string> { m.Value };
                    for (int k = 0; k < parts.Count; k++)
                    {
                        string tok = parts[k];
                        int tw = TextWidth(tok, f);
                        int gap = space && x > x0 ? TextWidth(" ", f) : 0;
                        space = false;
                        if ((k > 0 || x + gap + tw > x0 + width) && x > x0)
                        {
                            y += line;
                            x = x0;
                            gap = 0;
                            cur = null;
                        }
                        if (cur != null && gap > 0 && cur.Font == f && cur.Tone == t && cur.Url == r.Url)
                        {
                            cur.Text += " " + tok;
                            cur.Bounds.Width += gap + tw;
                        }
                        else
                        {
                            cur = new Piece();
                            cur.Text = tok;
                            cur.Font = f;
                            cur.Tone = t;
                            cur.Url = r.Url;
                            cur.Bounds = new Rectangle(x + gap, y, tw + 1, line);
                            pieces.Add(cur);
                        }
                        x += gap + tw;
                    }
                }
            }
            return y + line;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (ClientSize.Width != laidOut) LayoutNotes();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : T.Card);
            Rectangle clip = e.ClipRectangle;
            foreach (Piece p in pieces)
            {
                if (p.Bounds.Bottom < clip.Top || p.Bounds.Top > clip.Bottom) continue;
                Color c = p.Tone == 1 ? T.Text2 : p.Tone == 2 ? T.Accent : T.Text;
                TextRenderer.DrawText(g, p.Text, p.Font, p.Bounds, c, Flags);
                if (p.Url != null && p.Url == hotUrl)
                    using (Pen pen = new Pen(c)) g.DrawLine(pen, p.Bounds.Left, p.Bounds.Bottom - Dpi.S(4), p.Bounds.Right - 1, p.Bounds.Bottom - Dpi.S(4));
            }
        }

        string UrlAt(Point pt)
        {
            foreach (Piece p in pieces)
                if (p.Url != null && p.Bounds.Contains(pt)) return p.Url;
            return null;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            string u = UrlAt(e.Location);
            if (!ReleaseNotes.IsWebLink(u)) u = null;
            if (u == hotUrl) return;
            hotUrl = u;
            Cursor = u != null ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hotUrl == null) return;
            hotUrl = null;
            Cursor = Cursors.Default;
            Invalidate();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            Focus();
            string u = UrlAt(e.Location);
            if (e.Button == MouseButtons.Left && ReleaseNotes.IsWebLink(u)) try { Process.Start(u); } catch (Exception) { }
        }

        protected override bool IsInputKey(Keys keyData)
        {
            switch (keyData & Keys.KeyCode)
            {
                case Keys.Up:
                case Keys.Down:
                case Keys.PageUp:
                case Keys.PageDown:
                case Keys.Home:
                case Keys.End:
                    return true;
            }
            return base.IsInputKey(keyData);
        }

        // Scrolls the page that holds the notes: the view is as high as the notes are.
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Control && e.KeyCode == Keys.C)
            {
                try { Clipboard.SetText(source); } catch (Exception) { }
                e.Handled = true;
                return;
            }
            ScrollableControl sc = null;
            for (Control c = Parent; c != null && sc == null; c = c.Parent)
            {
                ScrollableControl s = c as ScrollableControl;
                if (s != null && s.AutoScroll) sc = s;
            }
            if (sc == null) return;
            int page = Math.Max(Dpi.S(40), sc.ClientSize.Height - Dpi.S(40));
            int step = Dpi.S(40);
            int top = -sc.AutoScrollPosition.Y;
            switch (e.KeyCode)
            {
                case Keys.Up: top -= step; break;
                case Keys.Down: top += step; break;
                case Keys.PageUp: top -= page; break;
                case Keys.PageDown: top += page; break;
                case Keys.Home: top = 0; break;
                case Keys.End: top = Height; break;
                default: return;
            }
            sc.AutoScrollPosition = new Point(0, Math.Max(0, top));
            e.Handled = true;
        }
    }

    // The release notes in a card, as high as the notes are. The text keeps a line length that reads well and is left aligned.
    public sealed class NotesCard : Panel, IThemed, IMeasured
    {
        public const int MaxTextWidth = 640;
        Theme theme = Theme.Light();
        readonly NotesView view = new NotesView();
        readonly string caption;

        public NotesCard(string markdown) : this(markdown, null)
        {
        }

        // caption: a line above the notes, such as the date of the release.
        public NotesCard(string markdown, string caption)
        {
            this.caption = string.IsNullOrEmpty(caption) ? null : caption;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Controls.Add(view);
            view.Markdown = string.IsNullOrEmpty(markdown) ? "No release notes were published with this version." : markdown;
        }

        int Top0
        {
            get { return Dpi.S(14) + (caption != null ? Fonts.Small.Height + Dpi.S(8) : 0); }
        }

        public int Measure(int width)
        {
            int w = Math.Max(Dpi.S(100), Math.Min(Dpi.S(MaxTextWidth), width - Dpi.S(44)));
            view.Width = w;
            view.LayoutNotes();
            view.Location = new Point(Dpi.S(22), Top0);
            return Top0 + view.Height + Dpi.S(14);
        }

        public void ApplyTheme(Theme t)
        {
            theme = t;
            BackColor = t.Card;
            view.ApplyTheme(t);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Parent != null ? Parent.BackColor : theme.Bg);
            Draw.Card(e.Graphics, ClientRectangle, theme);
            if (caption != null)
                Draw.Text(e.Graphics, caption, Fonts.Small, new Rectangle(Dpi.S(22), Dpi.S(14), Math.Max(0, Width - Dpi.S(44)), Fonts.Small.Height + 2), theme.Text3, Draw.Line);
        }
    }

    // A paragraph of text above the cards of a page.
    public sealed class IntroText : FlatControl, IMeasured
    {
        public IntroText(string text)
        {
            Text = text ?? "";
            TabStop = false;
            SetStyle(ControlStyles.Selectable, false);
        }

        public int Measure(int width)
        {
            return Draw.WrapHeight(Text, Fonts.Ui, Math.Max(Dpi.S(80), width - Dpi.S(4))) + Dpi.S(6);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(T.Bg);
            Draw.Text(e.Graphics, Text, Fonts.Ui, new Rectangle(Dpi.S(2), 0, Math.Max(0, Width - Dpi.S(4)), Height), T.Text2, Draw.Wrap);
        }
    }

    // What's new: each of the newest versions in its own card, newest first, and a line about the older ones.
    public sealed class NotesForm : PageForm
    {
        public const int MaxVersions = 6;

        public NotesForm(Theme t, string caption, string title, string text, string notes) : base(caption, t)
        {
            Size = new Size(Dpi.S(720), Dpi.S(660));
            Add(new SectionTitle(title));
            if (!string.IsNullOrEmpty(text)) Add(new IntroText(text));
            List<ReleaseNotes.NoteVersion> list = ReleaseNotes.Versions(notes, Cli.Version);
            if (list.Count == 0) { Add(new NotesCard(notes)); return; }
            // A window can only be so tall (32,767 pixels), and the whole changelog is taller than that: the newest versions are
            // shown, and the rest are one click away.
            int shown = Math.Min(list.Count, MaxVersions);
            for (int i = 0; i < shown; i++)
            {
                ReleaseNotes.NoteVersion v = list[i];
                Add(new SectionTitle(v.Title + (v.Current ? " (this version)" : "")));
                Add(new NotesCard(v.Body, v.Date));
            }
            if (list.Count > shown)
            {
                Add(new SectionTitle("Older versions"));
                Add(new NotesCard(ReleaseNotes.OlderText(list.Count - shown)));
            }
        }
    }
}
