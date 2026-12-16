namespace PxeVice
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Globalization;
    using System.Text;
    using System.Text.RegularExpressions;

    public sealed class SettingsDocument
    {
        public string Kind;
        public int Version;
        public string App;
        public List<SettingRecord> Settings;
    }

    public sealed class SettingRecord
    {
        public string Name;
        // Null: the default. It is written, so an import puts the default back.
        public string Value;
    }

    // Reads and writes the small piece of JSON a settings file needs. No other library is used.
    static class SettingsJson
    {
        public static string Quote(string s)
        {
            if (s == null) return "null";
            StringBuilder b = new StringBuilder("\"");
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': b.Append("\\\""); break;
                    case '\\': b.Append("\\\\"); break;
                    case '\n': b.Append("\\n"); break;
                    case '\r': b.Append("\\r"); break;
                    case '\t': b.Append("\\t"); break;
                    default:
                        if (c < ' ') b.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else b.Append(c);
                        break;
                }
            }
            return b.Append('"').ToString();
        }

        // Objects are Dictionary<string, object>, arrays List<object>, strings string, numbers double, null null.
        // Returns false when the text is not valid JSON, or is nested deeper than 8 levels.
        public static bool TryParse(string text, out object value)
        {
            value = null;
            int at = 0;
            try
            {
                SkipSpace(text, ref at);
                value = Read(text, ref at, 0);
                SkipSpace(text, ref at);
                if (at != text.Length) { value = null; return false; }
                return true;
            }
            catch (FormatException) { value = null; return false; }
        }

        static void SkipSpace(string t, ref int at)
        {
            while (at < t.Length && (t[at] == ' ' || t[at] == '\t' || t[at] == '\r' || t[at] == '\n' || t[at] == '\ufeff')) at++;
        }

        static object Read(string t, ref int at, int depth)
        {
            if (depth > 8 || at >= t.Length) throw new FormatException();
            char c = t[at];
            if (c == '{')
            {
                Dictionary<string, object> d = new Dictionary<string, object>(StringComparer.Ordinal);
                at++;
                SkipSpace(t, ref at);
                if (at < t.Length && t[at] == '}') { at++; return d; }
                while (true)
                {
                    SkipSpace(t, ref at);
                    if (at >= t.Length || t[at] != '"') throw new FormatException();
                    string k = ReadString(t, ref at);
                    SkipSpace(t, ref at);
                    if (at >= t.Length || t[at] != ':') throw new FormatException();
                    at++;
                    SkipSpace(t, ref at);
                    d[k] = Read(t, ref at, depth + 1);
                    SkipSpace(t, ref at);
                    if (at >= t.Length) throw new FormatException();
                    if (t[at] == ',') { at++; continue; }
                    if (t[at] == '}') { at++; return d; }
                    throw new FormatException();
                }
            }
            if (c == '[')
            {
                List<object> l = new List<object>();
                at++;
                SkipSpace(t, ref at);
                if (at < t.Length && t[at] == ']') { at++; return l; }
                while (true)
                {
                    SkipSpace(t, ref at);
                    l.Add(Read(t, ref at, depth + 1));
                    SkipSpace(t, ref at);
                    if (at >= t.Length) throw new FormatException();
                    if (t[at] == ',') { at++; continue; }
                    if (t[at] == ']') { at++; return l; }
                    throw new FormatException();
                }
            }
            if (c == '"') return ReadString(t, ref at);
            if (string.CompareOrdinal(t, at, "null", 0, 4) == 0) { at += 4; return null; }
            if (string.CompareOrdinal(t, at, "true", 0, 4) == 0) { at += 4; return true; }
            if (string.CompareOrdinal(t, at, "false", 0, 5) == 0) { at += 5; return false; }
            int start = at;
            while (at < t.Length && "+-0123456789.eE".IndexOf(t[at]) >= 0) at++;
            double n;
            if (at == start || !double.TryParse(t.Substring(start, at - start), NumberStyles.Float, CultureInfo.InvariantCulture, out n)) throw new FormatException();
            return n;
        }

        static string ReadString(string t, ref int at)
        {
            StringBuilder b = new StringBuilder();
            at++;
            while (true)
            {
                if (at >= t.Length) throw new FormatException();
                char c = t[at++];
                if (c == '"') return b.ToString();
                if (c != '\\') { b.Append(c); continue; }
                if (at >= t.Length) throw new FormatException();
                char e = t[at++];
                switch (e)
                {
                    case '"': b.Append('"'); break;
                    case '\\': b.Append('\\'); break;
                    case '/': b.Append('/'); break;
                    case 'n': b.Append('\n'); break;
                    case 'r': b.Append('\r'); break;
                    case 't': b.Append('\t'); break;
                    case 'b': b.Append('\b'); break;
                    case 'f': b.Append('\f'); break;
                    case 'u':
                        int code;
                        if (at + 4 > t.Length || !int.TryParse(t.Substring(at, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out code)) throw new FormatException();
                        b.Append((char)code);
                        at += 4;
                        break;
                    default: throw new FormatException();
                }
            }
        }
    }

    // One value an import changes.
    public sealed class SettingChange
    {
        public SettingDef Def;
        public string Key, From, To;
        // LogVicePath: PxeVice starts this program when you open a log.
        public bool StartsProgram;
        // A site field: the change decides which site PxeVice connects to.
        public bool ChangesSite;
        // UpdateInstall turned on: PxeVice may then install updates.
        public bool TurnsOnInstall;
        // The policy that fixes the setting, when there is one.
    }

    public sealed class SettingsImport
    {
        // Why the file cannot be read, or null.
        public string Error;
        public readonly List<SettingChange> Changes = new List<SettingChange>();
        // Names in the file that are not imported, with why.
        public readonly List<string> Skipped = new List<string>();
        // Values in the file that are the same here.
        public int Same;
    }

    // Settings > Data and privacy > Settings file: the settings that have a default and the site fields, saved to a file
    // and read back. The service account, passwords, saved sites, usage data, the subject Settings was on, window
    // bounds, the update times and recent machines are never in it: they belong to this PC and this Windows user.
    public static class SettingsTransfer
    {
        public const string DocKind = "PxeVice settings";
        public const int DocVersion = 1;
        public const int MaxDocument = 256 * 1024, MaxValue = 4096;
        public const string FileFilter = "PxeVice settings|*.json";

        // The values in a settings file: every value of every setting that has a default, in the order of Settings.
        public static readonly string[] SiteKeys = { "SiteServer", "SqlServer", "Database", "PxeServers", "PxeLogPath" };
        public const string LogViceKey = "LogVicePath";

        public static bool IsSiteKey(string key)
        {
            return Array.IndexOf(SiteKeys, key) >= 0;
        }

        // The fields that decide which site and which PXE points PxeVice reads: the site keys, and whether the points are found from the site.
        public static bool DecidesSite(string key)
        {
            return IsSiteKey(key) || key == "FindPxeServers";
        }

        public static List<string> Keys()
        {
            List<string> l = new List<string>();
            foreach (SettingDef d in SettingsCatalog.All)
            {
                if (!d.Resettable) continue;
                foreach (string k in d.Keys) if (!l.Contains(k)) l.Add(k);
            }
            foreach (string k in SiteKeys) l.Add(k);
            l.Add(LogViceKey);
            return l;
        }

        // The setting that holds a key, with or without a default.
        public static SettingDef DefOf(string key)
        {
            foreach (SettingDef d in SettingsCatalog.All)
                if (Array.IndexOf(d.Keys, key) >= 0) return d;
            return null;
        }

        static string Fallback(string key)
        {
            SettingDef d = DefOf(key);
            return d == null || !d.Resettable ? null : d.Defaults[Array.IndexOf(d.Keys, key)];
        }

        static readonly Regex Host = new Regex(@"^[A-Za-z0-9.\-]+$", RegexOptions.CultureInvariant);
        static readonly Regex HostInstance = new Regex(@"^[A-Za-z0-9.\-]+(\\[A-Za-z0-9_$\-]+)?$", RegexOptions.CultureInvariant);
        static readonly Regex DbName = new Regex(@"^[A-Za-z0-9_\-]{1,128}$", RegexOptions.CultureInvariant);

        static bool Rooted(string t)
        {
            bool unc = t.StartsWith(@"\\", StringComparison.Ordinal) && t.Length > 4 && t[2] != '\\';
            bool drive = t.Length > 3 && char.IsLetter(t[0]) && t[1] == ':' && t[2] == '\\';
            return unc || drive;
        }

        public static string Export(ISettingStore s, string appVersion)
        {
            StringBuilder b = new StringBuilder();
            b.Append("{\r\n  \"Kind\": ").Append(SettingsJson.Quote(DocKind));
            b.Append(",\r\n  \"Version\": ").Append(DocVersion.ToString(CultureInfo.InvariantCulture));
            b.Append(",\r\n  \"App\": ").Append(SettingsJson.Quote(appVersion));
            b.Append(",\r\n  \"Settings\": [");
            bool first = true;
            foreach (string k in Keys())
            {
                b.Append(first ? "\r\n" : ",\r\n");
                first = false;
                b.Append("    { \"Name\": ").Append(SettingsJson.Quote(k)).Append(", \"Value\": ").Append(SettingsJson.Quote(s == null ? null : s.Get(k))).Append(" }");
            }
            b.Append("\r\n  ]\r\n}\r\n");
            return b.ToString();
        }

        // The value as it is kept, or null with why it is not taken. A null value is the default and always taken.
        public static string Check(string key, string value, out string why)
        {
            why = null;
            if (value == null) return null;
            if (value.Length > MaxValue) { why = "the value is too long"; return null; }
            foreach (char c in value)
            {
                if (char.IsControl(c)) { why = "the value has a control character"; return null; }
            }
            string t = value.Trim();
            string fallback = Fallback(key);
            int n;
            bool num = int.TryParse(t, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out n);
            switch (key)
            {
                case "Theme":
                    foreach (string p in Palettes.Choices) if (string.Equals(p, t, StringComparison.OrdinalIgnoreCase)) return p;
                    why = "not a theme";
                    return null;
                case "WatchSeconds":
                    if (num && n >= 3 && n <= 3600) return t;
                    why = "not a number of seconds from 3 to 3600";
                    return null;
                case "RequestHours":
                    if (num && n >= 1 && n <= 72) return t;
                    why = "not a number of hours from 1 to 72";
                    return null;
                case "WatchRows":
                    if (num && n >= 3 && n <= 20) return t;
                    why = "not a number of rows from 3 to 20";
                    return null;
                case LayoutChoice.PrefKey:
                    if (string.Equals(t, LayoutChoice.Classic, StringComparison.OrdinalIgnoreCase)) return LayoutChoice.Classic;
                    if (string.Equals(t, LayoutChoice.New, StringComparison.OrdinalIgnoreCase)) return LayoutChoice.New;
                    why = "not classic or new";
                    return null;
                case "SiteServer":
                case "SqlServer":
                    if (t.Length == 0) return "";
                    if (t.Length <= 255 && HostInstance.IsMatch(t)) return t;
                    why = "not a server name";
                    return null;
                case "Database":
                    if (t.Length == 0) return "";
                    if (DbName.IsMatch(t)) return t;
                    why = "not a database name";
                    return null;
                case "PxeServers":
                    if (t.Length == 0) return "";
                    if (t.Length <= 1024)
                    {
                        bool okList = true;
                        foreach (string h in t.Split(',')) if (!Host.IsMatch(h.Trim())) okList = false;
                        if (okList) return t;
                    }
                    why = "not a list of server names with commas";
                    return null;
                case "PxeLogPath":
                    if (t.Length == 0) return "";
                    if (Rooted(t) && t.Length <= 260 && t.IndexOf('"') < 0 && t.IndexOfAny(new char[] { '|', '*', '?', '"', '\'' }) < 0) return t;
                    why = "not a network path or a path on a drive";
                    return null;
                case LogViceKey:
                    if (t.Length == 0) return "";
                    bool rooted = t.Length > 3 && char.IsLetter(t[0]) && t[1] == ':' && t[2] == '\\';
                    if (rooted && t.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && t.Length <= 260 && t.IndexOfAny(Path.GetInvalidPathChars()) < 0 && t.IndexOf('"') < 0) return t;
                    why = "not the full path of an .exe on a drive";
                    return null;
            }
            if (fallback == "1" || fallback == "0")
            {
                if (t == "1" || string.Equals(t, "true", StringComparison.OrdinalIgnoreCase)) return "1";
                if (t == "0" || string.Equals(t, "false", StringComparison.OrdinalIgnoreCase)) return "0";
                why = "not on (1) or off (0)";
                return null;
            }
            return value;
        }

        static SettingsDocument Parse(string json)
        {
            object root;
            if (!SettingsJson.TryParse(json, out root)) return null;
            Dictionary<string, object> o = root as Dictionary<string, object>;
            if (o == null) return null;
            SettingsDocument doc = new SettingsDocument();
            object v;
            doc.Kind = o.TryGetValue("Kind", out v) ? v as string : null;
            doc.App = o.TryGetValue("App", out v) ? v as string : null;
            doc.Version = o.TryGetValue("Version", out v) && v is double ? (int)(double)v : 0;
            if (o.TryGetValue("Settings", out v) && v is List<object>)
            {
                doc.Settings = new List<SettingRecord>();
                foreach (object item in (List<object>)v)
                {
                    Dictionary<string, object> io = item as Dictionary<string, object>;
                    if (io == null) { doc.Settings.Add(null); continue; }
                    SettingRecord r = new SettingRecord();
                    object nv;
                    r.Name = io.TryGetValue("Name", out nv) ? nv as string : null;
                    r.Value = io.TryGetValue("Value", out nv) ? nv as string : null;
                    doc.Settings.Add(r);
                }
            }
            return doc;
        }

        // Reads a settings file and says what it would change here. Nothing is written.
        public static SettingsImport Plan(string json, ISettingStore s)
        {
            SettingsImport r = new SettingsImport();
            if (json == null || json.Length > MaxDocument) { r.Error = "The file is empty or too big for a settings file."; return r; }
            SettingsDocument doc = Parse(json);
            if (doc == null || doc.Kind != DocKind) { r.Error = "This is not a PxeVice settings file."; return r; }
            if (doc.Version < 1 || doc.Version > DocVersion) { r.Error = "This settings file is from a version of PxeVice that this one cannot read."; return r; }
            if (doc.Settings == null) return r;
            List<string> keys = Keys();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (SettingRecord rec in doc.Settings)
            {
                if (rec == null || rec.Name == null) continue;
                if (!seen.Add(rec.Name)) { r.Error = "The file has " + rec.Name + " more than once."; r.Changes.Clear(); return r; }
            }
            foreach (SettingRecord rec in doc.Settings)
            {
                if (rec == null || rec.Name == null) continue;
                string key = null;
                foreach (string k in keys) if (string.Equals(k, rec.Name, StringComparison.OrdinalIgnoreCase)) key = k;
                string shown = rec.Name.Length > 60 ? rec.Name.Substring(0, 60) + "…" : rec.Name;
                if (key == null) { r.Skipped.Add(shown + ": not a setting a settings file can change"); continue; }
                SettingDef owner = DefOf(key);
                PolicyLock locked = owner == null ? null : SettingsPolicy.Lock(owner.Id);
                if (locked != null) { r.Skipped.Add(key + ": locked by the policy " + locked.Policy.Name); continue; }
                string why;
                string to = Check(key, rec.Value, out why);
                if (why != null) { r.Skipped.Add(key + ": " + why); continue; }
                // A site field with no text is not set, like a saved value that was removed.
                if (IsSiteKey(key) && to == "") to = null;
                string from = s == null ? null : s.Get(key);
                if (string.Equals(from, to, StringComparison.Ordinal)) { r.Same++; continue; }
                SettingChange c = new SettingChange();
                c.Def = DefOf(key);
                c.Key = key;
                c.From = from;
                c.To = to;
                c.StartsProgram = key == LogViceKey && !string.IsNullOrEmpty(to);
                c.ChangesSite = DecidesSite(key);
                c.TurnsOnInstall = key == "UpdateInstall" && to == "1";
                r.Changes.Add(c);
            }
            return r;
        }

        // Writes the changes of a plan. Returns how many values were written or removed.
        public static int Apply(SettingsImport plan, ISettingStore s)
        {
            if (plan == null || plan.Error != null || s == null) return 0;
            int n = 0;
            foreach (SettingChange c in plan.Changes)
            {
                s.Set(c.Key, c.To);
                n++;
            }
            return n;
        }

        // The settings an import changed, each once.
        public static List<SettingDef> Touched(SettingsImport plan)
        {
            List<SettingDef> l = new List<SettingDef>();
            if (plan == null) return l;
            foreach (SettingChange c in plan.Changes) if (c.Def != null && !l.Contains(c.Def)) l.Add(c.Def);
            return l;
        }

        // One line per change, for the question before an import.
        public static string Describe(SettingsImport plan)
        {
            if (plan == null) return "";
            if (plan.Error != null) return plan.Error;
            StringBuilder b = new StringBuilder();
            if (plan.Changes.Count == 0) b.Append("Every setting in the file is the same here.");
            foreach (SettingChange c in plan.Changes)
            {
                string fallback = Fallback(c.Key);
                b.Append(c.Def != null ? c.Def.Title : c.Key);
                if (c.Def != null && c.Def.Keys.Length > 1) b.Append(" (").Append(c.Key).Append(')');
                b.Append(": ").Append(SettingValues.Text(c.Key, c.From, fallback)).Append(" → ").Append(SettingValues.Text(c.Key, c.To, fallback));
                if (c.StartsProgram) b.Append(". PxeVice starts this program when you open LogVice");
                if (c.ChangesSite) b.Append(". This changes the site PxeVice connects to");
                if (c.TurnsOnInstall) b.Append(". PxeVice may then install updates");
                b.Append("\r\n");
            }
            if (plan.Skipped.Count > 0)
            {
                b.Append("\r\nNot imported:\r\n");
                foreach (string k in plan.Skipped) b.Append(k).Append("\r\n");
            }
            return b.ToString().TrimEnd();
        }
    }
}
