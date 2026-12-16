namespace PxeVice
{
    using System;
    using System.Collections.Generic;
    using System.Windows.Forms;

    public sealed partial class MainForm
    {
        // A setting that is used when Settings closes was changed: the site is read again then, and not otherwise.
        bool settingsNeedRead;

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
                if (SettingsCatalog.NeedsRead(id)) settingsNeedRead = true;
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
            OpenSettingsDialog(page, setting, then);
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
                settingsNeedRead = false;
                // The account is not changed under a reset that runs: the change waits until it has finished.
                string wait = siteGate.Request(ResetRunning, busy, true);
                if (wait != null) Status(wait);
                else ApplySiteChange(true);
                return;
            }
            Engine.RequestWindow = TimeSpan.FromHours(Math.Max(1, Prefs.GetInt("RequestHours", 24)));
            if (watching) watchTimer.Interval = Math.Max(3, Prefs.GetInt("WatchSeconds", 10)) * 1000;
            requestSignature = "";
            bool read = settingsNeedRead;
            settingsNeedRead = false;
            if (d.SiteChanged && !demo)
            {
                string detached = null;
                SavedSite cur = Sites.Current();
                switch (SiteEdit.After(true, d.SiteReplaced, cur.Name, !string.IsNullOrEmpty(cur.Name) && Sites.Find(cur.Name) != null))
                {
                    case SiteEdit.Outcome.SaveCopy:
                        // What was typed in the fields goes into the saved copy of the site in use as well.
                        Sites.Save(cur);
                        break;
                    case SiteEdit.Outcome.Detach:
                        // An import or a Reset does not change the saved site. The window shows the server it now uses.
                        Prefs.Set("SiteName", null);
                        detached = "The site is no longer " + cur.Name + ". The saved site " + cur.Name + " was not changed.";
                        break;
                }
                Reconnect();
                if (detached != null) Status(detached);
            }
            else if (data != null && read) Reload(false);
        }
    }
}
