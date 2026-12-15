namespace PxeVice
{
    using System;
    using System.Collections.Generic;

    // The groups of the command palette, in the order they are shown when nothing is typed.
    public static class CommandGroups
    {
        public const string Pages = "Pages", Machines = "Machines", Actions = "Actions", Settings = "Settings", Help = "Help";

        public static int Order(string group)
        {
            switch (group)
            {
                case Machines: return 0;
                case Actions: return 1;
                case Pages: return 2;
                case Settings: return 3;
                case Help: return 4;
                default: return 5;
            }
        }

        // How many of a group show before anything is typed. Settings and Help only show for a search.
        public static int EmptyLimit(string group)
        {
            switch (group)
            {
                case Machines: return 3;
                case Actions: return 6;
                case Pages: return 3;
                default: return 0;
            }
        }
    }

    // One line of the command palette: a page, a machine, an action, a setting or a help item.
    public sealed class CommandEntry
    {
        public string Group = "", Title = "", Detail = "", Keywords = "", Hint = "";
        // The heading of the group when it is not just the name of the group, such as "Actions on CONTOSO-LT0417".
        public string GroupLabel;
        // An icon of the icon font, or null.
        public string Glyph;
        // More than 0: a search of its own already found the entry (the settings), best first as 1, 2, 3...
        public int Found;
        public bool Enabled = true;
        // What the entry does.
        public Action Run;
        public object Tag;
    }
}
