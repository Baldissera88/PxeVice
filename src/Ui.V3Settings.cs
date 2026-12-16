namespace PxeVice
{
    using System;
    using System.Drawing;
    using System.Windows.Forms;

    // Settings as a page of the new layout. It hosts the Settings window inside the page (PageForm.EmbedIn), so the
    // subjects, the search and the rows are the same code as the classic window. Leaving the page runs what Settings does
    // when it closes.
    public sealed class V3SettingsPage : ShellPage
    {
        readonly Panel view = new Panel();
        readonly Func<string, SettingsDialog> make;
        readonly Action<SettingsDialog> wire, after, wireLayout;
        readonly Action openWindow;
        SettingsDialog dialog;
        Panel note;
        bool activating;
        string setting, lastState;

        public V3SettingsPage(Func<string, SettingsDialog> make, Action<SettingsDialog> wire, Action<SettingsDialog> after, Action openWindow, Action<SettingsDialog> wireLayout)
        {
            this.make = make;
            this.wire = wire;
            this.after = after;
            this.openWindow = openWindow;
            this.wireLayout = wireLayout;
            view.AccessibleName = "Settings";
        }

        public override string Id { get { return ShellPages.Settings; } }
        public override string Title { get { return "Settings"; } }
        public override Control View { get { return view; } }

        public override void Activate(ShellContext ctx, string state)
        {
            base.Activate(ctx, state);
            Safe.Run(delegate
            {
                string page = PlaceState.Get(state, "page");
                string one = PlaceState.Get(state, "setting");
                // Already open: only the subject or the setting changes, and Settings is neither closed nor made again.
                if (dialog != null)
                {
                    Reuse(page, one, PlaceState.Get(state, "then"));
                    return;
                }
                EndDialog();
                activating = true;
                try
                {
                    // A new window on every visit: it reads the policy and the saved values once, when it is made.
                    SettingsDialog d = make(page);
                    if (wire != null) wire(d);
                    if (wireLayout != null) wireLayout(d);
                    d.EmbedIn(view);
                    if (!d.Embedded)
                    {
                        // This part cannot host Settings: it opens in its own window instead.
                        d.Dispose();
                        ShowNote();
                        return;
                    }
                    d.LeaveRequested += OnLeaveRequested;
                    d.PageShown += OnPageShown;
                    d.ApplyEmbeddedLook();
                    if (one != null && page != null) d.ShowPage(page, one);
                    dialog = d;
                    setting = one;
                    RunThen(d, PlaceState.Get(state, "then"));
                    lastState = PlaceState.Make("page", d.CurrentPage, "setting", one);
                }
                finally { activating = false; }
            });
        }

        void RunThen(SettingsDialog d, string then)
        {
            if (string.IsNullOrEmpty(then)) return;
            view.BeginInvoke((MethodInvoker)delegate
            {
                if (dialog != d) return;
                if (then == "export") d.ExportNow();
                else if (then == "import") d.ImportNow();
                else if (then == "changed") d.ShowChangedList();
            });
        }

        void Reuse(string page, string one, string then)
        {
            SettingsDialog d = dialog;
            activating = true;
            try
            {
                if (page != null) d.ShowPage(page, one);
                setting = one;
                lastState = PlaceState.Make("page", d.CurrentPage, "setting", one);
            }
            finally { activating = false; }
            RunThen(d, then);
        }

        public override void Deactivate()
        {
            Safe.Run(delegate { EndDialog(); });
        }

        // Ends the dialog: runs what Settings does when it closes.
        void EndDialog()
        {
            if (note != null)
            {
                view.Controls.Remove(note);
                note.Dispose();
                note = null;
            }
            SettingsDialog d = dialog;
            if (d == null) return;
            dialog = null;
            d.LeaveRequested -= OnLeaveRequested;
            d.PageShown -= OnPageShown;
            try
            {
                lastState = PlaceState.Make("page", d.CurrentPage, "setting", setting);
                if (after != null) after(d);
            }
            finally
            {
                view.Controls.Remove(d);
                d.Dispose();
            }
        }

        // The page that cannot host the Settings window says so, and opens the window on a button.
        void ShowNote()
        {
            Theme t = Theme ?? Theme.Light();
            note = new Panel();
            note.Dock = DockStyle.Fill;
            note.BackColor = t.Bg;
            FlatButton open = new FlatButton("Open Settings", Glyphs2.Settings);
            open.Primary = true;
            open.Click += Safe.Wrap(delegate { if (openWindow != null) openWindow(); });
            open.ApplyTheme(t);
            Label text = new Label();
            text.Text = "Settings open in a window of their own.";
            text.AutoSize = true;
            text.ForeColor = t.Text2;
            text.BackColor = t.Bg;
            text.Font = Fonts.Ui;
            note.Controls.Add(text);
            note.Controls.Add(open);
            note.Resize += delegate
            {
                text.Location = new Point(Dpi.S(24), Dpi.S(24));
                open.Location = new Point(Dpi.S(24), text.Bottom + Dpi.S(12));
            };
            view.Controls.Add(note);
            note.BringToFront();
        }

        // Esc, or code in the window that closes it: the search is cleared.
        void OnLeaveRequested(object sender, EventArgs e)
        {
            if (dialog == null) return;
            Ctx.Go(ShellPages.Overview, null);
        }

        void OnPageShown(object sender, EventArgs e)
        {
            if (activating || dialog == null) return;
            setting = null;
            lastState = PlaceState.Make("page", dialog.CurrentPage, null, null);
            RaiseStateChanged();
        }

        public override string SaveState()
        {
            return dialog != null ? PlaceState.Make("page", dialog.CurrentPage, "setting", setting) : lastState;
        }

        public override void ApplyTheme(Theme t)
        {
            base.ApplyTheme(t);
            view.BackColor = t.Bg;
            if (dialog != null) dialog.Retheme(t);
        }

        public override void Shot(ShotRequest r)
        {
            SettingsDialog.RememberPage = false;
        }
    }
}
