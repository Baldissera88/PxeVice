namespace PxeVice
{
    using System;
    using System.Drawing;
    using System.Runtime.InteropServices;
    using System.Windows.Forms;

    // The helper of an update, started with --apply-update: PxeVice has closed, or is about to.
    public static class UpdateHelper
    {
        [DllImport("user32.dll")]
        static extern bool SetProcessDPIAware();

        public static int Run(string[] args)
        {
            try { SetProcessDPIAware(); } catch (Exception) { }
            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
            }
            catch (InvalidOperationException) { }
            try
            {
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) Dpi.Scale = Math.Max(1f, g.DpiX / 96f);
            }
            catch (Exception) { }
            Fonts.Init();
            UpdateJob job = new UpdateJob(args);
            Theme t = Theme.Named(Program.ThemeOverride ?? Theme.SavedName());
            using (UpdaterForm f = new UpdaterForm(job.Version, t, false, job.Msi))
            {
                f.Shown += delegate { System.Threading.ThreadPool.QueueUserWorkItem(delegate { job.Run(f); }); };
                Application.Run(f);
            }
            return job.Result;
        }
    }
}
