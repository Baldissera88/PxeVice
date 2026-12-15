namespace PxeVice
{
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using System.IO;
    using System.Text;
    using System.Windows.Forms;

    public sealed partial class MainForm
    {
        // ---------- updates ----------

        // Once a day at the most: asks GitHub for the latest release and says so when there is a newer one.
        void StartUpdateCheck()
        {
            Updater.CleanUp(Program.Location);
            if (Updater.CheckBlocked != null || !Updater.DueAt(DateTime.UtcNow)) return;
            Updater.CheckAsync(delegate (UpdateInfo r)
            {
                try { BeginInvoke((MethodInvoker)delegate { UpdateChecked(r); }); }
                catch (Exception) { }
            });
        }

        void UpdateChecked(UpdateInfo r)
        {
            if (r == null || !r.Newer || r.Error != null) return;
            // Do not take the place of a message about a reset that is waiting.
            if (banner.Visible) { Status("PxeVice " + r.Latest + " is available. Settings > Updates shows what is new."); return; }
            Banner("PxeVice " + r.Latest + " is available. You have " + Cli.Version + ".", false, "Update");
        }

        void ShowUpdate()
        {
            UpdateInfo r = Updater.Last;
            if (r == null || !r.Newer) return;
            using (UpdateDialog d = new UpdateDialog(theme, r)) d.ShowDialog(this);
            if (bannerAction == "Update" && !Updater.CanInstall(r, Updater.IsInstalled(Program.Location))) Banner(null, false, null);
        }
    }
}
