namespace PxeVice.Tests
{
    using System;
    using System.Collections.Generic;

    // The new layout: pages, keys, folding, Back and Forward with state, the command palette ranking and the Help texts.
    public static class ShellTests
    {
        public static void Run()
        {
            Layout();
            Pages();
            Fold();
            Keys();
            States();
            History();
            Ranking();
            Palette();
            Help();
            Fit();
            SiteSwitch();
        }

        static void SiteSwitch()
        {
            SiteSwitchGate g = new SiteSwitchGate();
            T.Equal(null, g.Check(false, false), "an idle window may switch the site");
            T.Check(g.Check(true, true).Contains("reset"), "a reset blocks it and says so");
            T.Check(g.Check(false, true).Contains("reading"), "a read blocks it and says so");
            T.Equal(null, g.Request(false, false, false), "a change that can go now does not wait");
            T.Check(!g.Pending, "and leaves nothing waiting");
            bool acc;
            T.Check(g.Request(true, true, false).Contains("reset has finished"), "a change during a reset waits");
            T.Check(g.Request(false, true, true).Contains("read has finished"), "a change during a read waits");
            T.Check(g.Pending && g.AccountPending, "the account change waits as well");
            T.Check(!g.Take(true, out acc), "it is not done while busy");
            T.Check(g.Take(false, out acc) && acc, "it is done when the window is free, with the account");
            T.Check(!g.Pending && !g.AccountPending && !g.Take(false, out acc), "and only once");
            int started = g.Generation;
            T.Check(!g.IsStale(started), "a read of the current site is wanted");
            g.Next();
            T.Check(g.IsStale(started), "a read that began before the switch is dropped");
            T.Check(!g.IsStale(g.Generation), "a read that begins after it is wanted");
        }

        const int Ctrl = 0x20000, Shift = 0x10000, Alt = 0x40000;

        static void Layout()
        {
            T.Equal("classic", LayoutChoice.Resolve(null, null, null, false), "no choice is classic");
            T.Equal("new", LayoutChoice.Resolve(null, "new", null, false), "the saved choice");
            T.Equal("classic", LayoutChoice.Resolve("Classic", "new", "new", false), "a policy wins over the saved choice and --layout");
            T.Equal("new", LayoutChoice.Resolve("New", "classic", null, false), "a policy for the new layout");
            T.Equal("new", LayoutChoice.Resolve(null, "classic", "new", false), "--layout beats the saved choice");
            T.Equal("new", LayoutChoice.Resolve("classic", "classic", "new", true), "a screenshot run with --layout beats the policy");
            T.Equal("classic", LayoutChoice.Resolve("classic", "new", null, true), "a screenshot run without --layout follows the policy");
            T.Equal("classic", LayoutChoice.Resolve("blue", "green", "red", false), "text that is not known is classic");
            T.Equal("new", LayoutChoice.Resolve("  NEW ", null, null, false), "case and spaces do not matter");
            T.Check(LayoutChoice.CanSwitch(null), "no policy lets the user switch");
            T.Check(LayoutChoice.CanSwitch("junk"), "a policy that is not known lets the user switch");
            T.Check(!LayoutChoice.CanSwitch("New"), "a policy fixes the layout");
            T.Equal(null, LayoutChoice.Picked("new", "new"), "nothing to switch to");
            T.Equal("classic", LayoutChoice.Picked("new", null), "a reset goes back to classic");
            T.Equal("new", LayoutChoice.Picked("classic", "New"), "an import switches to new");
        }

        static void Pages()
        {
            T.Equal(7, ShellPages.All.Length, "seven pages");
            T.Equal(6, ShellPages.Numbered.Length, "six numbered pages");
            foreach (string id in ShellPages.All) T.Check(ShellPages.Is(id) && ShellPages.Label(id).Length > 0, "page " + id + " has a label");
            T.Check(!ShellPages.Is("watch") && !ShellPages.Is(null) && !ShellPages.Is(""), "other ids are no pages");
            T.Equal("PXE boots", ShellPages.Label(ShellPages.Boots), "label of boots");
            for (int tab = 0; tab < 5; tab++)
            {
                T.Equal(tab, ShellPages.ClassicTabOf(ShellPages.NewPageOf(tab)), "tab " + tab + " round trip");
            }
            T.Equal(-1, ShellPages.ClassicTabOf(ShellPages.Health), "Health has no tab");
            T.Equal(-1, ShellPages.ClassicTabOf(ShellPages.Settings), "Settings has no tab");
            T.Equal(-1, ShellPages.ClassicTabOf("x"), "no tab for an unknown page");
            T.Equal("overview", ShellPages.NewPageOf(-1), "a tab that is not known is the Overview");
            T.Equal("overview", ShellPages.NewPageOf(9), "a tab too far is the Overview");
            T.Equal("machines", ShellPages.Cycle("overview", 1), "next page");
            T.Equal("overview", ShellPages.Cycle("health", 1), "next wraps");
            T.Equal("health", ShellPages.Cycle("overview", -1), "previous wraps");
            T.Equal("boots", ShellPages.Cycle("flags", -1), "previous page");
            T.Equal("overview", ShellPages.Cycle("settings", 1), "next from Settings is the first");
            T.Equal("health", ShellPages.Cycle("settings", -1), "previous from Settings is the last");
        }

        static void Fold()
        {
            T.Check(ShellFold.ShouldFold(999, false, 1.0), "999 px folds");
            T.Check(!ShellFold.ShouldFold(1000, false, 1.0), "1000 px does not fold");
            T.Check(ShellFold.ShouldFold(1000, true, 1.0), "the saved choice folds a wide window");
            T.Check(ShellFold.ShouldFold(1499, false, 1.5), "1499 px at 150 % folds");
            T.Check(!ShellFold.ShouldFold(1500, false, 1.5), "1500 px at 150 % does not fold");
            T.Check(!ShellFold.ShouldFold(900, false, 1.0, true), "Ctrl+B opened it in a narrow window");
            T.Check(ShellFold.ShouldFold(900, true, 1.0, false), "a narrow window folds");
            T.Check(!ShellFold.ShouldFold(1200, false, 1.0, true), "opened narrow does not matter when wide");
            T.Check(ShellFold.IsNarrow(500, 0), "scale 0 counts as 1");
        }

        static void Keys()
        {
            T.Equal("overview", ShellKeys.PageOf(Ctrl | 0x31), "Ctrl+1");
            T.Equal("machines", ShellKeys.PageOf(Ctrl | 0x32), "Ctrl+2");
            T.Equal("activity", ShellKeys.PageOf(Ctrl | 0x35), "Ctrl+5");
            T.Equal("health", ShellKeys.PageOf(Ctrl | 0x36), "Ctrl+6");
            T.Equal(null, ShellKeys.PageOf(Ctrl | 0x37), "Ctrl+7 is no page");
            T.Equal(null, ShellKeys.PageOf(Ctrl | 0x30), "Ctrl+0 is no page");
            T.Equal(null, ShellKeys.PageOf(0x31), "1 alone is no page");
            T.Equal(null, ShellKeys.PageOf(Ctrl | Shift | 0x31), "Ctrl+Shift+1 is no page");
            T.Equal("overview", ShellKeys.PageOf(Alt | 0x24), "Alt+Home");
            T.Equal(null, ShellKeys.PageOf(Ctrl | 0x24), "Ctrl+Home is no page");
            T.Equal(1, ShellKeys.CycleOf(Ctrl | 0x09), "Ctrl+Tab");
            T.Equal(-1, ShellKeys.CycleOf(Ctrl | Shift | 0x09), "Ctrl+Shift+Tab");
            T.Equal(1, ShellKeys.CycleOf(Ctrl | 0x22), "Ctrl+PgDn");
            T.Equal(-1, ShellKeys.CycleOf(Ctrl | 0x21), "Ctrl+PgUp");
            T.Equal(0, ShellKeys.CycleOf(0x09), "Tab alone");
            T.Equal(0, ShellKeys.CycleOf(Alt | 0x09), "Alt+Tab");
            T.Equal(0, ShellKeys.CycleOf(Alt | 0x25), "Alt+Left is Back, not a cycle");
            T.Equal(0, ShellKeys.CycleOf(Ctrl | Shift | 0x22), "Ctrl+Shift+PgDn");
        }

        static void States()
        {
            string s = PlaceState.Make("sel", "AB12", "chip", "notserviced", "q", "lab");
            T.Equal("sel=AB12;chip=notserviced;q=lab", s, "state made");
            T.Equal("AB12", PlaceState.Get(s, "sel"), "get sel");
            T.Equal("lab", PlaceState.Get(s, "q"), "get the last one");
            T.Equal(null, PlaceState.Get(s, "page"), "get a part that is not there");
            T.Equal(null, PlaceState.Make("sel", null, "q", ""), "empty values leave no state");
            T.Equal(null, PlaceState.Make(), "no pairs");
            T.Equal(null, PlaceState.Make("odd"), "a key without a value");
            string semi = PlaceState.Make("q", "a;b=c", "sel", "x");
            T.Equal("q=a,b=c;sel=x", semi, "a semicolon in a value becomes a comma");
            T.Equal("a,b=c", PlaceState.Get(semi, "q"), "the equals sign stays in a value");
            T.Equal("x", PlaceState.Get(semi, "sel"), "the part after a cleaned value");
            T.Equal(null, PlaceState.Get(null, "q"), "get from nothing");
            T.Equal(null, PlaceState.Get("q=", "q"), "an empty value is nothing");
            T.Equal(null, PlaceState.Get("=x;q", "q"), "bad parts are ignored");
            T.Equal(null, PlaceState.Get("Q=1", "q"), "keys are case sensitive");
        }

        static void History()
        {
            NavHistory h = new NavHistory();
            NavEntry a = new NavEntry(1, "m1"); a.Page = "machines"; a.State = "q=one";
            h.Go(a);
            NavEntry again = new NavEntry(1, "m1"); again.Page = "machines"; again.State = "q=two";
            h.Go(again);
            T.Equal(1, h.Count, "the same place is one entry");
            T.Equal("q=two", h.Current.State, "the same place takes the newer state");
            NavEntry boots = new NavEntry(2, null); boots.Page = "boots"; boots.State = "q=x";
            h.Go(boots);
            T.Equal(2, h.Count, "another page is another entry");
            NavEntry health = new NavEntry(-1, null); health.Page = "health";
            h.Go(health);
            T.Equal(3, h.Count, "Health is an entry");
            NavEntry back = h.Back();
            T.Equal("boots", back.Page, "back to boots");
            T.Equal("q=x", back.State, "back keeps the state");
            back = h.Back();
            T.Equal("m1", back.Key, "back to the machine");
            T.Equal("q=two", back.State, "the machine page kept its state");
            T.Check(h.CanForward, "can go forward");
            NavEntry classicSame = new NavEntry(1, "m1");
            T.Check(!classicSame.Same(back), "a classic entry is not the entry of the page");
            NavEntry other = new NavEntry(1, "m2"); other.Page = "machines";
            h.Go(other);
            T.Check(!h.CanForward, "a new place cuts off what was forward");
            T.Equal(2, h.Count, "the history after a cut");
            // The old classic behaviour is the same.
            NavHistory c = new NavHistory();
            c.Go(new NavEntry(0, null));
            c.Go(new NavEntry(1, "a"));
            c.Go(new NavEntry(1, "a"));
            T.Equal(2, c.Count, "classic: the same place is one entry");
        }

        static CommandEntry E(string group, string title, string detail, string keywords)
        {
            CommandEntry e = new CommandEntry();
            e.Group = group;
            e.Title = title;
            e.Detail = detail;
            e.Keywords = keywords;
            return e;
        }

        static void Ranking()
        {
            CommandEntry refresh = E("Actions", "Refresh", "Read the site again", "reload");
            CommandEntry reset = E("Actions", "Reset the selected machines", "", "clear flags");
            CommandEntry settings = E("Pages", "Settings", "", "options");
            CommandEntry reboot = E("Machines", "PC-LAB-REBOOT", "", "");
            CommandEntry word = E("Pages", "Open the PXE health", "", "");
            CommandEntry inside = E("Pages", "Unhealthy things", "", "");
            CommandEntry keyword = E("Pages", "Other", "", "refresh page");

            T.Check(CommandSearch.Score("ref", refresh) > CommandSearch.Score("ref", keyword), "a prefix in the title beats a keyword");
            T.Check(CommandSearch.Score("health", word) > CommandSearch.Score("health", E("Pages", "Unhealthy", "", "")), "a word start beats the inside of a word");
            T.Check(CommandSearch.Score("heal", word) > 0, "a word start in the middle of the title");
            T.Check(CommandSearch.Score("ealth", word) > 0 && CommandSearch.Score("heal", word) > CommandSearch.Score("ealth", word), "inside the title is less than a word start");
            T.Check(CommandSearch.Score("reload", refresh) > 0 && CommandSearch.Score("reload", refresh) < CommandSearch.Score("refresh", refresh), "a keyword is found, but ranks lower");
            T.Check(CommandSearch.Score("rsm", reset) > 0, "initials find an entry");
            T.Check(CommandSearch.Score("rsx", reset) < 0, "initials must be in order");
            T.Equal(-1, CommandSearch.Score("reset flags zzz", reset), "every word must match");
            T.Check(CommandSearch.Score("reset flags", reset) > 0, "every word matches in the title and keywords");
            T.Check(CommandSearch.Score("flags reset", reset) > 0, "word order does not matter");
            T.Equal(0, CommandSearch.Score("  ", reset), "no words scores 0");
            T.Check(CommandSearch.Score("refresh", refresh) > CommandSearch.Score("ref", refresh), "the whole title is better");
            T.Check(CommandSearch.Score("settings", settings) > CommandSearch.Score("set", settings), "an exact title is the best");

            List<CommandEntry> all = new List<CommandEntry>(new CommandEntry[] { keyword, inside, word, refresh, reset, settings, reboot });
            List<CommandEntry> r = CommandSearch.Search("health", all, 12);
            T.Check(r.Count >= 2 && r[0] == word, "the best match is first");
            T.Check(r.Contains(inside), "a match inside the title is shown");
            r = CommandSearch.Search("re", all, 12);
            T.Check(r.Count > 0, "a short search finds things");
            T.Equal(0, CommandSearch.Search("qqqq", all, 12).Count, "nothing matches");
            r = CommandSearch.Search("re", all, 2);
            T.Equal(2, r.Count, "the result is limited");
            T.Equal(12, CommandSearch.MaxResults, "MaxResults");

            // Grouping: a group stays together, and the group of the best entry comes first.
            List<CommandEntry> mixed = new List<CommandEntry>();
            mixed.Add(E("Pages", "Lab page", "", ""));
            mixed.Add(E("Actions", "Lab action", "", ""));
            mixed.Add(E("Pages", "Lab other", "", ""));
            mixed.Add(E("Machines", "Lab", "", ""));
            r = CommandSearch.Search("lab", mixed, 12);
            T.Check(r.Count == 4, "all four are found");
            T.Equal("Machines", r[0].Group, "the exact title and its group first");
            bool together = true;
            string cur = null;
            List<string> seen = new List<string>();
            foreach (CommandEntry e in r)
            {
                if (e.Group != cur) { if (seen.Contains(e.Group)) together = false; seen.Add(e.Group); cur = e.Group; }
            }
            T.Check(together, "a group is not split");

            // A search of its own (the settings): offered even when the words are not in the entry.
            CommandEntry found = E("Settings", "Watch after a reset", "Watch and PXE boots", "");
            found.Found = 1;
            r = CommandSearch.Search("zzqq", new List<CommandEntry>(new CommandEntry[] { found }), 12);
            T.Equal(1, r.Count, "an entry another search found is shown");
            T.Equal(0, CommandSearch.Search("zzqq", new List<CommandEntry>(new CommandEntry[] { E("Settings", "Other", "", "") }), 12).Count, "without Found it is not");
            CommandEntry off = E("Actions", "Reset", "", "");
            off.Enabled = false;
            T.Equal(0, CommandSearch.Search("reset", new List<CommandEntry>(new CommandEntry[] { off }), 12).Count, "a disabled entry is not shown");
            T.Equal(0, CommandSearch.Search("x", null, 12).Count, "no entries");
            T.Equal(0, CommandSearch.Search("x", all, 0).Count, "no room");
        }

        static void Palette()
        {
            // Nothing typed: the first few of each group, in the order of the groups, and nothing from Settings or Help.
            List<CommandEntry> all = new List<CommandEntry>();
            for (int i = 0; i < 5; i++) all.Add(E("Machines", "PC-" + i, "", ""));
            for (int i = 0; i < 9; i++) all.Add(E("Actions", "Action " + i, "", ""));
            for (int i = 0; i < 6; i++) all.Add(E("Pages", "Page " + i, "", ""));
            for (int i = 0; i < 4; i++) all.Add(E("Settings", "Setting " + i, "", ""));
            for (int i = 0; i < 4; i++) all.Add(E("Help", "Help " + i, "", ""));
            List<CommandEntry> r = CommandSearch.Search("", all, 12);
            int m = 0, a = 0, p = 0, s = 0, h = 0;
            foreach (CommandEntry e in r)
            {
                if (e.Group == "Machines") m++;
                else if (e.Group == "Actions") a++;
                else if (e.Group == "Pages") p++;
                else if (e.Group == "Settings") s++;
                else if (e.Group == "Help") h++;
            }
            T.Equal(3, CommandGroups.EmptyLimit("Machines"), "EmptyLimit of machines");
            T.Equal(6, CommandGroups.EmptyLimit("Actions"), "EmptyLimit of actions");
            T.Equal(3, CommandGroups.EmptyLimit("Pages"), "EmptyLimit of pages");
            T.Equal(0, CommandGroups.EmptyLimit("Settings"), "EmptyLimit of settings");
            T.Equal(0, CommandGroups.EmptyLimit("Help"), "EmptyLimit of help");
            T.Equal(12, r.Count, "an empty search fills the palette");
            T.Equal(0, s + h, "nothing from Settings or Help before a search");
            T.Equal(6, a, "six actions");
            T.Equal(3, p, "three pages");
            T.Equal(3, m, "machines take their share, and the room left goes to more of them");
            T.Equal("Machines", r[0].Group, "machines first");
            T.Check(CommandGroups.Order("Machines") < CommandGroups.Order("Actions") && CommandGroups.Order("Actions") < CommandGroups.Order("Pages")
                && CommandGroups.Order("Pages") < CommandGroups.Order("Settings") && CommandGroups.Order("Settings") < CommandGroups.Order("Help"), "the order of the groups");
            T.Equal(5, CommandGroups.Order("x"), "an unknown group goes last");

            // More machines when there is room.
            List<CommandEntry> few = new List<CommandEntry>();
            for (int i = 0; i < 8; i++) few.Add(E("Machines", "PC-" + i, "", ""));
            T.Equal(8, CommandSearch.Search("", few, 12).Count, "machines fill the free room");
            T.Equal(5, CommandSearch.Search("", few, 5).Count, "but never more than the palette holds");
        }

        static void Help()
        {
            T.Check(HelpTexts.Shortcuts(false).Length > 8, "the classic shortcuts are listed");
            T.Check(HelpTexts.Shortcuts(true).Length > 8, "the new shortcuts are listed");
            foreach (bool n in new bool[] { false, true })
            {
                foreach (string[] row in HelpTexts.Shortcuts(n))
                    T.Check(row.Length == 2 && row[0].Trim().Length > 0 && row[1].Trim().Length > 0, "a shortcut row has a key and a text: " + row[0]);
            }
            T.Check(HasKey(HelpTexts.Shortcuts(true), "Ctrl+B"), "the new layout has Ctrl+B");
            T.Check(!HasKey(HelpTexts.Shortcuts(false), "Ctrl+B"), "the classic layout has no Ctrl+B");
            T.Check(HasKey(HelpTexts.Shortcuts(true), "Ctrl+1 to Ctrl+6") && HasKey(HelpTexts.Shortcuts(true), "Alt+Home"), "the new layout has six pages and Alt+Home");
            T.Check(HasKey(HelpTexts.Shortcuts(false), "Ctrl+1 to Ctrl+5") && !HasKey(HelpTexts.Shortcuts(false), "Alt+Home"), "the classic layout has five tabs");
            foreach (bool n in new bool[] { false, true })
            {
                foreach (string k in new string[] { "F5", "Ctrl+W", "Ctrl+R", "Ctrl+E", "Ctrl+F", "Ctrl+L", "Ctrl+,", "F1", "Esc", "Ctrl+K or Ctrl+P", "Ctrl+Shift+W" })
                    T.Check(HasKey(HelpTexts.Shortcuts(n), k), "both layouts list " + k);
                T.Check(HasKey(HelpTexts.Shortcuts(n), "Alt+Left, Alt+Right"), "Back and Forward are listed");
            }
            T.Check(HasKey(HelpTexts.Shortcuts(false), "Ctrl+Tab, Ctrl+Shift+Tab"), "tab cycling is listed");
            T.Check(HelpTexts.Blurb.Length > 50 && HelpTexts.ExitCodes.Length > 20, "the About texts");
            string[][] cli = HelpTexts.CommandLine();
            T.Check(cli.Length > 10, "the command line is listed");
            T.Check(HasKey(cli, "--layout new|classic") && HasKey(cli, "--fold") && HasKey(cli, "--watch"), "the command line lists --layout, --fold and --watch");
            T.Check(HasKey(cli, "/list") && HasKey(cli, "--demo"), "the command line lists /list and --demo");
            T.Check(HelpTexts.CommandLineText().Contains("--layout"), "the text of the command line page");
            T.Check(HasKey(Cli.Help, "--layout new|classic") && HasKey(Cli.Help, "--fold"), "Cli.Help lists --layout and --fold");
            T.Check(HasKey(cli, "--theme <name>") && HelpTexts.CommandLineText().Contains("--theme"), "--theme is on the command line page");
            string shot = "";
            foreach (string[] r in Cli.Help) if (r[0] == "--shot <file>") shot = r[1];
            T.Check(shot.Contains("--layout new") && shot.Contains("--tab"), "--page for the lists says it needs --layout new, and --tab is the classic way");
        }

        static bool HasKey(string[][] rows, string key)
        {
            foreach (string[] r in rows) if (r[0] == key) return true;
            return false;
        }

        static void Fit()
        {
            T.Equal(TopBarFit.Full, TopBarFit.Mode(1400, 1f), "top bar at 1400");
            T.Equal(TopBarFit.Full, TopBarFit.Mode(1000, 1f), "top bar at 1000");
            T.Equal(TopBarFit.Compact, TopBarFit.Mode(999, 1f), "top bar at 999");
            T.Equal(TopBarFit.Compact, TopBarFit.Mode(760, 1f), "top bar at 760");
            T.Equal(TopBarFit.Tight, TopBarFit.Mode(759, 1f), "top bar at 759");
            T.Equal(TopBarFit.Compact, TopBarFit.Mode(1400, 1.5f), "top bar at 1400 and 150 %");
            T.Equal(TopBarFit.Full, TopBarFit.Mode(1500, 1.5f), "top bar at 1500 and 150 %");
            T.Equal(TopBarFit.Full, TopBarFit.Mode(1000, 0f), "scale 0 counts as 1");

            int row;
            bool collapsed;
            SidebarFit.Fit(900, 1f, out row, out collapsed);
            T.Check(row == 44 && !collapsed, "a tall window has full rows");
            SidebarFit.Fit(560, 1f, out row, out collapsed);
            T.Check(row == 36 && !collapsed, "a lower window has smaller rows");
            SidebarFit.Fit(420, 1f, out row, out collapsed);
            T.Check(collapsed, "a low window folds the tools");
            T.Check(SidebarFit.Need(44, 6, 3, 1f) > SidebarFit.Need(36, 6, 3, 1f), "bigger rows need more room");
            T.Check(SidebarFit.Need(44, 6, 3, 1f) > SidebarFit.Need(44, 6, 1, 1f), "folded tools need less room");
            SidebarFit.Fit(900, 0f, out row, out collapsed);
            T.Check(row == 44, "scale 0 counts as 1");
        }
    }
}
