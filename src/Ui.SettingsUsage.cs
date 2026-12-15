namespace PxeVice
{
    using System;
    using System.Collections.Generic;
    using System.Windows.Forms;

    // The rows of Settings that belong to the operations part: usage data, and the Watch window.
    public sealed partial class SettingsDialog
    {
        static readonly int[] OpsRowChoices = { 3, 5, 8, 12, 20 };

        partial void BuildUsageRows(List<Control> l)
        {
            UsageData u = Telemetry.Data;
            Toggle on = new Toggle();
            on.On = u.IsOn;
            bool locked = u.PolicyOff;
            if (locked) on.Enabled = false;
            on.Changed += Safe.Wrap(delegate { Telemetry.SetOn(on.On); });
            SettingRow row = new SettingRow(Glyphs.Shield, "Usage data", locked ? UsageText.Locked : UsageText.Setting, on);
            row.More = UsageText.SettingMore;
            l.Add(Bind("usagedata", row));
            FlatButton show = SmallButton("Show", delegate
            {
                using (UsageForm f = new UsageForm(theme, Telemetry.Data, Telemetry.ShotDemo ? UsageData.SampleId : null)) f.ShowDialog(this);
            });
            l.Add(Bind("usagesent", new SettingRow(Glyphs.Info, "What is sent", null, new ButtonStrip(show))));
        }

        partial void BuildWatchWindowRows(List<Control> l)
        {
            l.Add(Bind("watchnotify", new SettingRow(Glyphs3.Warning, "Tell me about PXE boots that were not serviced", null, PrefToggle("WatchNotify", true))));
            l.Add(Bind("watchnotifyserved", new SettingRow(Glyphs3.Accept, "Tell me about PXE boots that were served too", null, PrefToggle("WatchNotifyServed", false))));
            l.Add(Bind("watchsound", new SettingRow(Glyphs.Watch, "Play a sound with a notification", null, PrefToggle("WatchSound", false))));
            l.Add(Bind("watchtray", new SettingRow(Glyphs3.Network, "Keep watching from the tray", null, PrefToggle("WatchTray", false))));
            string[] names = new string[OpsRowChoices.Length];
            for (int i = 0; i < names.Length; i++) names[i] = OpsRowChoices[i].ToString(System.Globalization.CultureInfo.InvariantCulture);
            Segmented rows = new Segmented(names);
            rows.Selected = NearestChoice(Prefs.GetInt("WatchRows", WatchOptions.DefaultRows, WatchOptions.MinRows, WatchOptions.MaxRows));
            rows.Changed += Safe.Wrap(delegate { Prefs.Set("WatchRows", names[rows.Selected]); });
            l.Add(Bind("watchrows", new SettingRow(Glyphs3.History, "Rows in the Watch window", null, rows)));
        }

        Toggle PrefToggle(string pref, bool fallback)
        {
            Toggle t = new Toggle();
            t.On = Prefs.GetBool(pref, fallback);
            t.Changed += Safe.Wrap(delegate { Prefs.SetBool(pref, t.On); });
            return t;
        }

        static int NearestChoice(int rows)
        {
            int best = 0;
            for (int i = 1; i < OpsRowChoices.Length; i++)
                if (Math.Abs(OpsRowChoices[i] - rows) < Math.Abs(OpsRowChoices[best] - rows)) best = i;
            return best;
        }
    }
}
