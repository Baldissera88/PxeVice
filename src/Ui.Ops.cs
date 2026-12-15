namespace PxeVice
{
    using System;
    using System.Collections.Generic;
    using System.Windows.Forms;

    // The hooks of Ui.Hooks.cs that the operations part implements: lost connection, Watch window, CSV, usage data.
    public sealed partial class MainForm
    {
        partial void ReadStarted(bool quiet)
        {
            SnapshotAwaited();
            OfflineReadStarted(quiet);
        }

        partial void ReadFailed(Exception err, bool connectFailed, bool quiet, ref bool handled)
        {
            OfflineReadFailed(err, quiet, ref handled);
        }

        partial void AfterBind(SiteData d, bool quiet)
        {
            OfflineAfterBind();
            WatchAfterBind(d);
        }

        partial void WatchChanged(bool on)
        {
            OpsWatchChanged(on);
        }

        partial void OpsKey(Keys keyData, ref bool handled)
        {
            if (keyData == (Keys.Control | Keys.Shift | Keys.W))
            {
                ToggleWatchWindow();
                handled = true;
            }
        }

        partial void StartOps()
        {
            StartOffline();
            StartUsage();
            WatchAtStart();
        }

        partial void ClosingOps()
        {
            StopOffline();
            StopWatchHost();
            Telemetry.Exit();
        }

        partial void PaletteOps(List<CommandEntry> l)
        {
            l.Add(PaletteAction("Watch window", "A small window that stays on top and tells about new PXE boots", "watch window alerts tray notification pin", "Ctrl+Shift+W", Glyphs.Watch, delegate { ToggleWatchWindow(); }));
            l.Add(PaletteAction("Export the machines as CSV", "Save the machines on the list as a CSV file", "export csv machines list save spreadsheet", "", Glyphs.Export, delegate { ExportMachines(); }, machines.Rows.Count > 0));
            l.Add(PaletteAction("Export the PXE boots as CSV", "Save the PXE boots on the list as a CSV file", "export csv pxe boots requests save spreadsheet", "", Glyphs.Export, delegate { ExportRequests(); }, data != null && data.Requests.Count > 0));
            l.Add(PaletteAction("Read again after a lost connection", "Retry reading the site and SMSPXE.log", "retry offline connection network", "", Glyphs.Refresh, delegate { RetryOffline(); }, Offline));
            CommandEntry sent = PaletteAction("What is sent", "The exact text of the anonymous usage data", "usage data privacy telemetry statistics json", "", Glyphs.Shield, delegate { ShowSentWindow(); });
            sent.Group = CommandGroups.Help;
            l.Add(sent);
        }

        static CommandEntry PaletteAction(string title, string detail, string keywords, string hint, string glyph, System.Action run)
        {
            return PaletteAction(title, detail, keywords, hint, glyph, run, true);
        }

        static CommandEntry PaletteAction(string title, string detail, string keywords, string hint, string glyph, System.Action run, bool enabled)
        {
            CommandEntry e = new CommandEntry();
            e.Group = CommandGroups.Actions;
            e.Title = title;
            e.Detail = detail;
            e.Keywords = keywords;
            e.Hint = hint;
            e.Glyph = glyph;
            e.Enabled = enabled;
            e.Run = run;
            return e;
        }

        partial void HelpMenuOps(ContextMenuStrip m)
        {
            Menus.Separator(m);
            Menus.Add(m, "Watch window   Ctrl+Shift+W", delegate { ToggleWatchWindow(); });
            Menus.Add(m, "What is sent (usage data)…", delegate { ShowSentWindow(); });
        }
    }
}
