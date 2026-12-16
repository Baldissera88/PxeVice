namespace PxeVice.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using System.IO;
    using System.Xml;

    // Settings of 3.0: policies and locks, the settings file, apply times, values in words, page state,
    // scroll, row and column math, readable colours and the keys of the painted controls.
    public static class SettingsTests30
    {
        public static void Run()
        {
            Locks();
            AdmxMatches();
            Transfer();
            TransferRejects();
            TransferSecrets();
            TransferLocked();
            ApplyAndValues();
            ResetOne();
            PageState();
            Scroll();
            Rows();
            Columns();
            Readable();
            Access();
            UpdateText();
        }

        static Func<string, long> savedRead;
        static Func<string, string> savedReadText;

        static void Policies(Dictionary<string, long> numbers, string layout)
        {
            savedRead = PxePolicy.Read;
            savedReadText = PxePolicy.ReadText;
            PxePolicy.Read = delegate (string n) { long v; return numbers.TryGetValue(n, out v) ? v : 0; };
            PxePolicy.ReadText = delegate (string n) { return n == "Layout" ? layout : null; };
        }

        static void Restore()
        {
            PxePolicy.Read = savedRead;
            PxePolicy.ReadText = savedReadText;
        }

        static void Locks()
        {
            Dictionary<string, long> none = new Dictionary<string, long>();
            Policies(none, null);
            try
            {
                foreach (PolicyDef p in SettingsPolicy.All)
                    if (p.Setting.Length > 0) T.Check(SettingsPolicy.Lock(p.Setting) == null, "no policy set, no lock on " + p.Setting);
                T.Check(SettingsPolicy.Locks().Count == 0, "no locks at all");
                T.Check(SettingsPolicy.Lock("theme") == null, "a setting without a policy is never locked");
                T.Check(SettingsPolicy.Lock(null) == null, "no id, no lock");
            }
            finally { Restore(); }
            string[] dword = { "updatecheck", "updateinstall", "usagedata" };
            foreach (string id in dword)
            {
                PolicyDef def = SettingsPolicy.For(id);
                T.Check(def != null && def.Kind == "REG_DWORD", id + " has a DWORD policy");
                Dictionary<string, long> on = new Dictionary<string, long>();
                on[def.Name] = 1;
                Policies(on, null);
                try
                {
                    PolicyLock l = SettingsPolicy.Lock(id);
                    T.Check(l != null && l.Value == "Off", id + " is locked off by " + def.Name + " = 1");
                    T.Check(l != null && SettingsPolicy.Text(l) == "Locked: your organization has set it to Off with the policy " + def.Name + ".", id + " lock text");
                }
                finally { Restore(); }
                Dictionary<string, long> off = new Dictionary<string, long>();
                off[def.Name] = 0;
                Policies(off, null);
                try { T.Check(SettingsPolicy.Lock(id) == null, id + " is not locked by 0"); }
                finally { Restore(); }
            }
            string[] texts = { "New", "new", " NEW ", "Classic", "classic" };
            foreach (string t in texts)
            {
                Policies(none, t);
                try
                {
                    PolicyLock l = SettingsPolicy.Lock("layout");
                    T.Check(l != null && l.Value == (t.Trim().ToLowerInvariant() == "new" ? "New" : "Classic"), "the layout policy " + t + " locks the layout");
                }
                finally { Restore(); }
            }
            string[] junk = { "", "Wide", "1", "  " };
            foreach (string t in junk)
            {
                Policies(none, t);
                try { T.Check(SettingsPolicy.Lock("layout") == null, "junk layout policy '" + t + "' locks nothing"); }
                finally { Restore(); }
            }
            Dictionary<string, long> reset = new Dictionary<string, long>();
            reset[PxePolicy.ReadOnlyName] = 1;
            reset[PxePolicy.MaxMachinesName] = 5;
            Policies(reset, null);
            try
            {
                List<string> rules = SettingsPolicy.ResetRules();
                T.Equal(2, rules.Count, "two reset rules are listed");
                T.Check(rules[0].Contains("ReadOnly") && rules[1].Contains("5 machines"), "the rules name the policy and the number");
            }
            finally { Restore(); }
            Policies(none, null);
            try { T.Equal(0, SettingsPolicy.ResetRules().Count, "no rules, no lines"); }
            finally { Restore(); }
            PxePolicy.Read = delegate (string n) { throw new InvalidOperationException(); };
            try { T.Check(SettingsPolicy.Lock("updatecheck") == null, "a policy that cannot be read locks nothing"); }
            finally { Restore(); }
        }

        static string Policy(string file)
        {
            string[] roots = { "policy", Path.Combine("..", "policy"), Path.Combine("..", "..", "policy") };
            foreach (string r in roots) if (File.Exists(Path.Combine(r, file))) return Path.Combine(r, file);
            return null;
        }

        static void AdmxMatches()
        {
            string path = Policy("PxeVice.admx");
            T.Check(path != null, "the ADMX file is found");
            if (path == null) return;
            XmlDocument doc = new XmlDocument();
            doc.Load(path);
            XmlNamespaceManager ns = new XmlNamespaceManager(doc.NameTable);
            ns.AddNamespace("p", "http://schemas.microsoft.com/GroupPolicy/2006/07/PolicyDefinitions");
            T.Equal("1.1", doc.DocumentElement.GetAttribute("revision"), "the ADMX is revision 1.1");
            XmlNodeList policies = doc.SelectNodes("//p:policy", ns);
            T.Equal(SettingsPolicy.All.Length, policies.Count, "the ADMX and the list have the same number of policies");
            foreach (PolicyDef def in SettingsPolicy.All)
            {
                XmlElement el = doc.SelectSingleNode("//p:policy[@name='" + def.Name + "']", ns) as XmlElement;
                T.Check(el != null, "the ADMX has the policy " + def.Name);
                if (el == null) continue;
                string valueName = el.GetAttribute("valueName");
                bool isEnum = el.SelectSingleNode("p:elements/p:enum", ns) != null;
                XmlElement dec = el.SelectSingleNode("p:elements/p:decimal", ns) as XmlElement;
                if (isEnum) valueName = ((XmlElement)el.SelectSingleNode("p:elements/p:enum", ns)).GetAttribute("valueName");
                if (dec != null) valueName = dec.GetAttribute("valueName");
                T.Equal(def.Name, valueName, def.Name + " is the value the ADMX writes");
                string kind = isEnum && el.SelectSingleNode(".//p:string", ns) != null ? "REG_SZ" : "REG_DWORD";
                T.Equal(def.Kind, kind, def.Name + " has the same kind in the ADMX");
                XmlElement sup = el.SelectSingleNode("p:supportedOn", ns) as XmlElement;
                T.Equal("SUPPORTED_PxeVice_" + def.Since.Replace('.', '_'), sup == null ? "" : sup.GetAttribute("ref"), def.Name + " is supported from " + def.Since);
                if (def.Values != null && isEnum)
                {
                    foreach (string v in def.Values)
                        T.Check(el.SelectSingleNode(".//p:string[text()='" + v + "']", ns) != null, def.Name + " offers " + v);
                }
                if (def.Setting.Length > 0) T.Check(SettingsCatalog.Find(def.Setting) != null, def.Name + " fixes a setting that exists");
            }
            T.Equal("3.0", SettingsPolicy.Named("Layout").Since, "Layout is new in 3.0");
            T.Equal("3.0", SettingsPolicy.Named("DisableUsageData").Since, "DisableUsageData is new in 3.0");
            T.Check(SettingsPolicy.Named("disableupdatecheck") != null, "a policy is found by name in any case");
        }

        static MemorySettingStore Store()
        {
            return new MemorySettingStore();
        }

        static void Transfer()
        {
            MemorySettingStore a = Store();
            a.Set("Theme", "Terminal");
            a.Set("WatchSeconds", "30");
            a.Set("WatchRows", "12");
            a.Set("Layout", "new");
            a.Set("RestartPxe", "1");
            a.Set("SiteServer", "cm01.contoso.local");
            a.Set("PxeServers", "dp01.contoso.local, dp02.contoso.local");
            a.Set("PxeLogPath", @"\\<server>\D$\SMS\Logs\SMSPXE.log");
            string json = SettingsTransfer.Export(a, "3.0.0");
            T.Check(json.Contains("\"Kind\": \"PxeVice settings\""), "the file says what it is");
            T.Check(json.Contains("\"Version\": 1"), "the file has a version");
            T.Check(json.Contains("<server>"), "the text of a path is kept as it is");
            MemorySettingStore b = Store();
            SettingsImport plan = SettingsTransfer.Plan(json, b);
            T.Check(plan.Error == null, "an export reads back");
            T.Check(plan.Changes.Count == 8, "every saved value is a change on an empty PC, got " + plan.Changes.Count);
            T.Equal(8, SettingsTransfer.Apply(plan, b), "all are written");
            foreach (string k in SettingsTransfer.Keys()) T.Equal(a.Get(k), b.Get(k), "round trip " + k);
            SettingsImport again = SettingsTransfer.Plan(json, b);
            T.Equal(0, again.Changes.Count, "the same file changes nothing");
            T.Check(again.Same > 0, "and says what is the same");
            T.Check(SettingsTransfer.Describe(again).StartsWith("Every setting in the file is the same"), "Describe says so");
            // A file holds the default as nothing saved, and an import puts the default back.
            MemorySettingStore c = Store();
            c.Set("Theme", "Amber");
            c.Set("SiteServer", "other.contoso.local");
            SettingsImport back = SettingsTransfer.Plan(SettingsTransfer.Export(Store(), "3.0.0"), c);
            SettingsTransfer.Apply(back, c);
            T.Check(c.Get("Theme") == null && c.Get("SiteServer") == null, "an empty file puts the defaults back");
            string text = SettingsTransfer.Describe(plan);
            T.Check(text.Contains("Theme: Vice \u2192 Terminal"), "Describe shows a theme change: " + text);
            T.Check(text.Contains("Read every: 10 s \u2192 30 s"), "Describe shows a time in words");
            T.Check(text.Contains("Rows in the Watch window: 8 rows \u2192 12 rows"), "Describe shows rows in words");
            T.Check(text.Contains("Layout: Classic \u2192 New"), "Describe shows the layout");
            T.Check(text.Contains("This changes the site PxeVice connects to"), "Describe flags the site fields");
            bool flagged = false;
            foreach (SettingChange ch in plan.Changes) if (ch.Key == "SiteServer" && ch.ChangesSite) flagged = true;
            T.Check(flagged, "the site server change is flagged");
            foreach (SettingChange ch in plan.Changes) if (ch.Key == "Theme") T.Check(!ch.ChangesSite, "the theme is not a site field");
            T.Equal(8, SettingsTransfer.Touched(plan).Count, "each setting is touched once");
        }

        static string Doc(string name, string value)
        {
            return "{\"Kind\":\"PxeVice settings\",\"Version\":1,\"App\":\"3.0.0\",\"Settings\":[{\"Name\":\"" + name + "\",\"Value\":" + (value == null ? "null" : "\"" + value.Replace("\\", "\\\\") + "\"") + "}]}";
        }

        static bool Accepts(string name, string value)
        {
            SettingsImport p = SettingsTransfer.Plan(Doc(name, value), Store());
            return p.Error == null && p.Skipped.Count == 0 && p.Changes.Count == 1;
        }

        static void TransferRejects()
        {
            T.Check(SettingsTransfer.Plan(null, Store()).Error != null, "no text is refused");
            T.Check(SettingsTransfer.Plan("", Store()).Error != null, "an empty file is refused");
            T.Check(SettingsTransfer.Plan("not json", Store()).Error != null, "text that is not JSON is refused");
            T.Check(SettingsTransfer.Plan("{\"Kind\":\"Other\",\"Version\":1,\"Settings\":[]}", Store()).Error != null, "another kind is refused");
            T.Check(SettingsTransfer.Plan("{\"Kind\":\"PxeVice settings\",\"Version\":2,\"Settings\":[]}", Store()).Error != null, "a newer version is refused");
            T.Check(SettingsTransfer.Plan("{\"Kind\":\"PxeVice settings\",\"Version\":1,\"Settings\":[]}", Store()).Error == null, "an empty list is fine");
            T.Check(SettingsTransfer.Plan(new string(' ', SettingsTransfer.MaxDocument + 1), Store()).Error != null, "a file over 256 KB is refused");
            T.Check(SettingsTransfer.Plan("{\"Kind\":\"PxeVice settings\",\"Version\":1,\"Settings\":[{\"Name\":\"Theme\",\"Value\":\"Dark\"},{\"Name\":\"theme\",\"Value\":\"Light\"}]}", Store()).Error != null, "a value twice is refused");
            string deep = "{\"Kind\":\"PxeVice settings\",\"Version\":1,\"Settings\":" + new string('[', 40) + new string(']', 40) + "}";
            T.Check(SettingsTransfer.Plan(deep, Store()).Error != null, "deep nesting is refused");
            T.Check(Accepts("Theme", "Terminal") && Accepts("Theme", "amber"), "theme names");
            T.Check(!Accepts("Theme", "Pink"), "an unknown theme is skipped");
            T.Check(Accepts("Layout", "New") && Accepts("Layout", "classic") && !Accepts("Layout", "wide"), "layout values");
            T.Check(Accepts("WatchOnStart", "1") && Accepts("WatchOnStart", "true") && !Accepts("WatchOnStart", "yes") && !Accepts("WatchOnStart", "2"), "1 and 0 values");
            T.Check(Accepts("WatchSeconds", "3") && Accepts("WatchSeconds", "3600") && !Accepts("WatchSeconds", "2") && !Accepts("WatchSeconds", "3601") && !Accepts("WatchSeconds", "ten"), "WatchSeconds range");
            T.Check(Accepts("RequestHours", "1") && Accepts("RequestHours", "72") && !Accepts("RequestHours", "0") && !Accepts("RequestHours", "73"), "RequestHours range");
            T.Check(Accepts("WatchRows", "3") && Accepts("WatchRows", "20") && !Accepts("WatchRows", "2") && !Accepts("WatchRows", "21"), "WatchRows range");
            T.Check(Accepts("SiteServer", "cm01.contoso.local") && Accepts("SiteServer", "cm01") && Accepts("SiteServer", @"cm01.contoso.local\INST_1"), "host names, with an instance");
            T.Check(!Accepts("SiteServer", "cm01 contoso") && !Accepts("SiteServer", "cm01;calc") && !Accepts("SiteServer", @"\\cm01") && !Accepts("SiteServer", "cm01\\a\\b"), "bad host names");
            T.Check(Accepts("SqlServer", @"sql01\SCCM") && !Accepts("SqlServer", "sql01,1433"), "SQL Server names");
            T.Check(Accepts("Database", "CM_P01") && !Accepts("Database", "CM P01") && !Accepts("Database", "CM_P01;drop"), "database names");
            T.Check(Accepts("PxeServers", "dp01, dp02.contoso.local") && !Accepts("PxeServers", "dp01; dp02") && !Accepts("PxeServers", "dp01,,dp02"), "PXE server lists");
            T.Check(Accepts("PxeLogPath", @"\\dp01\SMS_DP$\sms\logs\SMSPXE.log") && Accepts("PxeLogPath", @"\\<server>\D$\SMS\Logs\SMSPXE.log") && Accepts("PxeLogPath", @"D:\SMS\Logs\SMSPXE.log"), "log paths");
            T.Check(!Accepts("PxeLogPath", "SMSPXE.log") && !Accepts("PxeLogPath", @"\\dp01\x""y") && !Accepts("PxeLogPath", @"\\\x"), "bad log paths");
            T.Check(Accepts("LogVicePath", @"C:\Program Files\LogVice\LogVice.exe") && !Accepts("LogVicePath", @"C:\x\a.bat") && !Accepts("LogVicePath", "LogVice.exe"), "the LogVice path");
            SettingsImport lv = SettingsTransfer.Plan(Doc("LogVicePath", @"C:\Program Files\LogVice\LogVice.exe"), Store());
            T.Check(lv.Changes.Count == 1 && lv.Changes[0].StartsProgram, "a LogVice path says it starts a program");
            T.Check(SettingsTransfer.Describe(lv).Contains("starts this program"), "and Describe says so");
            // What changes what PxeVice does is flagged: the install of updates, and finding the PXE points from the site.
            SettingsImport ui = SettingsTransfer.Plan(Doc("UpdateInstall", "1"), Store());
            T.Check(ui.Changes.Count == 1 && ui.Changes[0].TurnsOnInstall, "UpdateInstall=1 is flagged");
            T.Check(SettingsTransfer.Describe(ui).Contains("may then install updates"), "and Describe says so");
            MemorySettingStore on = Store();
            on.Set("UpdateInstall", "1");
            SettingsImport off = SettingsTransfer.Plan(Doc("UpdateInstall", "0"), on);
            T.Check(off.Changes.Count == 1 && !off.Changes[0].TurnsOnInstall && !SettingsTransfer.Describe(off).Contains("install updates"), "turning it off is not flagged");
            SettingsImport fp = SettingsTransfer.Plan(Doc("FindPxeServers", "0"), Store());
            T.Check(fp.Changes.Count == 1 && fp.Changes[0].ChangesSite, "FindPxeServers is flagged as a site field");
            T.Check(SettingsTransfer.DecidesSite("FindPxeServers") && SettingsTransfer.DecidesSite("PxeServers") && !SettingsTransfer.DecidesSite("Theme"), "which keys decide the site");
            int keyCount = SettingsTransfer.Keys().Count;
            T.Equal(keyCount, new HashSet<string>(SettingsTransfer.Keys()).Count, "no key is listed twice");

            // Settings that are used when Settings closes make the site be read; the others do not.
            T.Check(SettingsCatalog.NeedsRead("siteserver") && SettingsCatalog.NeedsRead("requesthours") && SettingsCatalog.NeedsRead("findpxe"), "site fields and the range need a read");
            T.Check(!SettingsCatalog.NeedsRead("theme") && !SettingsCatalog.NeedsRead("layout") && !SettingsCatalog.NeedsRead("watchseconds") && !SettingsCatalog.NeedsRead("nonsense") && !SettingsCatalog.NeedsRead(null), "the theme, the layout and the rest do not");

            // The saved site in use: typed changes go into it, an import or a Reset leaves it alone.
            T.Equal(SiteEdit.Outcome.Nothing, SiteEdit.After(false, false, "LAB", true), "no change, nothing");
            T.Equal(SiteEdit.Outcome.SaveCopy, SiteEdit.After(true, false, "LAB", true), "typed: the saved copy follows");
            T.Equal(SiteEdit.Outcome.Nothing, SiteEdit.After(true, false, "LAB", false), "typed, but the name has no saved copy");
            T.Equal(SiteEdit.Outcome.Nothing, SiteEdit.After(true, false, null, false), "typed, with no name");
            T.Equal(SiteEdit.Outcome.Detach, SiteEdit.After(true, true, "LAB", true), "imported: the name is cleared, the saved site is not written");
            T.Equal(SiteEdit.Outcome.Nothing, SiteEdit.After(true, true, null, false), "imported, with no name, nothing to detach");
            T.Check(!Accepts("Theme", new string('a', 5000)), "a value over 4096 characters is skipped");
            T.Check(!Accepts("Theme", "Dark\u0001"), "a control character is skipped");
            MemorySettingStore saved = Store();
            saved.Set("Theme", "Dark");
            SettingsImport nullValue = SettingsTransfer.Plan(Doc("Theme", null), saved);
            T.Check(nullValue.Error == null && nullValue.Changes.Count == 1 && nullValue.Changes[0].To == null, "a null value is the default and is taken");
            SettingsImport unknown = SettingsTransfer.Plan(Doc("Nonsense", "1"), Store());
            T.Check(unknown.Changes.Count == 0 && unknown.Skipped.Count == 1, "an unknown name is skipped");
            T.Check(SettingsTransfer.Describe(unknown).Contains("Not imported"), "and Describe lists it");
            SettingsImport longName = SettingsTransfer.Plan(Doc(new string('x', 200), "1"), Store());
            T.Check(longName.Skipped.Count == 1 && longName.Skipped[0].Length < 120, "a long name is cut in the list");
        }

        static void TransferSecrets()
        {
            MemorySettingStore s = Store();
            string[] secrets = { RunAs.UserPref, RunAs.PasswordPref, "SettingsPage", "UpdateChecked", "UpdateExpected", "UsageData", "UsageId", "UsageDay", "UsageCounts", "UsagePending", "WatchWindowBounds", "Recent", "Sites" };
            foreach (string k in secrets) s.Set(k, "secret-" + k);
            s.Set("Theme", "Dark");
            string json = SettingsTransfer.Export(s, "3.0.0");
            foreach (string k in secrets)
            {
                T.Check(!json.Contains("\"" + k + "\""), "the file never has " + k);
                T.Check(!json.Contains("secret-" + k), "the file never has the value of " + k);
                T.Check(Array.IndexOf(SettingsTransfer.Keys().ToArray(), k) < 0, k + " is not a key of the file");
                SettingsImport p = SettingsTransfer.Plan(Doc(k, "x"), Store());
                T.Check(p.Changes.Count == 0, "an import cannot set " + k);
            }
            T.Check(json.Contains("\"Dark\""), "other settings are in the file");
        }

        static void TransferLocked()
        {
            Dictionary<string, long> on = new Dictionary<string, long>();
            on["DisableUpdateCheck"] = 1;
            Policies(on, "New");
            try
            {
                MemorySettingStore s = Store();
                string json = "{\"Kind\":\"PxeVice settings\",\"Version\":1,\"Settings\":[{\"Name\":\"UpdateCheck\",\"Value\":\"0\"},{\"Name\":\"Layout\",\"Value\":\"classic\"},{\"Name\":\"Theme\",\"Value\":\"Dark\"}]}";
                SettingsImport p = SettingsTransfer.Plan(json, s);
                T.Equal(1, p.Changes.Count, "only the setting without a lock is imported");
                T.Equal("Theme", p.Changes[0].Key, "the theme is imported");
                T.Equal(2, p.Skipped.Count, "the locked ones are skipped");
                T.Check(p.Skipped[0].Contains("DisableUpdateCheck") && p.Skipped[1].Contains("Layout"), "and name the policy");
                SettingsTransfer.Apply(p, s);
                T.Check(s.Get("UpdateCheck") == null && s.Get("Layout") == null, "nothing is written for a locked setting");
            }
            finally { Restore(); }
        }

        static void ApplyAndValues()
        {
            foreach (SettingDef d in SettingsCatalog.All)
            {
                T.Check(Enum.IsDefined(typeof(SettingApply), d.Apply), d.Id + " says when it applies");
                if (d.Apply != SettingApply.Now) T.Check(SettingsCatalog.ApplyText(d.Apply) != null, d.Id + " has words for when it applies");
            }
            T.Check(SettingsCatalog.ApplyText(SettingApply.Now) == null, "a setting used at once has no extra words");
            T.Equal(SettingApply.WhenClosed, SettingsCatalog.Find("siteserver").Apply, "the site server is used when Settings closes");
            T.Equal(SettingApply.WhenClosed, SettingsCatalog.Find("requesthours").Apply, "the PXE boot range is used when Settings closes");
            T.Equal(SettingApply.NextStart, SettingsCatalog.Find("watchonstart").Apply, "Watch on start is used at the next start");
            T.Equal(SettingApply.Now, SettingsCatalog.Find("theme").Apply, "the theme is used at once");
            T.Equal(SettingApply.Now, SettingsCatalog.Find("watchseconds").Apply, "the interval is used at once");
            T.Equal(SettingApply.Now, SettingsCatalog.Find("layout").Apply, "the layout is used at once");
            T.Check(SettingsCatalog.Find("updatecheck").Summary.StartsWith("8 seconds after PxeVice opens, then every 6 hours, it asks GitHub for the latest release."), "the update check says when it asks");
            T.Equal("30 s", SettingValues.Text("WatchSeconds", "30", "10"), "seconds");
            T.Equal("10 s", SettingValues.Text("WatchSeconds", null, "10"), "the default seconds");
            T.Equal("24 h", SettingValues.Text("RequestHours", null, "24"), "hours");
            T.Equal("3 days", SettingValues.Text("RequestHours", "72", "24"), "days");
            T.Equal("8 rows", SettingValues.Text("WatchRows", null, "8"), "rows");
            T.Equal("On", SettingValues.Text("WatchNotify", null, "1"), "on");
            T.Equal("Off", SettingValues.Text("WatchNotify", "false", "1"), "false is off");
            T.Equal("New", SettingValues.Text("Layout", "NEW", "classic"), "the layout");
            T.Equal("Classic", SettingValues.Text("Layout", "junk", "classic"), "a junk layout is classic");
            T.Equal("This computer", SettingValues.Text("SiteServer", "", null), "an empty site server");
            T.Equal("cm01", SettingValues.Text("SiteServer", "cm01", null), "a site server");
            SettingDef def = SettingsCatalog.Find("watchseconds");
            MemorySettingStore s = Store();
            T.Equal("10 s", SettingValues.Default(def), "the default of a setting in words");
            T.Equal("10 s", SettingValues.Now(def, s), "now is the default when nothing is saved");
            s.Set("WatchSeconds", "30");
            T.Equal("30 s", SettingValues.Now(def, s), "now is the saved value");
            T.Equal("", SettingValues.Now(SettingsCatalog.Find("account"), s), "a setting without a default has no words");
            T.Equal("", SettingValues.Now(null, s), "no setting, no words");
        }

        static void ResetOne()
        {
            MemorySettingStore s = Store();
            s.Set("WatchSeconds", "30");
            s.Set("WatchRows", "12");
            T.Equal(2, SettingsCatalog.ChangedAll(s).Count, "every changed setting is listed");
            T.Equal(1, SettingsCatalog.ResetOne("watchseconds", s), "Reset puts back one setting");
            T.Check(s.Get("WatchSeconds") == null && s.Get("WatchRows") == "12", "and only that one");
            T.Equal(0, SettingsCatalog.ResetOne("nonsense", s), "an unknown setting is not reset");
            T.Equal(0, SettingsCatalog.ResetOne("account", s), "a setting without a default is not reset");
            T.Equal(1, SettingsCatalog.ChangedAll(s).Count, "one is left");
            T.Equal("watchrows", SettingsCatalog.ChangedAll(s)[0].Id, "the right one");
        }

        static void PageState()
        {
            T.Equal("page=general", SettingsPageState.Make("general", null), "a page");
            T.Equal("page=data;setting=settingstransfer", SettingsPageState.Make(null, "settingstransfer"), "a setting gives its page");
            T.Equal("page=watch", SettingsPageState.Make("watch", "theme"), "a setting of another page is left out");
            T.Check(SettingsPageState.Make("nonsense", null) == null, "an unknown page gives nothing");
            string page, setting;
            SettingsPageState.Parse("page=watch;setting=watchrows", out page, out setting);
            T.Check(page == "watch" && setting == "watchrows", "parse page and setting");
            SettingsPageState.Parse("setting=theme", out page, out setting);
            T.Check(page == "general" && setting == "theme", "a setting alone gives its page");
            SettingsPageState.Parse("junk;;=;page=nowhere", out page, out setting);
            T.Check(page == "general" && setting == null, "junk gives General");
            SettingsPageState.Parse(null, out page, out setting);
            T.Check(page == "general" && setting == null, "nothing gives General");
            SettingsPageState.Parse(" PAGE = Reset ", out page, out setting);
            T.Check(page == "reset", "case and spaces do not matter");
            T.Equal("page=updates", SettingsPageState.FromSelect("updates"), "--select a page");
            T.Equal("page=data;setting=usagedata", SettingsPageState.FromSelect("usagedata"), "--select a setting");
            T.Check(SettingsPageState.FromSelect("zzz") == null && SettingsPageState.FromSelect("") == null, "--select nothing known");
        }

        static void Scroll()
        {
            int start, length;
            T.Check(!ScrollMath.Thumb(100, 100, 100, 0, 10, out start, out length), "nothing to scroll when everything shows");
            T.Check(!ScrollMath.Thumb(0, 100, 200, 0, 10, out start, out length), "no track, no thumb");
            T.Check(ScrollMath.Thumb(200, 100, 400, 0, 10, out start, out length), "a thumb");
            T.Check(start == 0 && length == 50, "the thumb is a quarter of the track at the top: " + start + "," + length);
            ScrollMath.Thumb(200, 100, 400, 300, 10, out start, out length);
            T.Equal(200, start + length, "at the end the thumb reaches the end");
            ScrollMath.Thumb(200, 100, 400, 9999, 10, out start, out length);
            T.Equal(200, start + length, "past the end is the end");
            ScrollMath.Thumb(200, 100, 400, -50, 10, out start, out length);
            T.Equal(0, start, "before the start is the start");
            ScrollMath.Thumb(200, 10, 10000, 0, 28, out start, out length);
            T.Equal(28, length, "a thumb is never shorter than the minimum");
            ScrollMath.Thumb(20, 100, 200, 0, 50, out start, out length);
            T.Equal(20, length, "or longer than the track");
            T.Equal(0, ScrollMath.Position(200, 100, 400, 0, 50), "thumb at the top");
            T.Equal(300, ScrollMath.Position(200, 100, 400, 150, 50), "thumb at the end");
            T.Equal(300, ScrollMath.Position(200, 100, 400, 999, 50), "thumb past the end");
            T.Equal(0, ScrollMath.Position(200, 100, 400, -5, 50), "thumb before the start");
            T.Equal(0, ScrollMath.Position(200, 100, 100, 10, 50), "nothing to scroll");
            T.Equal(0, ScrollMath.Position(50, 100, 400, 10, 50), "no room for the thumb");
            // Moving the thumb and measuring it again agree.
            int pos = ScrollMath.Position(300, 120, 900, 100, 40);
            ScrollMath.Thumb(300, 120, 900, pos, 40, out start, out length);
            T.Check(Math.Abs(start - 100) <= 2, "the thumb and the position agree");
        }

        static void Rows()
        {
            int[] rows = RowFit.Rows(new int[] { 80, 80, 80 }, 8, 260);
            T.Check(rows[0] == 0 && rows[1] == 0 && rows[2] == 0, "three buttons fit in a row");
            rows = RowFit.Rows(new int[] { 80, 80, 80 }, 8, 175);
            T.Check(rows[0] == 0 && rows[1] == 0 && rows[2] == 1, "the third button wraps");
            rows = RowFit.Rows(new int[] { 300, 80 }, 8, 200);
            T.Check(rows[0] == 0 && rows[1] == 1, "a wide item has a row of its own");
            T.Equal(2, RowFit.RowCount(rows), "two rows");
            T.Equal(0, RowFit.RowCount(new int[0]), "no items, no rows");
            Func<string, int> m = delegate (string s) { return s.Length * 10; };
            T.Equal("hello", RowFit.Ellipsis("hello", 50, m), "text that fits is kept");
            T.Equal("he\u2026", RowFit.Ellipsis("hello", 30, m), "text that does not fit is cut");
            T.Equal("", RowFit.Ellipsis("hello", 5, m), "no room for the dots");
            T.Equal(null, RowFit.Ellipsis(null, 5, m), "no text");
            // The buttons of a row go under the text when less than 200 px is left for it.
            T.Check(!NarrowFit.AccessoryUnder(500, 300, false, 200), "200 px of text is enough");
            T.Check(NarrowFit.AccessoryUnder(499, 300, false, 200), "199 px of text is too little");
            T.Check(NarrowFit.AccessoryUnder(400, 300, true, 200), "a row that asks for it goes under when the control takes over half");
            T.Check(!NarrowFit.AccessoryUnder(900, 300, true, 200), "but not when there is room");
            T.Check(!NarrowFit.AccessoryUnder(100, 0, false, 200), "no control, nothing goes under");
        }

        static void Columns()
        {
            ColumnFit.Spec[] cols =
            {
                new ColumnFit.Spec(100, 160, 1, 0, 1),
                new ColumnFit.Spec(60, 90, 2, 5, 0),
                new ColumnFit.Spec(60, 90, 2, 3, 0),
            };
            ColumnFit.Plan p = ColumnFit.Fit(cols, 600);
            T.Check(!p.Hidden[0] && !p.Hidden[1] && !p.Hidden[2], "nothing hides when there is room");
            int sum = 0;
            foreach (int w in p.Widths) sum += w;
            T.Equal(600, sum, "the columns fill the list");
            T.Check(p.Widths[1] >= 90 && p.Widths[2] >= 90, "the others get their preferred width");
            p = ColumnFit.Fit(cols, 250);
            T.Check(p.Hidden[2] && !p.Hidden[0], "the column that hides first goes first");
            T.Check(p.Widths[0] >= 160, "the important column keeps its preferred width");
            p = ColumnFit.Fit(cols, 150);
            T.Check(p.Hidden[1] && p.Hidden[2] && !p.Hidden[0], "in a narrow list only the important column is left");
            p = ColumnFit.Fit(cols, 50);
            T.Check(p.Widths[0] >= 100, "a column never goes under its minimum");
            T.Equal(140, ColumnFit.FillFloor(300), "a column that fills keeps 140 px");
            T.Equal(100, ColumnFit.FillFloor(100), "or its own width when smaller");
            T.Equal(40, ColumnFit.FillFloor(10), "and never under 40");
            ColumnFit.Spec fixedCol = new ColumnFit.Spec(60, 90, 2, 3, 0);
            fixedCol.Fixed = 200;
            p = ColumnFit.Fit(new ColumnFit.Spec[] { cols[0], fixedCol }, 400);
            T.Equal(200, p.Widths[1], "a column the user sized keeps that width");
            T.Check(!p.Hidden[1], "and does not hide");
        }

        static void Readable()
        {
            foreach (string name in Palettes.Choices)
            {
                Palette pal = Palettes.Find(name);
                if (pal == null) continue;
                int[] backs = { pal.Card, pal.AccentSoft, pal.Hover, pal.Zebra, pal.Bg };
                int[] fores = { pal.Text, pal.Text2, pal.ErrFg, pal.WarnFg, pal.OkFg, pal.Accent };
                foreach (int back in backs)
                    foreach (int fore in fores)
                        T.Check(Palettes.Contrast(Palettes.Readable(fore, back, 4.5), back) >= 4.5, name + ": a state colour reads on the row (" + fore.ToString("X6") + " on " + back.ToString("X6") + ")");
                T.Check(Palettes.Contrast(pal.Text, pal.AccentSoft) >= 4.5, name + ": text on a selected row reads");
                T.Check(Palettes.Contrast(pal.Text, pal.Hover) >= 4.5, name + ": text on a hovered row reads");
            }
            T.Equal(0x336699, Palettes.Readable(0x336699, 0xFFFFFF, 4.5), "a colour that reads is kept");
            int lifted = Palettes.Readable(0x777777, 0xFFFFFF, 4.5);
            T.Check(Palettes.Contrast(lifted, 0xFFFFFF) >= 4.5 && lifted != 0x777777, "a colour that does not read is moved");
            int onDark = Palettes.Readable(0x222222, 0x101010, 4.5);
            T.Check(Palettes.Contrast(onDark, 0x101010) >= 4.5, "a dark colour on a dark background is lifted");
            Color c = Theme.Readable(Color.FromArgb(0x77, 0x77, 0x77), Color.White);
            T.Check(Palettes.Contrast(c.ToArgb() & 0xFFFFFF, 0xFFFFFF) >= 4.5, "Theme.Readable keeps the 4.5:1");
            T.Check(Theme.Readable(Color.Empty, Color.White).IsEmpty, "no colour stays no colour");
        }

        static void Access()
        {
            T.Equal("Settings", AccessText.FromTip("Settings: history to read, how often (Ctrl+,)"), "name from a tip with a colon");
            T.Equal("Back", AccessText.FromTip("Back (Alt+Left, mouse button 4)"), "name from a tip with a bracket");
            T.Equal("Refresh", AccessText.FromTip("Refresh.\nReads the site."), "name from the first line");
            T.Equal("", AccessText.FromTip(null), "no tip, no name");
            T.Check(AccessText.OnlyIcon("\uE713") && AccessText.OnlyIcon(" \uE713\uE700 "), "an icon is not a name");
            T.Check(!AccessText.OnlyIcon("Settings") && !AccessText.OnlyIcon("") && !AccessText.OnlyIcon(null), "words are a name");
            T.Equal("Timeline (164), 2 of 5", AccessText.Item("Timeline (164)", 1, 5), "an item in a group");
            T.Equal(2, KeyNav.Step(5, 1, NavKey.Next, false), "Next");
            T.Equal(4, KeyNav.Step(5, 4, NavKey.Next, false), "Next on the last stays without wrap");
            T.Equal(0, KeyNav.Step(5, 4, NavKey.Next, true), "Next on the last goes round with wrap");
            T.Equal(0, KeyNav.Step(5, 0, NavKey.Previous, false), "Previous on the first stays");
            T.Equal(4, KeyNav.Step(5, 0, NavKey.Previous, true), "Previous on the first goes round with wrap");
            T.Equal(0, KeyNav.Step(5, 3, NavKey.First, false), "Home");
            T.Equal(4, KeyNav.Step(5, 1, NavKey.Last, false), "End");
            T.Equal(-1, KeyNav.Step(0, 0, NavKey.Next, true), "no items");
            T.Equal(1, KeyNav.Step(5, -1, NavKey.Next, false), "no current item starts at the first");
        }

        static void UpdateText()
        {
            foreach (SettingPage p in SettingsCatalog.Pages)
                T.Check(SettingsCatalog.On(p.Id).Count > 0, "every subject has settings, also " + p.Id);
            T.Check(SettingsCatalog.Find("settingstransfer") != null && SettingsCatalog.Find("settingstransfer").Page == SettingsCatalog.Data, "the settings file row is on Data and privacy");
            foreach (SettingDef d in SettingsCatalog.All)
                if (d.Resettable) T.Check(SettingsTransfer.Keys().Contains(d.Keys[0]), d.Id + " is in the settings file");
        }
    }
}
