namespace PxeVice
{
    using System;
    using System.Windows.Forms;

    // What a page of the new layout gives the window. The pages that show a list reuse the controls of the classic layout,
    // so View is a control of the window, not a panel of the page.
    public interface IShellPage
    {
        string Id { get; }
        string Title { get; }
        // The control that fills the window while the page is shown.
        Control View { get; }
        // A strip above the page, or null. Only shown while the page is.
        Control Head { get; }
        // True when the range "PXE boots from the last" of the top bar applies to the page.
        bool UsesRange { get; }

        // The page is shown. state is what SaveState gave when the user left it, or null.
        void Activate(ShellContext ctx, string state);
        void Deactivate();
        // What the page keeps for Back and Forward (PlaceState), or null.
        string SaveState();
        // A key before the window handles it. True when the page used it.
        bool HandleKey(Keys keyData);
        // Ctrl+F. True when the page has a search of its own.
        bool FocusSearch();
        // Puts the focus on the first thing of the page.
        void FocusFirst();
        // Reads what the page shows again, such as Health. The window reads the site itself.
        void RefreshPage();
        // A screenshot run: select what was asked for.
        void Shot(ShotRequest r);
        void ApplyTheme(Theme t);

        event EventHandler StateChanged;
    }

    // Defaults for a page: everything does nothing.
    public abstract class ShellPage : IShellPage
    {
        protected ShellContext Ctx;
        protected Theme Theme;

        public abstract string Id { get; }
        public abstract string Title { get; }
        public abstract Control View { get; }
        public virtual Control Head { get { return null; } }
        public virtual bool UsesRange { get { return false; } }

        public virtual void Activate(ShellContext ctx, string state) { Ctx = ctx; }
        public virtual void Deactivate() { }
        public virtual string SaveState() { return null; }
        public virtual bool HandleKey(Keys keyData) { return false; }
        public virtual bool FocusSearch() { return false; }
        public virtual void FocusFirst() { }
        public virtual void RefreshPage() { }
        public virtual void Shot(ShotRequest r) { }
        public virtual void ApplyTheme(Theme t) { Theme = t; }

        public event EventHandler StateChanged;

        protected void RaiseStateChanged()
        {
            EventHandler h = StateChanged;
            if (h != null) h(this, EventArgs.Empty);
        }
    }

    // What a screenshot run asks of a page: --select, --tab and --offline.
    public sealed class ShotRequest
    {
        public string Select;
        public int Tab = -1;
        public bool Offline;
    }

    // What the window gives every page.
    public sealed class ShellContext
    {
        public Func<Theme> Theme;
        // Shows another page: the id and its state.
        public Action<string, string> Go;
        public Action<string> Status;
        // A demo or a screenshot run: nothing is read from a site.
        public Func<bool> IsDemo;
        // What was read last, or null before the first read.
        public Func<SiteData> Data;
        // The site to read from, or null.
        public Func<ISite> Site;
        // The window's own thread: runs the action there.
        public Action<Action> OnUi;
    }
}
