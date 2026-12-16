namespace PxeVice
{
    using System;
    using System.Collections.Generic;

    // Where settings are kept, so tests can use memory instead of HKCU\Software\PxeVice.
    public interface ISettingStore
    {
        string Get(string name);
        // A null value removes the setting, so its default applies again.
        void Set(string name, string value);
    }

    public sealed class MemorySettingStore : ISettingStore
    {
        public readonly Dictionary<string, string> Values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public string Get(string name)
        {
            string v;
            return Values.TryGetValue(name, out v) ? v : null;
        }

        public void Set(string name, string value)
        {
            if (value == null) Values.Remove(name);
            else Values[name] = value;
        }
    }

    // When a change of a setting takes effect.
    public enum SettingApply
    {
        // At once, or the next time it is used.
        Now,
        // When Settings is closed.
        WhenClosed,
        // The next time PxeVice starts.
        NextStart,
        // At the next read of the site.
        NextRead
    }

    // One subject of the Settings window.
    public sealed class SettingPage
    {
        public string Id, Title, Summary;
    }

    // One setting as Settings shows and finds it.
    public sealed class SettingDef
    {
        public string Id, Page, Title, Summary, More, Keywords;
        // The title of the row when another part of PxeVice makes the row, such as Your storage or Updates.
        public string Row;
        // When a change takes effect.
        public SettingApply Apply = SettingApply.Now;
        // The values under HKCU\Software\PxeVice and what each is when nothing is saved. Only settings with
        // defaults get the changed mark and are reset. Customers, sign-ins and Your storage have none.
        public string[] Keys = new string[0];
        public string[] Defaults = new string[0];

        public bool Resettable
        {
            get { return Keys.Length > 0 && Defaults.Length == Keys.Length; }
        }

        public bool Changed(ISettingStore s)
        {
            if (!Resettable || s == null) return false;
            for (int i = 0; i < Keys.Length; i++)
            {
                if (!Same(s.Get(Keys[i]), Defaults[i])) return true;
            }
            return false;
        }

        // Removes the saved values, so the defaults apply again.
        public int Reset(ISettingStore s)
        {
            if (!Resettable || s == null) return 0;
            int n = 0;
            foreach (string k in Keys)
            {
                if (s.Get(k) == null) continue;
                s.Set(k, null);
                n++;
            }
            return n;
        }

        // Nothing saved is the default. Yes and no are kept as 1 and 0, and some older values as true and false.
        static bool Same(string value, string fallback)
        {
            if (value == null) return true;
            string v = value.Trim();
            if (fallback == "1" || fallback == "0")
            {
                bool on = v == "1" || string.Equals(v, "true", StringComparison.OrdinalIgnoreCase);
                bool off = v == "0" || string.Equals(v, "false", StringComparison.OrdinalIgnoreCase);
                if (on || off) return on == (fallback == "1");
            }
            return string.Equals(v, fallback, StringComparison.OrdinalIgnoreCase);
        }
    }

    // The value of a setting in words, as the changed list and the import show it.
    public static class SettingValues
    {
        // A saved value, or the default when nothing is saved.
        public static string Text(string key, string value, string fallback)
        {
            string v = value ?? fallback;
            if (v == null) return key == "UsageData" ? "Not asked" : "";
            string t = v.Trim();
            int n;
            bool num = int.TryParse(t, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out n);
            switch (key)
            {
                case "Theme":
                    return t.Length == 0 ? Palettes.Default : t;
                case LayoutChoice.PrefKey:
                    return string.Equals(t, LayoutChoice.New, StringComparison.OrdinalIgnoreCase) ? "New" : "Classic";
                case "WatchSeconds":
                    return num ? n + " s" : t;
                case "RequestHours":
                    if (!num) return t;
                    if (n <= 24 || n % 24 != 0) return n + " h";
                    return (n / 24) + (n == 24 ? " day" : " days");
                case "WatchRows":
                    return num ? n + (n == 1 ? " row" : " rows") : t;
                case "SiteServer":
                    return t.Length == 0 ? "This computer" : t;
                case "SqlServer":
                case "Database":
                case "PxeServers":
                case "PxeLogPath":
                    return t.Length == 0 ? "Found by PxeVice" : t;
                case "LogVicePath":
                    return t.Length == 0 ? "Found by PxeVice" : t;
            }
            if (fallback == "1" || fallback == "0" || key == "UsageData")
            {
                bool on = t == "1" || string.Equals(t, "true", StringComparison.OrdinalIgnoreCase);
                return on ? "On" : "Off";
            }
            return t;
        }

        // What a setting is now: each of its values that is saved, in words.
        public static string Now(SettingDef d, ISettingStore s)
        {
            return Join(d, s, false);
        }

        public static string Default(SettingDef d)
        {
            return Join(d, null, true);
        }

        static string Join(SettingDef d, ISettingStore s, bool defaults)
        {
            if (d == null || !d.Resettable) return "";
            List<string> parts = new List<string>();
            for (int i = 0; i < d.Keys.Length; i++)
            {
                string saved = defaults || s == null ? null : s.Get(d.Keys[i]);
                if (d.Keys.Length > 1 && !defaults && saved == null) continue;
                string t = Text(d.Keys[i], saved, d.Defaults[i]);
                parts.Add(d.Keys.Length > 1 ? d.Keys[i] + ": " + t : t);
            }
            if (parts.Count == 0) return Join(d, null, true);
            return string.Join("; ", parts.ToArray());
        }
    }

    // The subjects of the Settings window and every setting on them, in the order they are shown.
    public static class SettingsCatalog
    {
        public const string General = "general", Appearance = "appearance", Site = "site", Account = "account", Watch = "watch", Resets = "reset",
            Updates = "updates", LogVice = "logvice", Data = "data", Needs = "needs";

        // The subject Settings opened on last.
        public const string LastPagePref = "SettingsPage";

        public static readonly SettingPage[] Pages =
        {
            P(General, "General", "The theme and what PxeVice does when it opens."),
            P(Appearance, "Appearance", "The layout of the window."),
            P(Site, "Site", "The site server, the site database and the PXE distribution points PxeVice reads."),
            P(Account, "Service account", "The account PxeVice connects to the site with."),
            P(Watch, "Watch and PXE boots", "How often PxeVice reads, and how far back it looks for PXE boots."),
            P(Resets, "Reset", "What the reset page has turned on when it opens."),
            P(Updates, "Updates", "The version you have and the newest on GitHub."),
            P(LogVice, "LogVice", "Where LogVice is, for the Open in LogVice button."),
            P(Data, "Data and privacy", "What PxeVice keeps on this PC and what it sends."),
            P(Needs, "What you need", "The rights the account needs, and what each is used for."),
        };

        public static readonly SettingDef[] All =
        {
            D("theme", General, "Theme", "The colours of PxeVice.",
                "Vice is the default. System follows the Windows app mode. Terminal and Amber have square corners and show numbers in a monospace font. The same themes as TrackVice.",
                "appearance colour color dark light vice terminal amber synthwave", "Theme", Palettes.Default),
            D("layout", Appearance, "Layout", "Classic has the tabs at the top. New has a sidebar and one search.", "Classic is the default and stays as it is. An administrator can set the layout for everyone with the policy value Layout under HKLM\\SOFTWARE\\Policies\\PxeVice.", "classic new sidebar tabs window", LayoutChoice.PrefKey, LayoutChoice.Classic),
            D("sidebar", Appearance, "Fold the sidebar", "Only icons in the sidebar of the new layout.", "The sidebar also folds by itself when the window is narrow. Ctrl+B folds and unfolds it.", "collapse narrow icons ctrl+b", "SidebarFolded", "0"),
            Applied(SettingApply.NextStart, D("watchonstart", Watch, "Watch when PxeVice opens", "Start watching at once.", null, "start open follow", "WatchOnStart", "0")),

            Applied(SettingApply.WhenClosed, D("siteserver", Site, "Site server", "The server with the SMS Provider. Empty means this computer.", null, "provider sms wmi connect", "SiteServer", null)),
            Applied(SettingApply.WhenClosed, D("sqlserver", Site, "SQL Server", "Found from the site when empty. For a named instance, use SERVER\\INSTANCE.", null, "database instance sql", "SqlServer", null)),
            Applied(SettingApply.WhenClosed, D("database", Site, "Site database", "Found from the site when empty, such as CM_P01.", "If you see \u201cCannot open database P01\u201d, the name is the site code. The database is called CM_ and the site code.", "cm_ login failed cannot open", "Database", null)),
            Applied(SettingApply.WhenClosed, D("findpxe", Site, "Find the PXE distribution points from the site", "Every distribution point with PXE turned on, from the site.", null, "dp distribution point pxe servers", "FindPxeServers", "1")),
            Applied(SettingApply.WhenClosed, D("pxeservers", Site, "PXE distribution points", "Added to the ones found, or the only ones used when the setting above is off. Separate several with commas.", null, "dp servers", "PxeServers", null)),
            Applied(SettingApply.WhenClosed, D("pxelog", Site, "SMSPXE.log", "Only when PxeVice does not find it. <server> stands for each PXE distribution point.", "Such as \\\\<server>\\D$\\SMS\\Logs\\SMSPXE.log.", "log path share", "PxeLogPath", null)),
            D("savedsites", Site, "Saved sites", "Sites you switch between with Site in the toolbar.", null, "switch lab production"),

            Applied(SettingApply.WhenClosed, D("account", Account, "Account", "PxeVice connects to the site, the database and the PXE points with this account, like runas /netonly.", "On this PC you are still yourself, and the activity log says both. Leave it empty to use your own account.", "service account runas netonly password dpapi svc", RunAs.UserPref, null)),
            Applied(SettingApply.WhenClosed, D("useaccount", Account, "Use the account", "Connects again with the account now.", null, "connect password forget")),

            D("watchseconds", Watch, "Read every", "How often Watch reads the site and the new lines of SMSPXE.log.", null, "interval seconds refresh", "WatchSeconds", "10"),
            D("watchafterreset", Watch, "Watch after a reset", "Start watching after a reset, so PxeVice tells what the machine gets at its next PXE boot.", null, "follow", "WatchAfterReset", "1"),
            Applied(SettingApply.WhenClosed, D("requesthours", Watch, "PXE boots from the last", "The PXE boots tab, and machines listed only for a PXE boot that was not serviced.", "PxeVice reads up to 8 MB of SMSPXE.log and SMSPXE.lo_ when it connects.", "hours days history log", "RequestHours", "24")),

            D("watchnotify", Watch, "Tell me about PXE boots that were not serviced", "A Windows notification when a machine PXE boots and nothing serves it.", "For the Watch window.", "notification toast alert watch window", "WatchNotify", "1"),
            D("watchnotifyserved", Watch, "Tell me about PXE boots that were served too", "A notification for every PXE boot, not only the ones that were not serviced.", "For the Watch window.", "notification toast alert watch window served", "WatchNotifyServed", "0"),
            D("watchsound", Watch, "Play a sound with a notification", "The Windows sound for a notification.", "For the Watch window.", "sound beep alert watch window", "WatchSound", "0"),
            D("watchtray", Watch, "Keep watching from the tray", "Closing the Watch window keeps PxeVice watching, with an icon in the tray.", "For the Watch window.", "notification area icon watch window", "WatchTray", "0"),
            D("watchrows", Watch, "Rows in the Watch window", "How many of the newest PXE boots the Watch window lists, from 3 to 20.", "For the Watch window.", "newest list size watch window", "WatchRows", "8"),

            D("deleteunknown", Resets, "Delete Unknown device records", "Turned on when the reset page opens.", "Named device records are never deleted unless you turn that on for the reset.", "unknown computer record x86 x64", "DeleteUnknown", "1"),
            D("restartpxe", Resets, "Restart the PXE service", "Turned on when the reset page opens.", "Needs administrator rights on the distribution point.", "wds smspxe service", "RestartPxe", "0"),

            D("updatecheck", Updates, "Check for updates", "8 seconds after PxeVice opens, then every 6 hours, it asks GitHub for the latest release.", "Nothing about you or the site is sent. Administrators can turn it off for everyone with the DWORD DisableUpdateCheck = 1 under HKLM\\SOFTWARE\\Policies\\PxeVice.", "github version release", "UpdateCheck", "1"),
            D("updateinstall", Updates, "Install updates from PxeVice", "Shows an Install button for a new version.", "PxeVice downloads the MSI (or the exe when it is not installed), checks it against SHA256SUMS.txt, closes, installs and opens again. The MSI asks for administrator rights. The DWORD DisableUpdateInstall = 1 under the same key turns it off for everyone.", "github download msi", "UpdateInstall", "0"),
            D("whatsnew", Updates, "What's new", "What changed in the newest versions of PxeVice.", null, "changelog release notes versions changes"),
            D("version", Updates, "Version", "The version you have and when PxeVice last asked GitHub.", null, "check now about"),

            D("logvice", LogVice, "LogVice", "Where LogVice is.", null, "log viewer browse locate", "LogVicePath", null),

            D("usagedata", Data, "Usage data", "Send anonymous usage data once a day. It is off until you turn it on.", "It tells which features are used, never a name, an address or a log line. Administrators can turn it off for everyone with the DWORD DisableUsageData = 1 under HKLM\\SOFTWARE\\Policies\\PxeVice.", "privacy telemetry statistics anonymous", "UsageData", null),
            D("usagesent", Data, "What is sent", "The exact text PxeVice would send next.", null, "usage data json privacy show"),
            D("settingstransfer", Data, "Settings file", "Save your settings to a file, or read them from one.", "The file never holds the service account, passwords, saved sites or usage data.", "export import backup copy transfer"),
            D("settingsfile", Data, "Where settings are stored", "In the registry, for your Windows user only.", null, "registry hkcu"),
            D("needsread", Needs, "Reading the site", "A role that can read devices, collections, deployments, task sequences, content status and distribution points, such as Read-only Analyst, on the SMS Provider.", "Remote WMI to the SMS Provider on the site server.", "rights role wmi provider analyst permissions"),
            D("needsdb", Needs, "The site database", "SELECT on v_R_System, v_Advertisement, v_Package and LastPXEAdvertisement, with Windows authentication.", "DELETE on LastPXEAdvertisement is only needed for a reset.", "sql select delete rights permissions"),
            D("needslog", Needs, "SMSPXE.log", "Read access to the log on every PXE distribution point, through SMS_DP$, the site's share or the administrative share.", null, "share log read permissions"),
            D("needsreset", Needs, "Resetting", "Rights to delete devices, and DELETE on LastPXEAdvertisement. Administrator on the distribution point to restart the PXE service.", "Deleting a device cannot be undone from PxeVice. PxeVice writes what it knows to a file first.", "delete restart service administrator rights permissions"),
            D("activitylog", Data, "Activity log", "Every change PxeVice makes, with who made it, in the CMTrace format.", null, "cmtrace history audit folder"),
        };

        static SettingPage P(string id, string title, string summary)
        {
            SettingPage p = new SettingPage();
            p.Id = id;
            p.Title = title;
            p.Summary = summary;
            return p;
        }

        // keyDefault holds pairs of a key and its default. A null default means the value has none, so it is not reset.
        static SettingDef D(string id, string page, string title, string summary, string more, string keywords, params string[] keyDefault)
        {
            SettingDef d = new SettingDef();
            d.Id = id;
            d.Page = page;
            d.Title = title;
            d.Summary = summary;
            d.More = more;
            d.Keywords = keywords;
            List<string> keys = new List<string>(), defaults = new List<string>();
            for (int i = 0; i + 1 < keyDefault.Length; i += 2)
            {
                keys.Add(keyDefault[i]);
                if (keyDefault[i + 1] != null) defaults.Add(keyDefault[i + 1]);
            }
            d.Keys = keys.ToArray();
            d.Defaults = defaults.ToArray();
            return d;
        }

        static SettingDef Applied(SettingApply apply, SettingDef d)
        {
            d.Apply = apply;
            return d;
        }

        static SettingDef Row(SettingDef d, string row)
        {
            d.Row = row;
            return d;
        }

        public static SettingPage Page(string id)
        {
            foreach (SettingPage p in Pages) if (string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase)) return p;
            return null;
        }

        // True for a setting that needs the site read again when Settings closes: the site and the account, the range of PXE boots.
        public static bool NeedsRead(string id)
        {
            SettingDef d = Find(id);
            return d != null && d.Apply == SettingApply.WhenClosed;
        }

        public static SettingDef Find(string id)
        {
            foreach (SettingDef d in All) if (d.Id == id) return d;
            return null;
        }

        public static List<SettingDef> On(string page)
        {
            List<SettingDef> l = new List<SettingDef>();
            foreach (SettingDef d in All) if (d.Page == page) l.Add(d);
            return l;
        }

        // The saved subject, or General when none is saved or it is not known any more.
        public static string Remembered(string stored)
        {
            SettingPage p = Page(stored);
            return p != null ? p.Id : General;
        }

        public static bool Resettable(string page)
        {
            foreach (SettingDef d in On(page)) if (d.Resettable) return true;
            return false;
        }

        // Every setting that is not at its default, in the order of the subjects.
        public static List<SettingDef> ChangedAll(ISettingStore s)
        {
            List<SettingDef> l = new List<SettingDef>();
            foreach (SettingPage p in Pages) l.AddRange(ChangedOn(p.Id, s));
            return l;
        }

        // Puts back the default of one setting. Returns how many saved values were removed.
        public static int ResetOne(string id, ISettingStore s)
        {
            SettingDef d = Find(id);
            return d == null ? 0 : d.Reset(s);
        }

        // The words under a setting that is not used at once. Null when it is.
        public static string ApplyText(SettingApply a)
        {
            if (a == SettingApply.WhenClosed) return "Used when you close Settings.";
            if (a == SettingApply.NextStart) return "Used the next time PxeVice opens.";
            if (a == SettingApply.NextRead) return "Used at the next read of the site.";
            return null;
        }

        public static string ApplyTextOf(string id)
        {
            SettingDef d = Find(id);
            return d == null ? null : ApplyText(d.Apply);
        }

        public static List<SettingDef> ChangedOn(string page, ISettingStore s)
        {
            List<SettingDef> l = new List<SettingDef>();
            foreach (SettingDef d in On(page)) if (d.Changed(s)) l.Add(d);
            return l;
        }

        // Puts back the defaults of one subject. Returns how many saved values were removed.
        public static int Reset(string page, ISettingStore s)
        {
            int n = 0;
            foreach (SettingDef d in On(page)) n += d.Reset(s);
            return n;
        }

        // Settings whose name, description or subject has every word of the text. Names that match come first.
        public static List<SettingDef> Search(string text)
        {
            List<SettingDef> hits = new List<SettingDef>();
            string q = (text ?? "").Trim().ToLowerInvariant();
            if (q.Length == 0) return hits;
            string[] words = q.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            List<int> ranks = new List<int>();
            foreach (SettingDef d in All)
            {
                string title = d.Title.ToLowerInvariant();
                SettingPage p = Page(d.Page);
                string all = title + " " + (d.Summary ?? "") + " " + (d.More ?? "") + " " + (d.Keywords ?? "") + " " + (p != null ? p.Title : "");
                all = all.ToLowerInvariant();
                bool every = true, inTitle = true;
                foreach (string w in words)
                {
                    if (all.IndexOf(w, StringComparison.Ordinal) < 0) every = false;
                    if (title.IndexOf(w, StringComparison.Ordinal) < 0) inTitle = false;
                }
                if (!every) continue;
                int rank = title == q ? 0 : title.StartsWith(q, StringComparison.Ordinal) ? 1 : inTitle ? 2 : 3;
                int at = 0;
                while (at < hits.Count && ranks[at] <= rank) at++;
                hits.Insert(at, d);
                ranks.Insert(at, rank);
            }
            return hits;
        }
    }
}
