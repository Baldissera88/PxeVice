namespace PxeVice
{
    using System;
    using System.Windows.Forms;

    // A page of the new layout that shows a list of the classic layout: the Overview, Machines, PXE boots, PXE flags and
    // Activity. The control is the same one the classic tab shows, so nothing is read or built again.
    public sealed class V3ViewPage : ShellPage
    {
        readonly string id;
        readonly Control view, head;
        readonly bool range;
        readonly Func<string> save;
        readonly Action focus;

        public V3ViewPage(string id, Control view, Control head, bool usesRange, Func<string> save, Action focus)
        {
            this.id = id;
            this.view = view;
            this.head = head;
            range = usesRange;
            this.save = save;
            this.focus = focus;
        }

        public override string Id { get { return id; } }
        public override string Title { get { return ShellPages.Label(id); } }
        public override Control View { get { return view; } }
        public override Control Head { get { return head; } }
        public override bool UsesRange { get { return range; } }

        public override string SaveState()
        {
            return save != null ? save() : null;
        }

        public override void FocusFirst()
        {
            try { if (focus != null) focus(); }
            catch (Exception) { }
        }
    }
}
