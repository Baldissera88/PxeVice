namespace PxeVice
{
    using System;
    using System.Collections.Generic;

    // The pages of the new layout, in the order of the sidebar. Overview to Activity are the five tabs of the classic layout.
    public static class ShellPages
    {
        public const string Overview = "overview", Machines = "machines", Boots = "boots", Flags = "flags", Activity = "activity",
            Health = "health", Settings = "settings";
        public static readonly string[] All = { Overview, Machines, Boots, Flags, Activity, Health, Settings };
        // The pages of Ctrl+1 to Ctrl+6 and of Ctrl+Tab.
        public static readonly string[] Numbered = { Overview, Machines, Boots, Flags, Activity, Health };

        public static bool Is(string id)
        {
            return id != null && Array.IndexOf(All, id) >= 0;
        }

        public static string Label(string id)
        {
            switch (id)
            {
                case Overview: return "Overview";
                case Machines: return "Machines";
                case Boots: return "PXE boots";
                case Flags: return "PXE flags";
                case Activity: return "Activity";
                case Health: return "Health";
                case Settings: return "Settings";
                default: return id ?? "";
            }
        }

        // The tab of the classic layout that shows the same list, or -1 for Health and Settings, which have no tab.
        public static int ClassicTabOf(string id)
        {
            switch (id)
            {
                case Overview: return 0;
                case Machines: return 1;
                case Boots: return 2;
                case Flags: return 3;
                case Activity: return 4;
                default: return -1;
            }
        }

        // The page that shows what a tab of the classic layout shows. A tab that is not known gives Overview.
        public static string NewPageOf(int tab)
        {
            return tab >= 0 && tab < 5 ? All[tab] : Overview;
        }

        // The page after (dir 1) or before (dir -1) the current one in Ctrl+Tab order, wrapping round. Settings and
        // pages that are not known go to the first or the last.
        public static string Cycle(string current, int dir)
        {
            int i = Array.IndexOf(Numbered, current);
            if (i < 0) return dir > 0 ? Numbered[0] : Numbered[Numbered.Length - 1];
            return Numbered[KeyNav.Step(Numbered.Length, i, dir > 0 ? NavKey.Next : NavKey.Previous, true)];
        }
    }

    // Which layout PxeVice shows: the classic one, or the new one with a sidebar.
    public static class LayoutChoice
    {
        public const string Classic = "classic", New = "new";
        public const string PrefKey = "Layout";
        public const string PolicyValue = "Layout";

        // The layout the policy sets: "classic", "new", or null when it is not set or not known.
        public static string FromPolicy()
        {
            return FromPolicy(PxePolicy.ReadText);
        }

        public static string FromPolicy(Func<string, string> read)
        {
            if (read == null) return null;
            try { return Norm(read(PolicyValue)); }
            catch (Exception) { return null; }
        }

        static string Norm(string s)
        {
            if (s == null) return null;
            s = s.Trim();
            if (string.Equals(s, Classic, StringComparison.OrdinalIgnoreCase)) return Classic;
            if (string.Equals(s, New, StringComparison.OrdinalIgnoreCase)) return New;
            return null;
        }

        // A screenshot run with --layout wins; then the policy; then --layout for this run; then the saved choice; else classic.
        public static string Resolve(string policy, string pref, string cli, bool shot)
        {
            string c = Norm(cli);
            if (shot && c != null) return c;
            string p = Norm(policy);
            if (p != null) return p;
            if (c != null) return c;
            return Norm(pref) ?? Classic;
        }

        // The layout to switch to after the saved choice changed (an import or a reset), or null when the window already
        // shows it. now: the layout shown; saved: the new saved value (null or not known is classic).
        public static string Picked(string now, string saved)
        {
            string want = Norm(saved) ?? Classic;
            return want == (Norm(now) ?? Classic) ? null : want;
        }

        // False when the policy decides the layout.
        public static bool CanSwitch(string policy)
        {
            return Norm(policy) == null;
        }
    }

    // The state a page keeps for Back and Forward: "key=value;key=value". A semicolon in a value becomes a comma.
    public static class PlaceState
    {
        public static string Get(string state, string key)
        {
            if (string.IsNullOrEmpty(state) || key == null) return null;
            foreach (string part in state.Split(';'))
            {
                int eq = part.IndexOf('=');
                if (eq > 0 && string.Equals(part.Substring(0, eq), key, StringComparison.Ordinal))
                {
                    string v = part.Substring(eq + 1);
                    return v.Length == 0 ? null : v;
                }
            }
            return null;
        }

        // Pairs of key and value. A pair without a value is left out. Nothing left gives null.
        public static string Make(params string[] keyValues)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int i = 0; keyValues != null && i + 1 < keyValues.Length; i += 2)
            {
                if (string.IsNullOrEmpty(keyValues[i + 1])) continue;
                if (sb.Length > 0) sb.Append(';');
                sb.Append(keyValues[i]).Append('=').Append(keyValues[i + 1].Replace(';', ','));
            }
            return sb.Length == 0 ? null : sb.ToString();
        }
    }

    // When the sidebar folds to icons: below a window width of 1000 px (at 100 % scale), or when the saved choice says so.
    public static class ShellFold
    {
        public const int AutoBelow = 1000;

        public static bool ShouldFold(int clientWidth, bool saved, double scale)
        {
            return ShouldFold(clientWidth, saved, scale, false);
        }

        // openedNarrow: Ctrl+B opened the sidebar in a narrow window, for this session.
        public static bool ShouldFold(int clientWidth, bool saved, double scale, bool openedNarrow)
        {
            if (IsNarrow(clientWidth, scale)) return !openedNarrow;
            return saved;
        }

        public static bool IsNarrow(int clientWidth, double scale)
        {
            if (scale <= 0) scale = 1;
            return clientWidth < AutoBelow * scale;
        }
    }

    // How the sidebar fits the height of the window.
    public static class SidebarFit
    {
        // Rows: 6 pages and the label of the tools, 3 tools, 3 at the bottom, the brand on top. Too low: smaller rows, and
        // at last the tools fold into one row.
        public static void Fit(int height, float scale, out int rowH, out bool toolsCollapsed)
        {
            if (scale <= 0) scale = 1;
            toolsCollapsed = false;
            rowH = (int)Math.Round(44 * scale);
            if (Need(rowH, 6, 3, scale) <= height) return;
            rowH = (int)Math.Round(36 * scale);
            if (Need(rowH, 6, 3, scale) <= height) return;
            toolsCollapsed = true;
            if (Need(rowH, 6, 1, scale) <= height) return;
            rowH = (int)Math.Round(30 * scale);
        }

        // The height of the rows, the brand and the gaps.
        public static int Need(int rowH, int pages, int tools, float scale)
        {
            int label = tools > 1 ? (int)Math.Round(26 * scale) : 0;
            return (int)Math.Round((14 + 28 + 14) * scale) + pages * rowH + label + tools * rowH + 3 * rowH + (int)Math.Round(10 * scale);
        }
    }

    // How much of the top bar shows at a width: Full has labels and the time range, Compact has icons, Tight keeps the
    // search and the main buttons.
    public static class TopBarFit
    {
        public const int Full = 0, Compact = 1, Tight = 2;

        public static int Mode(int width, float scale)
        {
            if (scale <= 0) scale = 1;
            if (width >= 1000 * scale) return Full;
            if (width >= 760 * scale) return Compact;
            return Tight;
        }
    }

    // The keys of the new layout. System.Windows.Forms.Keys values, so the tests need no Windows Forms.
    public static class ShellKeys
    {
        const int Control = 0x20000, Shift = 0x10000, Alt = 0x40000, Home = 0x24, Tab = 0x09, PageUp = 0x21, PageDown = 0x22;

        // The page of Ctrl+1 to Ctrl+6 and of Alt+Home, or null.
        public static string PageOf(int keyData)
        {
            int mods = keyData & ~0xFFFF;
            int code = keyData & 0xFFFF;
            if (mods == Alt && code == Home) return ShellPages.Overview;
            if (mods == Control && code >= 0x31 && code <= 0x36) return ShellPages.Numbered[code - 0x31];
            return null;
        }

        // 1 for Ctrl+Tab and Ctrl+PgDn (the next page or tab), -1 for Ctrl+Shift+Tab and Ctrl+PgUp, 0 for any other key.
        public static int CycleOf(int keyData)
        {
            int mods = keyData & ~0xFFFF;
            int code = keyData & 0xFFFF;
            if (mods == Control && (code == Tab || code == PageDown)) return 1;
            if (mods == (Control | Shift) && code == Tab) return -1;
            if (mods == Control && code == PageUp) return -1;
            return 0;
        }
    }
}
