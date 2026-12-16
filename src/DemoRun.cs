namespace PxeVice
{
    using System;
    using System.IO;

    // A demo or screenshot run changes nothing that belongs to the real PxeVice: settings it writes stay in memory, it writes no
    // activity log, and the files it writes before a reset go to the temporary folder.
    public static class DemoRun
    {
        public static string BackupFolder
        {
            get { return Path.Combine(Path.GetTempPath(), "PxeVice-demo-resets"); }
        }

        public static void Isolate()
        {
            Prefs.Isolate();
            ActivityLog.Enabled = false;
            ResetBackup.FolderOverride = BackupFolder;
        }
    }
}
