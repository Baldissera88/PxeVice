namespace PxeVice
{
    using System;
    using System.Collections.Generic;
    using System.Windows.Forms;

    // The scrolling column of the Health page.
    public sealed class HealthView : ColumnView
    {
        public void ShowMessage(string title, string text, bool problem)
        {
            Clear();
            SettingRow r = new SettingRow(problem ? Glyphs3.Warning : Glyphs3.Network, title, text, null);
            if (problem) r.Danger = true;
            Add(r);
            Relayout();
        }

        public void ShowCards(List<Control> cards)
        {
            Clear();
            foreach (Control c in cards) Add(c);
            Relayout();
        }

        public FlatButton Button(string text, Action click)
        {
            return Small(text, click);
        }
    }

    // The PXE health of the site as a page. It reads on the first visit and on Refresh, and keeps the result until then.
    public sealed class V3HealthPage : ShellPage
    {
        readonly HealthView view = new HealthView();
        readonly Action<Action<List<HealthItem>, string>> run;
        List<HealthItem> items;
        string error;
        bool running;
        int generation;

        public V3HealthPage(Action<Action<List<HealthItem>, string>> run)
        {
            this.run = run;
            view.AccessibleName = "PXE health";
        }

        public override string Id { get { return ShellPages.Health; } }
        public override string Title { get { return "Health"; } }
        public override Control View { get { return view; } }

        public override void Activate(ShellContext ctx, string state)
        {
            base.Activate(ctx, state);
            if (items == null && !running) Check();
            else if (!running) Show();
        }

        public override void RefreshPage()
        {
            if (!running) Check();
        }

        // The site changed: what was read is not about this site.
        public void Forget()
        {
            items = null;
            error = null;
            generation++;
            running = false;
        }

        void Check()
        {
            running = true;
            int mine = ++generation;
            view.ShowMessage("Checking the PXE setup of the site…", "Points, services, unknown computer support, the deployment to All Unknown Computers and the boot image.", false);
            UsageCounter.Add("health");
            if (Ctx != null && Ctx.Status != null) Ctx.Status("Checking the PXE setup of the site…");
            run(delegate (List<HealthItem> result, string err)
            {
                if (mine != generation) return;
                running = false;
                items = result;
                error = err;
                Show();
                if (Ctx != null && Ctx.Status != null)
                    Ctx.Status(err != null ? "The PXE health could not be checked: " + err : Health.Problems(result) == 0 ? "No problem found for the site as a whole." : Health.Problems(result) + " problem(s) found for the site as a whole.");
            });
        }

        void Show()
        {
            if (error != null)
            {
                view.ShowMessage("The PXE health could not be checked", error, true);
                return;
            }
            if (items == null) return;
            List<HealthItem> list = items;
            FlatButton copy = view.Button("Copy as text", delegate { try { Clipboard.SetText(Health.AsText(list)); } catch (Exception) { } });
            FlatButton again = view.Button("Check again", delegate { RefreshPage(); });
            view.ShowCards(HealthCards.Make(list, copy, again));
        }

        public override void FocusFirst()
        {
            view.Focus();
        }

        public override void ApplyTheme(Theme t)
        {
            base.ApplyTheme(t);
            view.ApplyTheme(t);
        }
    }
}
