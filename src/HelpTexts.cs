namespace PxeVice
{
    using System;
    using System.Collections.Generic;

    // The texts of the Help pages: what PxeVice does, its keyboard shortcuts and its command line.
    public static class HelpTexts
    {
        public const string Blurb = "Shows every PXE boot from SMSPXE.log and what it got, checks why a machine is not offered a task sequence, and clears what the site keeps after a PXE boot, such as PXE flags and Unknown device records, so the machine can PXE boot again. A companion to LogVice, PolicyVice and TrackVice.";

        public const string ExitCodes = "0 when done, 1 on an error, and 2 when nothing was found for the machine, or for /check when something blocks PXE. Use Start-Process with -Wait -PassThru in PowerShell.";

        // The keys of the classic layout, and the ones both layouts share.
        public static readonly string[][] Classic =
        {
            new string[] { "F5", "Read the site and SMSPXE.log again" },
            new string[] { "Ctrl+W", "Start or stop watching" },
            new string[] { "Ctrl+Shift+W", "Open or close the Watch window: a small window that stays on top" },
            new string[] { "Ctrl+R", "Reset the selected machines" },
            new string[] { "Ctrl+E", "Report of the selected machines for the ticket" },
            new string[] { "Ctrl+F", "Search machines and PXE boots" },
            new string[] { "Ctrl+K or Ctrl+P", "The command palette: find a machine, an action, a page or a setting by typing" },
            new string[] { "Ctrl+1 to Ctrl+5", "Overview, Machines, PXE boots, PXE flags, Activity" },
            new string[] { "Ctrl+Tab, Ctrl+Shift+Tab", "The next and the previous tab. Ctrl+PgDn and Ctrl+PgUp do the same" },
            new string[] { "Alt+Left, Alt+Right", "Back and Forward through where you were. The mouse back and forward buttons do the same" },
            new string[] { "Ctrl+L", "Open SMSPXE.log in LogVice" },
            new string[] { "Ctrl+C", "Copy the selected row" },
            new string[] { "Ctrl+,", "Settings" },
            new string[] { "F1", "About PxeVice" },
            new string[] { "Esc", "Clear the search, or close this page" }
        };

        // The keys of the layout in use. The new layout has Health on Ctrl+6, Alt+Home for the Overview and Ctrl+B for the
        // sidebar, and its Ctrl+Tab goes through the pages.
        public static string[][] Shortcuts(bool newLayout)
        {
            if (!newLayout) return Classic;
            List<string[]> list = new List<string[]>();
            foreach (string[] row in Classic)
            {
                if (row[0] == "Ctrl+1 to Ctrl+5")
                {
                    list.Add(new string[] { "Ctrl+1 to Ctrl+6", "Overview, Machines, PXE boots, PXE flags, Activity, Health" });
                    list.Add(new string[] { "Alt+Home", "Go to the Overview" });
                    list.Add(new string[] { "Ctrl+B", "Fold or unfold the sidebar" });
                }
                else if (row[0] == "Ctrl+Tab, Ctrl+Shift+Tab") list.Add(new string[] { row[0], "The next and the previous page. Ctrl+PgDn and Ctrl+PgUp do the same" });
                else if (row[0] == "Ctrl+,") list.Add(new string[] { row[0], "The Settings page" });
                else list.Add(row);
            }
            return list.ToArray();
        }

        // Every way to start PxeVice, as the command line help says.
        public static string[][] CommandLine()
        {
            return Cli.Help;
        }

        // The text of the command line page, for the clipboard.
        public static string CommandLineText()
        {
            System.Text.StringBuilder b = new System.Text.StringBuilder();
            foreach (string[] r in CommandLine()) b.Append(r[0].PadRight(42)).Append(r[1]).Append("\r\n");
            return b.ToString();
        }
    }
}
