namespace PxeVice
{
    using System;
    using System.Collections.Generic;
    using System.Windows.Forms;

    public sealed partial class SettingsDialog
    {
        void BuildUpdates(List<Control> l)
        {
            Toggle checkUpdates = new Toggle();
            checkUpdates.On = Updater.CheckOn;
            checkUpdates.Changed += Safe.Wrap(delegate
            {
                Updater.CheckOn = checkUpdates.On;
                if (UpdateHost.SettingChanged != null) UpdateHost.SettingChanged();
            });
            Toggle installUpdates = new Toggle();
            installUpdates.On = Updater.InstallOn;
            installUpdates.Changed += Safe.Wrap(delegate { Updater.InstallOn = installUpdates.On; });
            FlatButton bNow = SmallButton("Check now", delegate
            {
                if (Updater.CheckBlocked != null) { checkRow.Desc = Updater.CheckBlocked; Relayout(); return; }
                // The main window asks and shows the answer on the version card, and tells this row when it is there.
                if (UpdateHost.CheckNow != null) { UpdateHost.CheckNow(); return; }
                checkRow.Desc = "Asking GitHub\u2026";
                Relayout();
                Updater.CheckAsync(delegate (UpdateInfo r)
                {
                    try { BeginInvoke((MethodInvoker)delegate { checkRow.Desc = UpdateText(r); Relayout(); }); }
                    catch (Exception) { }
                });
            });
            FlatButton bNews = SmallButton("Update", delegate
            {
                UpdateInfo r = Updater.Last;
                if (r == null || !r.Newer) { checkRow.Desc = "There is no newer version to show. Press Check now."; Relayout(); return; }
                if (!UpdateHost.Choose(this, theme, r) || UpdateHost.Install == null) return;
                // The question was answered here: PxeVice asks nothing more and starts once Settings has closed.
                UpdateInfo go = r;
                if (Embedded) UpdateHost.Install(go);
                else
                {
                    FormClosed += delegate { UpdateHost.Install(go); };
                    Close();
                }
            });
            FlatButton bShow = SmallButton("Show", delegate { UpdateHost.ShowNotes(this, theme); });
            l.Add(Bind("updatecheck", new SettingRow(Glyphs3.Network, "Check for updates", null, checkUpdates)));
            l.Add(Bind("updateinstall", new SettingRow(Glyphs3.Play, "Install updates from PxeVice", null, installUpdates)));
            l.Add(Bind("whatsnew", new SettingRow(Glyphs3.History, "What's new", null, new ButtonStrip(bShow))));
            checkRow = new SettingRow(Glyphs.Info, "Version", "Version " + Cli.Version + ". " + LastCheckText(), new ButtonStrip(bNow, bNews));
            l.Add(Bind("version", checkRow));
            // The version card of the Overview says the same, and this row follows it while Settings is open.
            Action follow = delegate
            {
                try { BeginInvoke((MethodInvoker)delegate { checkRow.Desc = "Version " + Cli.Version + ". " + LastCheckText(); Relayout(); }); }
                catch (Exception) { }
            };
            UpdateHost.CardChanged += follow;
            Disposed += delegate { UpdateHost.CardChanged -= follow; };
        }
    }
}
