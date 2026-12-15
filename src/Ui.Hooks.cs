namespace PxeVice
{
    using System;
    using System.Collections.Generic;
    using System.Windows.Forms;

    // The contract between the parts of PxeVice 3.0. Only partial method declarations and shared fields live here. Each partial
    // method is implemented by exactly one part; one that nobody implements is removed by the compiler together with its calls.
    // Only the lead changes this file.
    public sealed partial class MainForm
    {
        // ---------- reading ----------
        // A read starts (quiet: a Watch read).
        partial void ReadStarted(bool quiet);
        // A read failed. Set handled to true when the hook shows the failure itself, so the banner and the status line are skipped.
        partial void ReadFailed(Exception err, bool connectFailed, bool quiet, ref bool handled);
        // The data of a read was shown.
        partial void AfterBind(SiteData d, bool quiet);
        // Watch was turned on or off.
        partial void WatchChanged(bool on);

        // ---------- window ----------
        // A key before the main window handles it. Set handled to true when the hook used it.
        partial void OpsKey(Keys keyData, ref bool handled);
        // The end of Shown.
        partial void StartOps();
        // The start of OnFormClosing.
        partial void ClosingOps();

        // ---------- command palette ----------
        partial void PaletteUpdate(List<CommandEntry> l);
        partial void PaletteSettings(List<CommandEntry> l);
        partial void PaletteOps(List<CommandEntry> l);

        // ---------- Help menu and What's new ----------
        partial void HelpMenuUpdate(ContextMenuStrip m);
        partial void HelpMenuOps(ContextMenuStrip m);
        partial void ShowWhatsNew();

        // ---------- shared fields ----------
        // Under the banner. Bars for the connection, the usage question and the like go here; it is only visible with a bar in it.
        readonly Panel noticeHost = MakeNoticeHost();
        // True from the start of a reset until it has ended.
        public bool ResetRunning;
        // True while the site cannot be reached and the last data is shown. Set by the lost connection part.
        public bool Offline;

        static Panel MakeNoticeHost()
        {
            Panel p = new Panel();
            p.Dock = DockStyle.Top;
            p.AutoSize = true;
            p.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            p.Visible = false;
            p.ControlAdded += delegate { p.Visible = true; };
            p.ControlRemoved += delegate { p.Visible = p.Controls.Count > 0; };
            return p;
        }
    }

    public sealed partial class SettingsDialog
    {
        // The rows of the Appearance subject.
        partial void BuildAppearance(List<Control> l);
        // Set ready to true when BuildAppearance makes rows: the subject is not shown before.
        partial void AppearanceReady(ref bool ready);
        // Rows added to the end of Data and privacy and of Watch and PXE boots.
        partial void BuildUsageRows(List<Control> l);
        partial void BuildWatchWindowRows(List<Control> l);

        // The layout the main window had when Settings opened, and the one picked here ("classic" or "new", null when none was).
        public string LayoutNow, LayoutPicked;
        #pragma warning disable 67
        public event EventHandler LayoutChanged, SidebarChanged;
        #pragma warning restore 67
    }
}
