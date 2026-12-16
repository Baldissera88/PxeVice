namespace PxeVice
{
    using System;
    using System.Drawing;
    using System.Windows.Forms;

    // The line that says the connection is lost and what is shown instead: the text and a Retry button.
    public sealed class OfflineBar : FlatControl
    {
        readonly FlatButton retry = new FlatButton(OfflineText.Retry, "");
        string text = "";
        public event EventHandler RetryClicked;

        public OfflineBar()
        {
            Dock = DockStyle.Top;
            Height = Dpi.S(36);
            Visible = false;
            AccessibleName = "Connection";
            AccessibleRole = AccessibleRole.StaticText;
            retry.Compact = true;
            retry.AutoWidth();
            retry.Click += delegate
            {
                EventHandler h = RetryClicked;
                if (h != null) h(this, EventArgs.Empty);
            };
            Controls.Add(retry);
            LayoutRetry();
        }

        public string Line
        {
            get { return text; }
            set
            {
                string t = value ?? "";
                if (t == text) return;
                text = t;
                AccessibleName = text.Length > 0 ? text : "Connection";
                Invalidate();
                // Announced to screen readers when the line appears or changes.
                if (text.Length > 0 && IsHandleCreated) AccessibilityNotifyClients(AccessibleEvents.NameChange, -1);
            }
        }

        public bool Trying
        {
            set
            {
                string t = value ? OfflineText.Trying : OfflineText.Retry;
                if (retry.Text == t && retry.Enabled == !value) return;
                retry.Text = t;
                retry.Enabled = !value;
                retry.AutoWidth();
                LayoutRetry();
            }
        }

        void LayoutRetry()
        {
            retry.Location = new Point(Math.Max(0, Width - retry.Width - Dpi.S(12)), (Height - retry.Height) / 2);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutRetry();
        }

        public override void ApplyTheme(Theme t)
        {
            base.ApplyTheme(t);
            retry.ApplyTheme(t);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(T.WarnBg);
            Rectangle r = new Rectangle(Dpi.S(20), 0, Math.Max(0, retry.Left - Dpi.S(28)), Height);
            TextRenderer.DrawText(e.Graphics, text, Fonts.Ui, r, T.WarnFg,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }
    }

    // The lost connection part of the main window: keeps the last data, shows the bar, and reads again when the network is back.
    public sealed partial class MainForm
    {
        readonly OfflineModel offlineModel = new OfflineModel();
        OfflineBar offlineBar;
        NetworkWatch networkWatch;
        static readonly RetryGate NetworkGate = new RetryGate(TimeSpan.FromSeconds(10));
        // --offline in a demo or a screenshot: the bar is shown as if the connection was lost a minute after the read, which is the time the header shows.
        bool shotOffline;

        void EnsureOfflineBar()
        {
            if (offlineBar != null) return;
            offlineBar = new OfflineBar();
            offlineBar.RetryClicked += Safe.Wrap(delegate { RetryOffline(); });
            noticeHost.Controls.Add(offlineBar);
            themed.Add(offlineBar);
            offlineBar.ApplyTheme(theme);
        }

        // The Retry button: reads the site and SMSPXE.log again at once.
        void RetryOffline()
        {
            UsageCounter.Add("offline_retry");
            if (busy) return;
            Reload(false);
        }

        // Shows the bar or hides it, and sets Offline for the parts that read it.
        void UpdateOfflineBar()
        {
            DateTime now = DateTime.UtcNow;
            string line = offlineModel.Line(now, TimeZoneInfo.Local);
            bool was = Offline;
            Offline = offlineModel.SiteOffline;
            // The text of the machine that is shown says whether Reset is on.
            if (was != Offline && data != null) ShowMachine(machines.SelectedItems);
            // With nothing read yet the 2.0 banner tells what failed, so the bar waits for the first data.
            bool show = line != null && data != null;
            if (!show)
            {
                if (offlineBar != null && offlineBar.Visible) offlineBar.Visible = false;
                return;
            }
            EnsureOfflineBar();
            offlineBar.Trying = offlineModel.Reading;
            offlineBar.Line = line;
            if (!offlineBar.Visible) offlineBar.Visible = true;
        }

        void OfflineReadStarted(bool quiet)
        {
            offlineModel.SiteBegin();
            if (offlineBar != null && offlineBar.Visible && !quiet) offlineBar.Trying = true;
        }

        // A failed read. Handled when it was a lost connection and there is data to keep showing.
        void OfflineReadFailed(Exception err, bool quiet, ref bool handled)
        {
            if (shotOffline) { handled = true; return; }
            bool lost = offlineModel.SiteRead(err, DateTime.UtcNow);
            Offline = lost;
            if (lost && data != null)
            {
                handled = true;
                if (!quiet) Status("No connection. PxeVice keeps what it read before.");
            }
            UpdateOfflineBar();
        }

        void OfflineAfterBind()
        {
            if (shotOffline) { UpdateOfflineBar(); return; }
            DateTime now = DateTime.UtcNow;
            offlineModel.SiteRead(null, now);
            offlineModel.LogsRead(store.Servers(), store.LostServers(), now);
            UpdateOfflineBar();
        }

        // The network is back (a pool thread): read again once, when something is offline.
        void NetworkBack()
        {
            if (IsDisposed || !IsHandleCreated) return;
            try
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    Safe.Run(delegate
                    {
                        if (IsDisposed || shotOffline || !offlineModel.AnyOffline || busy || ResetRunning) return;
                        if (!NetworkGate.Allow("read", DateTime.UtcNow)) return;
                        Reload(true);
                    });
                });
            }
            catch (Exception) { }
        }

        void StartOffline()
        {
            StartOptions o = Program.Start;
            if (o.Offline && (demo || o.Shot != null))
            {
                shotOffline = true;
                DateTime t = DateTime.UtcNow;
                offlineModel.SiteRead(null, t);
                offlineModel.SiteRead(new System.Net.Sockets.SocketException(), t.AddMinutes(1));
                // The bar waits for data: the demo has it a moment after the window opens.
                Offline = true;
                if (data != null) UpdateOfflineBar();
            }
            if (o.Shot == null && !demo)
            {
                networkWatch = new NetworkWatch(NetworkWatch.System(), TimeSpan.FromSeconds(2));
                networkWatch.Back += delegate { NetworkBack(); };
            }
        }

        void StopOffline()
        {
            if (networkWatch != null) { networkWatch.Dispose(); networkWatch = null; }
        }
    }
}
