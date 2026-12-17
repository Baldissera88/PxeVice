namespace PxeVice
{
    using System;
    using System.Drawing;
    using System.Threading;
    using System.Windows.Forms;
    using Vice.Shared;

    // The version card on the Overview, in both layouts: PxeVice's side of src/VersionCard.cs and src/Ui.VersionCard.cs.
    public sealed partial class MainForm
    {
        VersionCardDriver versionDriver;
        // The check was asked for from the menu or the palette, so its answer is also said in the status bar.
        bool manualAsked;

        // One model for the window; the Overview has the card that shows it.
        VersionCardDriver VersionDriver
        {
            get
            {
                if (versionDriver != null) return versionDriver;
                versionDriver = new VersionCardDriver(new CardHost(this), this);
                if (demo || Program.Start.Shot != null) VersionHost.Shot(versionDriver.Model, Program.Start.UpdateState, Cli.Version, DateTime.Now);
                FormClosed += delegate { versionDriver.Dispose(); };
                UpdateHost.Model = versionDriver.Model;
                UpdateHost.CheckNow = delegate { versionDriver.Model.CheckNow(); };
                UpdateHost.SettingChanged = delegate { versionDriver.Model.Refresh(); };
                versionDriver.Model.Changed += delegate { if (UpdateHost.CardChanged != null) UpdateHost.CardChanged(); };
                return versionDriver;
            }
        }

        VersionCard NewVersionCard()
        {
            VersionCard c = new VersionCard(VersionDriver.Model);
            c.Font = Fonts.Ui;
            c.UiScale = Dpi.Scale;
            return c;
        }

        // The check at once when the window is shown, then every 6 hours. Not in the demo or a picture: the card shows its
        // made-up state there.
        void OpenVersionCard()
        {
            if (demo || Program.Start.Shot != null) return;
            VersionDriver.Open();
        }

        sealed class CardHost : IVersionHost
        {
            readonly MainForm f;
            bool? msi;

            public CardHost(MainForm f) { this.f = f; }

            public string Product { get { return "PxeVice"; } }
            public string Version { get { return Cli.Version; } }
            public string BuildDate { get { return Program.BuildDate; } }

            public bool IsMsi
            {
                get
                {
                    if (Program.Start.Shot != null) return true;
                    if (!msi.HasValue) msi = Updater.IsInstalled(Program.Location);
                    return msi.Value;
                }
            }

            public VersionCardColors Colors
            {
                get
                {
                    Theme t = f.theme ?? Theme.Light();
                    VersionCardColors c = new VersionCardColors();
                    c.Back = t.Bg.ToArgb();
                    c.Card = t.Card.ToArgb();
                    c.Line = t.Stroke.ToArgb();
                    c.Text = t.Text.ToArgb();
                    c.Text2 = t.Text2.ToArgb();
                    c.Accent = t.Accent.ToArgb();
                    c.OnAccent = t.OnAccent.ToArgb();
                    c.Hover = t.Hover.ToArgb();
                    c.Ok = t.OkFg.ToArgb();
                    c.Warn = t.WarnFg.ToArgb();
                    c.Err = t.ErrFg.ToArgb();
                    return c;
                }
            }

            // The device, without the policy: SYSTEM, Windows PE, setup, a task sequence, and the demo.
            public string Quiet
            {
                get
                {
                    if (Program.Start.Shot != null) return null;
                    if (f.demo) return Updater.NotInDemo;
                    return DeviceGate.ForThisDevice(false, true);
                }
            }

            public bool PolicyOff { get { return Updater.Policy(Updater.PolicyCheck); } }

            // The policy DisableUpdateInstall. A picture can show the card without Update.
            public bool InstallOff
            {
                get
                {
                    if (Program.Start.Shot != null) return Program.Start.UpdateState == "noinstall";
                    return Updater.Policy(Updater.PolicyInstall);
                }
            }

            public bool CheckOn { get { return Updater.CheckOn; } }

            public void CheckNow(Action<VersionCheck> done)
            {
                bool manual = f.manualAsked;
                f.manualAsked = false;
                // While an install runs, the answer that started it stays.
                if (f.installingUpdate && Updater.Last != null) { done(VersionHost.ToCard(Updater.Last)); return; }
                Updater.CheckAsync(delegate (UpdateInfo r)
                {
                    f.UiLater(delegate { f.UpdateChecked(r, manual); });
                    done(VersionHost.ToCard(r));
                });
            }

            // Looks at the release again, then installs what it found, after the question that PxeVice always asks first.
            public void Install(VersionCheck shown, Action<VersionCheck> resolved)
            {
                UpdateInfo last = Updater.Last;
                UpdateInfo old = last != null && last.Newer && last.Latest == shown.Latest ? last : null;
                Thread th = new Thread(delegate ()
                {
                    UpdateInfo fresh = null;
                    try { fresh = Updater.Check(); }
                    catch (Exception) { fresh = null; }
                    UpdateInfo go = VersionHost.PickForInstall(old, fresh);
                    bool answered = fresh != null && (fresh.Error == null || fresh.Publishing);
                    resolved(answered ? VersionHost.ToCard(fresh) : null);
                    f.UiLater(delegate
                    {
                        if (go != null) { f.InstallUpdate(go, false); return; }
                        if (fresh != null && fresh.Publishing) f.Status(fresh.Error);
                        else if (fresh != null && fresh.Error == null) f.Status("PxeVice " + Cli.Version + " is up to date.");
                        else f.Status(fresh != null && fresh.Error != null ? fresh.Error : "GitHub could not be reached.");
                    });
                });
                th.IsBackground = true;
                th.Start();
            }

            public void WhatsNew()
            {
                UpdateInfo r = Updater.Last;
                if (r != null && r.Newer) { UpdateHost.ShowRelease(f, f.theme, r); return; }
                UpdateHost.ShowNotes(f, f.theme);
            }
        }
    }
}
