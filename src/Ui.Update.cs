namespace PxeVice
{
    using System;
    using System.Drawing;
    using System.Windows.Forms;

    // Asks before an update is downloaded: the version you have and the new one, what Install does, the notes, and the buttons.
    // Install ends it with DialogResult.Yes, Release page with DialogResult.No, Not now with Cancel.
    public sealed class UpdateDialog : PageForm
    {
        public UpdateDialog(Theme t, UpdateInfo r) : base("PxeVice " + r.Latest + " is available", t)
        {
            Size = new Size(Dpi.S(720), Dpi.S(640));
            bool installed = Updater.IsInstalled(Program.Location);
            string why = Updater.WhyNotInstall(r, installed);
            Add(new SectionTitle("PxeVice " + r.Latest + " is available"));
            SettingRow row = new SettingRow(Glyphs.Info, "You have " + Cli.Version, why == null ? InstallLine(installed) : why + " You can download the new version from the release page.", null);
            row.Value = "New: " + r.Latest;
            Add(row);
            string date;
            string notes = ReleaseNotes.Tidy(r.Notes, out date);
            Add(new SectionTitle("What's new in " + r.Latest));
            Add(new NotesCard(notes, date));

            bClose.Text = "Not now";
            bClose.AutoWidth();
            bClose.Width = Math.Max(bClose.Width, Dpi.S(96));
            bClose.Primary = false;
            bClose.ApplyTheme(t);
            // Docked from the right, and the control added last is docked first: Install is at the right edge, as the main button
            // of the other windows is, then Release page, then Not now.
            FlatButton bPage = FooterButton("Release page", false, DialogResult.No);
            FlatButton bInstall = why == null ? FooterButton("Install", true, DialogResult.Yes) : null;
            footer.Controls.Remove(bClose);
            footer.Controls.Add(bClose);
            footer.Controls.Add(Gap());
            footer.Controls.Add(bPage);
            if (bInstall != null)
            {
                footer.Controls.Add(Gap());
                footer.Controls.Add(bInstall);
            }
        }

        // What Install does, in one short line.
        public static string InstallLine(bool msi)
        {
            return msi
                ? "Install downloads PxeVice.msi, checks it against the release's checksums and installs it. PxeVice closes and opens again. Windows asks for administrator rights."
                : "Install downloads PxeVice.exe, checks it against the release's checksums and replaces this copy. PxeVice closes and opens again.";
        }

        FlatButton FooterButton(string text, bool primary, DialogResult result)
        {
            FlatButton b = new FlatButton(text, null);
            b.Primary = primary;
            b.AutoWidth();
            b.Width = Math.Max(b.Width, Dpi.S(primary ? 110 : 96));
            b.Dock = DockStyle.Right;
            b.ApplyTheme(theme);
            b.Click += Safe.Wrap(delegate { DialogResult = result; Close(); });
            return b;
        }

        static Panel Gap()
        {
            Panel gap = new Panel();
            gap.Dock = DockStyle.Right;
            gap.Width = Dpi.S(8);
            return gap;
        }
    }
}
