namespace PxeVice
{
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using System.Threading;
    using System.Windows.Forms;

    // The cards of a PXE health result, for the window and for the page of the new layout.
    public static class HealthCards
    {
        // again: a button for the card at the top ("Check again"), or null. copy: the button of the last card.
        public static List<Control> Make(List<HealthItem> items, FlatButton copy, FlatButton again)
        {
            List<Control> l = new List<Control>();
            int problems = Health.Problems(items);
            HealthState worst = Health.Worst(items);
            SettingRow head = new SettingRow(worst == HealthState.Problem ? Glyphs3.Warning : worst == HealthState.Ok ? Glyphs3.Accept : Glyphs.Info,
                worst == HealthState.Problem ? problems + (problems == 1 ? " thing stops PXE for every machine" : " things stop PXE for every machine") : worst == HealthState.Ok ? "Everything PxeVice can see is in place" : "Nothing is wrong, but some things are not known",
                worst == HealthState.Problem ? "Fix these first. A single machine cannot PXE boot while they are wrong." : worst == HealthState.Ok ? "These are the site-wide conditions for a PXE boot. A single machine can still be held back by a flag or a record, which Check shows." : "Items marked not known could not be read with this account. They are not counted as problems.", again == null ? null : new ButtonStrip(again));
            if (worst == HealthState.Problem) { head.Danger = true; head.RiskTag = "Problem"; }
            l.Add(head);
            l.Add(new SectionTitle("Checks"));
            foreach (HealthItem h in items)
            {
                string glyph = h.State == HealthState.Ok ? Glyphs3.Accept : h.State == HealthState.Problem ? Glyphs3.Warning : Glyphs.Info;
                SettingRow r = new SettingRow(glyph, h.Title, h.Detail + (h.State != HealthState.Ok && h.ToDo != null ? " " + h.ToDo : ""), null);
                if (h.State == HealthState.Problem) { r.Danger = true; r.RiskTag = "Problem"; }
                l.Add(r);
            }
            l.Add(new SettingRow(Glyphs.Copy, "Copy the result", "As plain text, for a ticket or a message.", new ButtonStrip(copy)));
            return l;
        }
    }

    // The PXE health of the site: what has to be in place for any machine to PXE boot.
    public sealed class HealthDialog : PageForm
    {
        public HealthDialog(Theme t, List<HealthItem> items) : base("PXE health", t)
        {
            Size = new Size(Dpi.S(760), Dpi.S(700));
            FlatButton copy = SmallButton("Copy as text", delegate { try { Clipboard.SetText(Health.AsText(items)); } catch (Exception) { } });
            foreach (Control c in HealthCards.Make(items, copy, null)) Add(c);
        }
    }

    public sealed partial class MainForm
    {
        void OpenHealth()
        {
            if (newLayout) { ShowShellPage(ShellPages.Health, null, true); return; }
            if (site == null || busy) return;
            UsageCounter.Add("health");
            ISite s = site;
            busy = true;
            Cursor = Cursors.AppStarting;
            Status("Checking the PXE setup of the site…");
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<HealthItem> items = null;
                Exception err = null;
                try { items = Health.Run(s, new CheckCache(), DateTime.UtcNow); }
                catch (Exception ex) { err = ex; }
                try
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        busy = false;
                        Cursor = Cursors.Default;
                        AfterRead();
                        if (err != null) { Status("The PXE health could not be checked: " + err.Message); return; }
                        Status(Health.Problems(items) == 0 ? "No problem found for the site as a whole." : Health.Problems(items) + " problem(s) found for the site as a whole.");
                        using (HealthDialog d = new HealthDialog(theme, items)) d.ShowDialog(this);
                    });
                }
                catch (Exception) { }
            });
        }
    }
}
