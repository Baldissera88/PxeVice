namespace PxeVice
{
    using System;
    using System.Collections.Generic;
    using System.Windows.Forms;

    public sealed partial class MainForm
    {
        // Connects the Settings window to the main window while it is open.
        void WireSettings(SettingsDialog d)
        {
            d.ThemeChanged += delegate
            {
                theme = Theme.Named(Theme.SavedName());
                ApplyTheme();
            };
            // What applies at once is used while Settings is open.
            d.SettingChanged += delegate (string id)
            {
                if (id == "watchseconds" && watching) watchTimer.Interval = Math.Max(3, Prefs.GetInt("WatchSeconds", 10)) * 1000;
            };
        }

        // Opens Settings on a subject, at a setting, and then does what the command says: "export", "import" or "changed".
        void OpenSettingsAt(string page, string setting, string then)
        {
            if (newLayout)
            {
                ShowShellPage(ShellPages.Settings, PlaceState.Make("page", page, "setting", setting, "then", then), true);
                return;
            }
            UsageCounter.Add("settings");
            using (SettingsDialog d = new SettingsDialog(theme, site != null ? site.Info : null, page))
            {
                WireSettings(d);
                if (!string.IsNullOrEmpty(setting)) d.ShowPage(page, setting);
                d.Shown += delegate
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        if (then == "export") d.ExportNow();
                        else if (then == "import") d.ImportNow();
                        else if (then == "changed") d.ShowChangedList();
                    });
                };
                d.ShowDialog(this);
                AfterSettings(d);
            }
        }

        // The command palette: the settings file and the list of changed settings.
        partial void PaletteSettings(List<CommandEntry> l)
        {
            l.Add(SettingsEntry("Export settings\u2026", "Save your settings to a file", "export settings file backup copy", Glyphs.Export, delegate { OpenSettingsAt(SettingsCatalog.Data, "settingstransfer", "export"); }));
            l.Add(SettingsEntry("Import settings\u2026", "Read settings from a file, after a look at what changes", "import settings file restore copy", Glyphs.Export, delegate { OpenSettingsAt(SettingsCatalog.Data, "settingstransfer", "import"); }));
            l.Add(SettingsEntry("Changed settings", "The settings that are not at their default", "changed settings default reset modified", Glyphs2.Settings, delegate { OpenSettingsAt(SettingsCatalog.General, null, "changed"); }));
        }

        static CommandEntry SettingsEntry(string title, string detail, string keywords, string glyph, Action run)
        {
            CommandEntry e = new CommandEntry();
            e.Group = CommandGroups.Settings;
            e.Title = title;
            e.Detail = detail;
            e.Keywords = keywords;
            e.Glyph = glyph;
            e.Run = run;
            return e;
        }

        // What PxeVice does when Settings has closed.
        void AfterSettings(SettingsDialog d)
        {
            if (d.UseAccountNow && !demo)
            {
                if (string.IsNullOrEmpty(Prefs.Get(RunAs.UserPref, null)))
                {
                    RunAs.Stop();
                    Status("No service account is set, so PxeVice uses your own account.");
                }
                else if (Program.UseAccount(this, true)) Status("Connecting as " + RunAs.Account + "…");
                Reconnect();
                return;
            }
            Engine.RequestWindow = TimeSpan.FromHours(Math.Max(1, Prefs.GetInt("RequestHours", 24)));
            if (watching) watchTimer.Interval = Math.Max(3, Prefs.GetInt("WatchSeconds", 10)) * 1000;
            requestSignature = "";
            if (d.SiteChanged && !demo)
            {
                // Changes to the site in use go into its saved copy as well.
                SavedSite cur = Sites.Current();
                if (!string.IsNullOrEmpty(cur.Name) && Sites.Find(cur.Name) != null) Sites.Save(cur);
                Reconnect();
            }
            else if (data != null) Reload(false);
        }
    }
}
