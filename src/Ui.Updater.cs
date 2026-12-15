namespace PxeVice
{
    using System;
    using System.Diagnostics;
    using System.Drawing;
    using System.Drawing.Drawing2D;
    using System.Threading;
    using System.Windows.Forms;

    // The mark of PxeVice at the left of the heading of the update window.
    sealed class UpdateMark : Control
    {
        readonly Theme theme;

        public UpdateMark(Theme t)
        {
            theme = t;
            Size = new Size(Dpi.S(32), Dpi.S(32));
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            TabStop = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Parent != null ? Parent.BackColor : theme.Bg);
            Draw.Mark(e.Graphics, new RectangleF(0, 0, Width, Height));
        }
    }

    // The five steps of an update as a list: done, the one that runs now, and the ones to come. A failed step shows a cross.
    sealed class UpdateStepList : FlatControl
    {
        int current = -1;
        int percent = -1;
        bool failed;
        bool msi = true;

        public UpdateStepList()
        {
            TabStop = false;
            SetStyle(ControlStyles.Selectable, false);
        }

        public static int RowHeight
        {
            get { return Dpi.S(26); }
        }

        public static int WholeHeight
        {
            get { return RowHeight * UpdateSteps.Count; }
        }

        public bool Msi
        {
            get { return msi; }
            set { msi = value; Invalidate(); }
        }

        public void Show(int step, int pct, bool problem)
        {
            current = step;
            percent = pct;
            failed = problem;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : T.Bg);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int d = Dpi.S(16);
            for (int i = 0; i < UpdateSteps.Count; i++)
            {
                int y = i * RowHeight;
                RectangleF c = new RectangleF(Dpi.S(1), y + (RowHeight - d) / 2f, d, d);
                bool done = i < current, now = i == current;
                Color tone = now ? (failed ? T.ErrFg : T.Accent) : done ? T.Accent : T.Divider;
                if (done)
                {
                    using (SolidBrush b = new SolidBrush(tone)) g.FillEllipse(b, c);
                    using (Pen p = new Pen(T.OnAccent, Math.Max(1.5f, Dpi.S(1.6f))))
                    {
                        p.StartCap = p.EndCap = LineCap.Round;
                        p.LineJoin = LineJoin.Round;
                        g.DrawLines(p, new PointF[] { new PointF(c.X + d * 0.28f, c.Y + d * 0.52f), new PointF(c.X + d * 0.44f, c.Y + d * 0.68f), new PointF(c.X + d * 0.74f, c.Y + d * 0.34f) });
                    }
                }
                else if (now && failed)
                {
                    using (SolidBrush b = new SolidBrush(tone)) g.FillEllipse(b, c);
                    using (Pen p = new Pen(Color.White, Math.Max(1.5f, Dpi.S(1.6f))))
                    {
                        p.StartCap = p.EndCap = LineCap.Round;
                        g.DrawLine(p, c.X + d * 0.32f, c.Y + d * 0.32f, c.X + d * 0.68f, c.Y + d * 0.68f);
                        g.DrawLine(p, c.X + d * 0.68f, c.Y + d * 0.32f, c.X + d * 0.32f, c.Y + d * 0.68f);
                    }
                }
                else if (now)
                {
                    using (Pen p = new Pen(tone, Math.Max(2f, Dpi.S(2f)))) g.DrawEllipse(p, c.X + 1, c.Y + 1, d - 2, d - 2);
                    float k = d * 0.28f;
                    using (SolidBrush b = new SolidBrush(tone)) g.FillEllipse(b, c.X + (d - k) / 2f, c.Y + (d - k) / 2f, k, k);
                }
                else
                {
                    using (Pen p = new Pen(tone, 1.5f)) g.DrawEllipse(p, c.X + 1, c.Y + 1, d - 2, d - 2);
                }
                string name = UpdateSteps.Name((UpdateStep)i);
                if (i == (int)UpdateStep.Installing && !msi) name = "Replace PxeVice.exe";
                Font f = now ? Fonts.UiSemibold : Fonts.Ui;
                Color text = now ? (failed ? T.ErrFg : T.Text) : done ? T.Text2 : T.Text3;
                int x = Dpi.S(30);
                Draw.Text(g, name, f, new Rectangle(x, y, Math.Max(0, Width - x - Dpi.S(60)), RowHeight), text, Draw.Line);
                if (now && !failed && i == (int)UpdateStep.Downloading && percent > 0 && percent < 100)
                    Draw.Text(g, percent + " %", T.Num(Fonts.Small), new Rectangle(Width - Dpi.S(56), y, Dpi.S(56), RowHeight), T.Text2, Draw.Line | TextFormatFlags.Right);
            }
        }
    }

    // The bar at the bottom of the update window in the colours of the theme: a part that moves while the length is not known,
    // and a part that grows with the download.
    sealed class UpdateBar : FlatControl
    {
        readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        float pos;
        bool running;
        int percent = -1;

        public UpdateBar()
        {
            Height = Dpi.S(4);
            TabStop = false;
            SetStyle(ControlStyles.Selectable, false);
            timer.Interval = 30;
            timer.Tick += delegate
            {
                pos += 0.012f;
                if (pos > 1.2f) pos = -0.3f;
                Invalidate();
            };
        }

        public bool Running
        {
            get { return running; }
            set
            {
                if (running == value) return;
                running = value;
                pos = -0.3f;
                if (value) timer.Start(); else timer.Stop();
                Invalidate();
            }
        }

        // 0 to 100 for a bar that fills, -1 for one that moves.
        public int Percent
        {
            get { return percent; }
            set { if (percent == value) return; percent = value; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(T.Divider);
            if (!running) return;
            using (SolidBrush b = new SolidBrush(T.Accent))
            {
                if (percent >= 0) g.FillRectangle(b, 0, 0, Width * Math.Min(100, percent) / 100, Height);
                else
                {
                    int w = Math.Max(Dpi.S(60), Width / 4);
                    g.FillRectangle(b, (int)(pos * Width), 0, w, Height);
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) timer.Dispose();
            base.Dispose(disposing);
        }
    }

    // The update window: PxeVice's own, with the mark, the five steps, what is done now and a bar in the colours of the theme.
    // It is the only window of an update. When something goes wrong it says what, names the log of Windows Installer when there
    // is one, and offers Retry, the log and the release page.
    public sealed class UpdaterForm : Form, IUpdateProgress
    {
        readonly Label heading, status;
        readonly UpdateStepList steps = new UpdateStepList();
        readonly UpdateBar bar = new UpdateBar();
        readonly Panel buttons = new Panel();
        readonly FlatButton bLog;
        readonly Theme theme;
        readonly bool canCancel;
        readonly ManualResetEvent answered = new ManualResetEvent(false);
        UpdateChoice choice = UpdateChoice.Close;
        bool done, failed;
        string logPath;
        // Cancelled and Lock are read and set together under this lock, so a close and the start of the install never cross.
        readonly object gate = new object();
        bool cancelled, locked;

        // True when the window was closed while it could still stop the update.
        public bool Cancelled
        {
            get { lock (gate) return cancelled; }
        }

        // From now on the window cannot stop the update (the helper is about to take over). False when it was stopped already.
        public bool Lock()
        {
            lock (gate)
            {
                if (cancelled) return false;
                locked = true;
                return true;
            }
        }

        // The update did not start: the window can stop a Retry again.
        public void Unlock()
        {
            lock (gate) locked = false;
        }

        public UpdaterForm(string version, Theme t) : this(version, t, false, true)
        {
        }

        // canCancel: the window of PxeVice itself while it downloads. Closing it then stops the update.
        public UpdaterForm(string version, Theme t, bool canCancel, bool msi)
        {
            theme = t;
            this.canCancel = canCancel;
            Text = "PxeVice update";
            Font = Fonts.Ui;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = true;
            ShowInTaskbar = true;
            StartPosition = FormStartPosition.CenterScreen;
            Icon = Program.AppIcon();
            ClientSize = new Size(Dpi.S(540), BaseHeight);
            Padding = new Padding(Dpi.S(24), Dpi.S(22), Dpi.S(24), Dpi.S(14));
            BackColor = t.Bg;
            ForeColor = t.Text;

            // The mark and the heading on one line, as in the main window.
            Panel top = new Panel();
            top.Dock = DockStyle.Top;
            top.Height = Dpi.S(40);
            top.BackColor = t.Bg;
            UpdateMark mark = new UpdateMark(t);
            mark.Location = new Point(0, (top.Height - mark.Height) / 2);
            heading = new Label();
            heading.Font = Fonts.Title;
            heading.AutoSize = false;
            heading.TextAlign = ContentAlignment.MiddleLeft;
            heading.Bounds = new Rectangle(mark.Width + Dpi.S(12), 0, Dpi.S(460), top.Height);
            heading.BackColor = t.Bg;
            heading.ForeColor = t.Text;
            heading.UseMnemonic = false;
            heading.Text = "Updating PxeVice" + (string.IsNullOrEmpty(version) ? "" : " to " + version);
            top.Controls.Add(mark);
            top.Controls.Add(heading);

            steps.Dock = DockStyle.Top;
            steps.Height = UpdateStepList.WholeHeight + Dpi.S(12);
            steps.Padding = new Padding(0, Dpi.S(12), 0, 0);
            steps.Msi = msi;
            steps.ApplyTheme(t);

            status = new Label();
            status.Dock = DockStyle.Fill;
            status.Padding = new Padding(0, Dpi.S(6), 0, 0);
            status.BackColor = t.Bg;
            status.ForeColor = t.Text2;
            status.UseMnemonic = false;
            status.Text = "Starting…";

            buttons.Dock = DockStyle.Bottom;
            buttons.Height = Dpi.S(58);
            buttons.Padding = new Padding(0, Dpi.S(6), 0, Dpi.S(14));
            buttons.BackColor = t.Bg;
            buttons.Visible = false;
            Button("Close", false, UpdateChoice.Close);
            Button("Release page", false, UpdateChoice.ReleasePage);
            Button("Retry", true, UpdateChoice.Retry);
            bLog = new FlatButton("Show the log", null);
            bLog.Compact = true;
            bLog.AutoWidth();
            bLog.Width += Dpi.S(8);
            bLog.Dock = DockStyle.Left;
            bLog.Click += delegate { ShowLog(); };
            bLog.ApplyTheme(t);
            bLog.Visible = false;
            buttons.Controls.Add(bLog);

            bar.ApplyTheme(t);
            bar.Dock = DockStyle.Bottom;
            bar.Running = true;

            Controls.Add(status);
            Controls.Add(steps);
            Controls.Add(top);
            Controls.Add(buttons);
            Controls.Add(bar);
            FormClosing += delegate (object s, FormClosingEventArgs e)
            {
                if (done || e.CloseReason != CloseReason.UserClosing) return;
                if (failed)
                {
                    // The helper still has to start PxeVice again before its window goes.
                    Answer(UpdateChoice.Close, false);
                    if (!canCancel) e.Cancel = true;
                    return;
                }
                lock (gate)
                {
                    if (canCancel && !locked) cancelled = true;
                    else e.Cancel = true;
                }
            };
            // A worker that waits for an answer is never left waiting on a window that has gone.
            FormClosed += delegate { answered.Set(); };
            HandleCreated += delegate { Draw.TitleBar(Handle, theme); };
        }

        // The window with no problem to show: the mark, the heading, the steps, one line and the bar.
        static int BaseHeight
        {
            get { return Dpi.S(22) + Dpi.S(40) + UpdateStepList.WholeHeight + Dpi.S(12) + Dpi.S(44) + Dpi.S(14) + Dpi.S(4); }
        }

        FlatButton Button(string text, bool primary, UpdateChoice c)
        {
            FlatButton b = new FlatButton(text, null);
            b.Primary = primary;
            b.AutoWidth();
            b.Width = Math.Max(b.Width + Dpi.S(8), Dpi.S(88));
            b.Dock = DockStyle.Right;
            b.Click += delegate { Answer(c, true); };
            b.ApplyTheme(theme);
            Panel gap = new Panel();
            gap.Width = Dpi.S(8);
            gap.Dock = DockStyle.Right;
            buttons.Controls.Add(gap);
            buttons.Controls.Add(b);
            return b;
        }

        // close: the window of PxeVice itself closes after Close or Release page; false when it is closing already. The helper's
        // window stays until Finish, after PxeVice has been started again.
        void Answer(UpdateChoice c, bool close)
        {
            if (!failed) return;
            choice = c;
            failed = false;
            // The helper goes on after any answer (it starts PxeVice again), so it shows that it works again.
            if (c == UpdateChoice.Retry || !canCancel) Working();
            else done = true;
            answered.Set();
            if (close && c != UpdateChoice.Retry && canCancel) Close();
        }

        void Working()
        {
            buttons.Visible = false;
            bar.Visible = true;
            bar.Running = true;
            status.ForeColor = theme.Text2;
            ClientSize = new Size(ClientSize.Width, BaseHeight);
        }

        void ShowLog()
        {
            try { if (logPath != null) Process.Start("explorer.exe", "/select,\"" + logPath + "\""); }
            catch (Exception) { }
        }

        public string StatusText
        {
            get { return status.Text; }
        }

        // Shows a step. For a screenshot or on the UI thread.
        public void ShowStep(UpdateStep step, string text)
        {
            ShowStep(step, text, -1);
        }

        // percent: how far the download is, or -1 when it is not known or the step is another.
        public void ShowStep(UpdateStep step, string text, int percent)
        {
            steps.Show((int)step, percent, false);
            bar.Percent = step == UpdateStep.Downloading && percent >= 0 ? percent : -1;
            status.Text = text;
        }

        // Shows a problem and its buttons without waiting for the answer. For a screenshot or on the UI thread.
        public void ShowProblem(string message, string log)
        {
            failed = true;
            logPath = log;
            steps.Show(Math.Max(0, stepNow), -1, true);
            status.ForeColor = theme.ErrFg;
            status.Text = message;
            bar.Running = false;
            bar.Visible = false;
            bLog.Visible = log != null;
            buttons.Visible = true;
            int text = Draw.WrapHeight(message, Fonts.Ui, ClientSize.Width - Padding.Horizontal);
            int need = Dpi.S(22) + Dpi.S(40) + UpdateStepList.WholeHeight + Dpi.S(12) + Dpi.S(6) + text + buttons.Height + Dpi.S(20);
            ClientSize = new Size(ClientSize.Width, Math.Max(BaseHeight + Dpi.S(30), need));
            if (Visible) buttons.BringToFront();
        }

        int stepNow = -1;

        public void Step(UpdateStep step, string text)
        {
            Ui(delegate { stepNow = (int)step; ShowStep(step, text, -1); }, false);
        }

        // The percent of the download, from the worker thread.
        public void Progress(int percent)
        {
            Ui(delegate { stepNow = (int)UpdateStep.Downloading; steps.Show(stepNow, percent, false); bar.Percent = percent; }, false);
        }

        public UpdateChoice Failed(string message, string log)
        {
            answered.Reset();
            choice = UpdateChoice.Close;
            if (!Ui(delegate { ShowProblem(message, log); }, true)) return UpdateChoice.Close;
            answered.WaitOne();
            return choice;
        }

        public void Finish()
        {
            Ui(delegate
            {
                done = true;
                Close();
            }, false);
        }

        // False when the window has gone and nothing was shown.
        bool Ui(MethodInvoker a, bool wait)
        {
            if (IsDisposed || !IsHandleCreated) return false;
            try
            {
                if (wait) Invoke(a);
                else BeginInvoke(a);
                return true;
            }
            catch (InvalidOperationException) { return false; }
        }
    }
}
