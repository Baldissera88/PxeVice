namespace PxeVice
{
    using System;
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
