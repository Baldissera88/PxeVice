namespace PxeVice
{
    using System;
    using System.Collections.Generic;
    using System.Windows.Forms;

    // The Appearance subject: the layout of the main window and the sidebar.
    public sealed partial class SettingsDialog
    {
        partial void AppearanceReady(ref bool ready)
        {
            ready = true;
        }

        partial void BuildAppearance(List<Control> l)
        {
            string policy = LayoutChoice.FromPolicy();
            string shown = LayoutChoice.Resolve(policy, LayoutPicked ?? LayoutNow ?? Prefs.Get(LayoutChoice.PrefKey, null), null, false);
            bool locked = !LayoutChoice.CanSwitch(policy);

            Segmented layout = new Segmented(new string[] { "Classic", "New" });
            layout.AccessibleName = "Layout";
            layout.Selected = shown == LayoutChoice.New ? 1 : 0;
            layout.Enabled = !locked;
            layout.Changed += Safe.Wrap(delegate
            {
                string pick = layout.Selected == 1 ? LayoutChoice.New : LayoutChoice.Classic;
                Prefs.Set(LayoutChoice.PrefKey, pick);
                LayoutPicked = pick;
                if (LayoutChanged != null) LayoutChanged(this, EventArgs.Empty);
            });
            l.Add(Bind("layout", new SettingRow(Glyphs.Theme, "Layout", null, layout)));

            Toggle fold = new Toggle();
            fold.On = Prefs.GetBool("SidebarFolded", false);
            fold.Changed += Safe.Wrap(delegate
            {
                Prefs.SetBool("SidebarFolded", fold.On);
                if (SidebarChanged != null) SidebarChanged(this, EventArgs.Empty);
            });
            l.Add(Bind("sidebar", new SettingRow(Glyphs.Theme, "Fold the sidebar", null, fold)));
        }
    }
}
