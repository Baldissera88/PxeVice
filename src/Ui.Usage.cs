namespace PxeVice
{
    using System;
    using System.Drawing;
    using System.IO;
    using System.Net;
    using System.Text;
    using System.Windows.Forms;

    // The usage data of this run: starts it, counts, sends the days that wait 20 seconds after the start, and writes at exit.
    // Only the PxeVice window does this. The command line, the demo and screenshot runs never count and never send.
    public static class Telemetry
    {
        // Screenshots of the usage pages pretend that the build has a connection string, and that nobody has answered yet.
        public static bool ShotDemo;
        // The number of PXE points of the site in use. Set by the main window.
        public static Func<int> PxePoints;

        static UsageData data;
        static bool started, suppressed;
        static string blocked;
        static DateTime checkedAt = DateTime.MinValue;
        static System.Threading.Timer sendTimer;
        static readonly object sync = new object();
        const string DemoString = "InstrumentationKey=00000000-0000-0000-0000-000000000000;IngestionEndpoint=https://example.invalid/";

        public static ConnectionInfo Info
        {
            get { return ConnectionInfo.Parse(ConnectionInfo.BuildString) ?? (ShotDemo ? ConnectionInfo.Parse(DemoString) : null); }
        }

        public static UsageData Data
        {
            get
            {
                lock (sync)
                {
                    if (data == null)
                    {
                        data = new UsageData(new PrefsSettingStore(), delegate (string p, string n) { return DeviceGate.ReadRegistry(p, n); }, Info, null);
                        data.Env = ReadEnvironment;
                        data.Post = HttpPost;
                        data.Gate = Gate;
                    }
                    return data;
                }
            }
        }

        // Why nothing may be counted or sent now, or null. The device is read again once a minute.
        static string Gate()
        {
            lock (sync)
            {
                if (suppressed) return blocked ?? UsageGate.DemoReason;
                if (!started) return DeviceGate.NoWindow;
                if (DateTime.UtcNow - checkedAt > TimeSpan.FromMinutes(1))
                {
                    checkedAt = DateTime.UtcNow;
                    blocked = UsageGate.ReasonNow(false, false);
                }
                return blocked;
            }
        }

        static UsageEnvironment ReadEnvironment()
        {
            UsageEnvironment e = UsageEnvironment.Read(delegate (string p, string n) { return DeviceGate.ReadRegistry(p, n); }, Cli.Version, Theme.SavedName(), Updater.IsInstalled(Program.Location) ? "msi" : "exe");
            try
            {
                e.Layout = LayoutChoice.Resolve(LayoutChoice.FromPolicy(), Prefs.Get(LayoutChoice.PrefKey, null), Program.Start.Layout, false);
                e.Account = RunAs.Account != null ? "service" : "own";
                e.Sites = UsageNames.Range(Sites.All().Count);
                Func<int> p = PxePoints;
                e.PxePoints = UsageNames.Range(p == null ? 0 : p());
            }
            catch (Exception) { }
            return e;
        }

        public static void Count(string name)
        {
            try
            {
                if (started && !suppressed) Data.Count(name);
            }
            catch (Exception) { }
        }

        // Not in the demo, not in a screenshot run, and not where the device gate says no: SYSTEM, Windows PE, setup, a task sequence.
        public static void Start(bool demo, bool screenshot)
        {
            try
            {
                if (ShotDemo) return;
                string why = UsageGate.ReasonNow(demo, screenshot);
                if (why != null) { suppressed = true; blocked = why; return; }
                if (!Data.Available) return;
                started = true;
                checkedAt = DateTime.UtcNow;
                blocked = null;
                UsageCounter.Sink = Count;
                AppDomain.CurrentDomain.UnhandledException += delegate (object s, UnhandledExceptionEventArgs e) { Crash(e.ExceptionObject as Exception); };
                if (!Data.IsOn) return;
                Data.Load();
                StartSending();
            }
            catch (Exception) { }
        }

        static void StartSending()
        {
            if (sendTimer != null) return;
            sendTimer = new System.Threading.Timer(delegate
            {
                try
                {
                    if (Gate() != null) return;
                    Data.SendPending(DateTime.UtcNow);
                }
                catch (Exception) { }
            }, null, 20000, System.Threading.Timeout.Infinite);
        }

        // The person turned usage data on or off.
        public static void SetOn(bool on)
        {
            try
            {
                Data.SetOn(on);
                if (on && started && !suppressed) { Data.Load(); Data.Count("starts"); StartSending(); }
                if (!on && sendTimer != null) { sendTimer.Dispose(); sendTimer = null; }
            }
            catch (Exception) { }
        }

        public static void Exit()
        {
            try
            {
                if (sendTimer != null) { sendTimer.Dispose(); sendTimer = null; }
                if (started && !suppressed) Data.Flush();
            }
            catch (Exception) { }
        }

        public static void Crash(Exception ex)
        {
            try
            {
                if (started && !suppressed) Data.RecordCrash(ex);
            }
            catch (Exception) { }
        }

        // The window asks once, when the build has usage data, nobody has decided and this device may send.
        public static bool CanAsk
        {
            get
            {
                try { return (ShotDemo || (started && !suppressed)) && Data.NeedsQuestion; }
                catch (Exception) { return false; }
            }
        }

        static bool HttpPost(string url, string body)
        {
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                req.Method = "POST";
                req.ContentType = "application/json; charset=utf-8";
                req.UserAgent = "PxeVice/" + Cli.Version;
                req.Timeout = 10000;
                req.ReadWriteTimeout = 10000;
                req.AllowAutoRedirect = false;
                IWebProxy proxy = WebRequest.GetSystemWebProxy();
                if (proxy != null) proxy.Credentials = CredentialCache.DefaultNetworkCredentials;
                req.Proxy = proxy;
                byte[] bytes = new UTF8Encoding(false).GetBytes(body);
                req.ContentLength = bytes.Length;
                using (Stream s = req.GetRequestStream()) s.Write(bytes, 0, bytes.Length);
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                {
                    int code = (int)resp.StatusCode;
                    return code == 200 || code == 206;
                }
            }
            catch (WebException ex)
            {
                // Data the service refuses would be refused again: drop it.
                HttpWebResponse hr = ex.Response as HttpWebResponse;
                return hr != null && hr.StatusCode == HttpStatusCode.BadRequest;
            }
            catch (Exception) { return false; }
        }
    }

    // The question, asked once in a bar under the header: send anonymous usage data, or not.
    public sealed class UsageBar : FlatControl
    {
        readonly FlatButton on = new FlatButton("Turn on", null), no = new FlatButton("No thanks", null), what = new FlatButton("What is sent", null);
        public event EventHandler TurnedOn, Declined, ShowSent;

        public UsageBar()
        {
            Dock = DockStyle.Top;
            Height = Dpi.S(48);
            AccessibleName = "Usage data question";
            AccessibleRole = AccessibleRole.Pane;
            foreach (FlatButton b in new FlatButton[] { on, no, what }) { b.Compact = true; b.AutoWidth(); Controls.Add(b); }
            on.Primary = true;
            on.Click += delegate { if (TurnedOn != null) TurnedOn(this, EventArgs.Empty); };
            no.Click += delegate { if (Declined != null) Declined(this, EventArgs.Empty); };
            what.Click += delegate { if (ShowSent != null) ShowSent(this, EventArgs.Empty); };
            LayoutButtons();
        }

        const string Ask = "Help shape PxeVice with anonymous usage data? Nothing that names a machine, a person or a site is sent.";
        const TextFormatFlags TextFlags = TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak;
        Rectangle textBox;
        bool fitting;

        // The sentence has all the room it needs: it wraps to more lines, and on a very narrow window the buttons go under it.
        void LayoutButtons()
        {
            if (fitting || Width <= 0) return;
            fitting = true;
            try
            {
                int pad = Dpi.S(20), gap = Dpi.S(6), bh = on.Height;
                int buttons = on.Width + no.Width + what.Width + 2 * gap;
                int sideWidth = Width - pad - buttons - Dpi.S(20);
                bool under = sideWidth < Dpi.S(260);
                int textWidth = under ? Width - 2 * pad : sideWidth;
                int th = TextRenderer.MeasureText(Ask, Fonts.Ui, new Size(Math.Max(1, textWidth), 0), TextFlags).Height;
                int h = Math.Max(Dpi.S(48), th + Dpi.S(16));
                if (under) h = th + Dpi.S(12) + bh + Dpi.S(12);
                if (Height != h) Height = h;
                textBox = under ? new Rectangle(pad, Dpi.S(8), textWidth, th) : new Rectangle(pad, 0, textWidth, Height);
                int x = Width - Dpi.S(12);
                int y = under ? Height - bh - Dpi.S(10) : (Height - bh) / 2;
                foreach (FlatButton b in new FlatButton[] { on, no, what })
                {
                    x -= b.Width;
                    b.Location = new Point(Math.Max(0, x), y);
                    x -= gap;
                }
                Invalidate();
            }
            finally { fitting = false; }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutButtons();
        }

        public override void ApplyTheme(Theme t)
        {
            base.ApplyTheme(t);
            foreach (FlatButton b in new FlatButton[] { on, no, what }) b.ApplyTheme(t);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(T.AccentSoft);
            TextRenderer.DrawText(g, Ask, Fonts.Ui, textBox, T.Text, TextFlags | (textBox.Height > 0 && textBox.Height == Height ? TextFormatFlags.VerticalCenter : TextFormatFlags.Default));
        }
    }

    // Settings > What is sent: the exact text of the next message, and the install ID.
    public sealed class UsageForm : PageForm
    {
        readonly string json;
        readonly FlatButton copyButton;

        public UsageForm(Theme t, UsageData data, string sampleId) : base("What usage data holds", t)
        {
            Size = new Size(Dpi.S(1000), Dpi.S(760));
            string id;
            bool today;
            json = data.Preview(DateTime.UtcNow, out id, out today);
            if (sampleId != null) id = sampleId;
            bool on = data.IsOn || sampleId != null;
            Add(new SectionTitle("What is sent"));
            Add(new SettingRow(Glyphs.Info, "Why PxeVice asks", UsageText.Why, null));
            SettingRow idRow = new SettingRow(Glyphs.Shield, "Your anonymous install ID", on
                ? "A random number made when you turned usage data on. It is not made from anything on this PC, and it is deleted when you turn usage data off."
                : "Usage data is off, so there is no ID. A random one is made when you turn it on. The text below uses an empty one as an example.", null);
            idRow.Value = on ? id : "none";
            Add(idRow);
            Add(new SectionTitle(today ? "The message for today, as it would be sent tomorrow" : "The next message, exactly as it is sent"));
            SettingRow msg = new SettingRow(Glyphs.Log, "The message", json, null);
            msg.MonoDesc = true;
            Add(msg);
            Add(new SectionTitle("Details"));
            Add(new SettingRow(Glyphs.Shield, "What is sent, and what never is", UsageText.What + " Nothing is sent from the demo, from a screenshot run, on the command line, as SYSTEM, in Windows PE, during Windows setup or the ESP, or while a task sequence runs.", null));
            Add(new SettingRow(Glyphs.Info, "To the author of PxeVice, over HTTPS", on
                ? "Sent once a day, 20 seconds after PxeVice starts, for each earlier day that has not been sent. A crash is sent at the next start. If sending fails, PxeVice tries again at the next start and drops days older than " + UsageData.KeepDays + " days. The address of your PC is not stored: every message says so to the service that receives it."
                : "Nothing is sent while usage data is off. The counts above are empty because nothing is counted.", null));
            copyButton = new FlatButton("Copy the text", Glyphs.Copy);
            copyButton.Dock = DockStyle.Left;
            copyButton.ApplyTheme(t);
            copyButton.Click += Safe.Wrap(delegate { copyButton.Text = Menus.Copy(json) ? "Copied" : "Clipboard busy"; });
            footer.Controls.Add(copyButton);
        }
    }

    public sealed partial class MainForm
    {
        UsageBar usageBar;

        // The start of the window: the usage data of this run, and the question when it has not been answered.
        void StartUsage()
        {
            StartOptions o = Program.Start;
            Telemetry.PxePoints = delegate { return site != null ? site.Info.PxeServers.Count : 0; };
            if (o.Page == "usage-ask" && o.Shot != null) Telemetry.ShotDemo = true;
            Telemetry.Start(demo, o.Shot != null);
            Telemetry.Count("starts");
            if (demo) Telemetry.Count("demo");
            if (Telemetry.CanAsk) AskUsage();
        }

        void AskUsage()
        {
            if (usageBar != null) return;
            usageBar = new UsageBar();
            usageBar.TurnedOn += Safe.Wrap(delegate { if (!Telemetry.ShotDemo) Telemetry.SetOn(true); CloseUsageBar(); });
            usageBar.Declined += Safe.Wrap(delegate { if (!Telemetry.ShotDemo) Telemetry.SetOn(false); CloseUsageBar(); });
            usageBar.ShowSent += Safe.Wrap(delegate { ShowSentWindow(); });
            noticeHost.Controls.Add(usageBar);
            themed.Add(usageBar);
            usageBar.ApplyTheme(theme);
        }

        void CloseUsageBar()
        {
            if (usageBar == null) return;
            noticeHost.Controls.Remove(usageBar);
            themed.Remove(usageBar);
            usageBar.Dispose();
            usageBar = null;
        }

        void ShowSentWindow()
        {
            using (UsageForm f = new UsageForm(theme, Telemetry.Data, Telemetry.ShotDemo ? UsageData.SampleId : null)) f.ShowDialog(this);
        }
    }
}
