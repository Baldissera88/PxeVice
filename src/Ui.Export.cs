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
        // ---------- export ----------

        void ExportMenu()
        {
            ContextMenuStrip m = Menus.New(theme);
            Menus.Add(m, "Report of the selected machines for the ticket (HTML)…   Ctrl+E", delegate { ExportReport(); }).Enabled = machines.SelectedItems.Count > 0;
            Menus.Add(m, "Report of every machine on the list (HTML)…", delegate { ExportReport(machines.Rows); }).Enabled = machines.Rows.Count > 0;
            Menus.Add(m, "Copy the check of the selected machine as text", delegate { CopyCheck(); }).Enabled = machines.SelectedItems.Count == 1;
            Menus.Separator(m);
            Menus.Add(m, "Machines on the list as CSV…", delegate { ExportMachines(); }).Enabled = machines.Rows.Count > 0;
            Menus.Add(m, "PXE boots as CSV…", delegate { ExportRequests(); }).Enabled = data != null && data.Requests.Count > 0;
            m.Show(bExport, new Point(0, bExport.Height));
        }

        void ExportMachines()
        {
            if (machines.Rows.Count == 0) return;
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Filter = "CSV|*.csv";
                d.FileName = "PxeVice machines " + DateTime.Now.ToString("yyyy-MM-dd HHmm", Inv) + ".csv";
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    File.WriteAllText(d.FileName, Report.MachinesCsv(machines.Rows, DateTime.UtcNow), new UTF8Encoding(true));
                    UsageCounter.Add("export_csv");
                    Status("Saved " + d.FileName);
                }
                catch (Exception ex) { Status("Not saved: " + ex.Message); }
            }
        }

        void ExportRequests()
        {
            if (data == null) return;
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Filter = "CSV|*.csv";
                d.FileName = "PxeVice PXE boots " + DateTime.Now.ToString("yyyy-MM-dd HHmm", Inv) + ".csv";
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    File.WriteAllText(d.FileName, Report.RequestsCsv(requests.Rows, data.DeploymentNames), new UTF8Encoding(true));
                    UsageCounter.Add("export_csv");
                    Status("Saved " + d.FileName);
                }
                catch (Exception ex) { Status("Not saved: " + ex.Message); }
            }
        }
    }
}
