namespace PxeVice
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;

    // The Watch window and its alerts: the rules that are free of any window, so they can be tested.

    public static class WatchKinds
    {
        public const string NotServiced = "notserviced", Served = "served", Awaited = "awaited";
    }

    // What the Watch settings say.
    public sealed class WatchOptions
    {
        public const int MinRows = 3, MaxRows = 20, DefaultRows = 8;
        public bool Notify = true, NotifyServed, Sound, Tray;
        public int Rows = DefaultRows;

        public static int ClampRows(int n)
        {
            return n < MinRows ? MinRows : n > MaxRows ? MaxRows : n;
        }

        public static WatchOptions Load(ISettingStore s)
        {
            WatchOptions o = new WatchOptions();
            o.Notify = On(s.Get("WatchNotify"), true);
            o.NotifyServed = On(s.Get("WatchNotifyServed"), false);
            o.Sound = On(s.Get("WatchSound"), false);
            o.Tray = On(s.Get("WatchTray"), false);
            int n;
            string r = s.Get("WatchRows");
            o.Rows = r != null && int.TryParse(r.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out n) ? ClampRows(n) : DefaultRows;
            return o;
        }

        static bool On(string v, bool def)
        {
            if (v == null) return def;
            v = v.Trim();
            if (v == "1" || string.Equals(v, "true", StringComparison.OrdinalIgnoreCase)) return true;
            if (v == "0" || string.Equals(v, "false", StringComparison.OrdinalIgnoreCase)) return false;
            return def;
        }
    }

    // A machine that was reset, and whose next PXE boot is awaited.
    // What closing the Watch window does to Watch.
    public static class WatchWindowRule
    {
        // Watch is turned off by closing the window only when the window turned it on, and the tray does not keep it. Watch that was
        // on before, such as the follow-up of a reset, stays on.
        public static bool StopsWatch(bool watching, bool trayOn, bool windowTurnedItOn)
        {
            return watching && !trayOn && windowTurnedItOn;
        }
    }

    public sealed class AwaitedMachine
    {
        public string Name, Mac, Guid;
        public DateTime Since;

        public bool Matches(PxeRequest r)
        {
            if (r == null || !r.Utc.HasValue || r.Utc.Value < Since) return false;
            return (Guid != null && r.SmbiosGuid == Guid) || (Mac != null && r.MacAddress == Mac && (Guid == null || r.SmbiosGuid == null));
        }
    }

    public sealed class BootAlert
    {
        public string Kind, Title, Text;
        public PxeRequest Request;
    }

    // What the new PXE boots of one read are: how many, and which of them deserve an alert.
    public sealed class BootNews
    {
        public int Boots, Served, NotServiced;
        public readonly List<BootAlert> Alerts = new List<BootAlert>();
    }

    // Finds the PXE boots that are new since the last read. The first read is the starting point: what it holds is not new.
    // Each boot counts once. A boot without an answer yet counts when the log has its answer.
    public sealed class BootAlerts
    {
        readonly HashSet<string> seen = new HashSet<string>();
        bool started;

        public static string KeyOf(PxeRequest r)
        {
            return r.Server + "|" + r.Thread + "|" + (r.Utc.HasValue ? r.Utc.Value.Ticks.ToString(CultureInfo.InvariantCulture) : "") + "|" + r.MacAddress;
        }

        public BootNews Next(IList<PxeRequest> requests, IList<AwaitedMachine> awaited, WatchOptions o, Func<PxeRequest, string> name)
        {
            BootNews news = new BootNews();
            if (requests == null) return news;
            if (o == null) o = new WatchOptions();
            bool first = !started;
            started = true;
            // Oldest first, so the alerts come in the order of the boots.
            List<PxeRequest> list = new List<PxeRequest>(requests);
            list.Sort(delegate (PxeRequest a, PxeRequest b) { return (a.Utc ?? DateTime.MinValue).CompareTo(b.Utc ?? DateTime.MinValue); });
            foreach (PxeRequest r in list)
            {
                if (r.Outcome == RequestOutcome.Open) continue;
                if (!seen.Add(KeyOf(r)) || first) continue;
                news.Boots++;
                if (r.Served) news.Served++; else news.NotServiced++;
                string who = Who(r, name);
                AwaitedMachine hit = null;
                if (awaited != null) foreach (AwaitedMachine a in awaited) if (a.Matches(r)) { hit = a; break; }
                BootAlert alert = new BootAlert();
                alert.Request = r;
                if (hit != null)
                {
                    alert.Kind = WatchKinds.Awaited;
                    alert.Title = (string.IsNullOrEmpty(hit.Name) ? who : hit.Name) + " PXE booted again";
                    alert.Text = r.Served ? "It was offered " + r.OfferId + " by " + r.Server + "." : "It was not serviced by " + r.Server + ".";
                }
                else if (!r.Served && o.Notify)
                {
                    alert.Kind = WatchKinds.NotServiced;
                    alert.Title = "PXE boot not serviced";
                    alert.Text = who + " on " + r.Server + ". " + r.Result + ".";
                }
                else if (r.Served && o.NotifyServed)
                {
                    alert.Kind = WatchKinds.Served;
                    alert.Title = "PXE boot served";
                    alert.Text = who + " on " + r.Server + ". " + r.Result + ".";
                }
                else continue;
                news.Alerts.Add(alert);
            }
            return news;
        }

        // The name of a machine, or its MAC address when it has none, for a line of text.
        public static string Who(PxeRequest r, Func<PxeRequest, string> name)
        {
            string n = name != null ? name(r) : null;
            if (string.IsNullOrEmpty(n)) n = r.Netbios;
            if (string.IsNullOrEmpty(n)) n = r.MacAddress;
            return string.IsNullOrEmpty(n) ? "A machine" : n;
        }

        public void Reset()
        {
            seen.Clear();
            started = false;
        }
    }

    public sealed class AlertDecision
    {
        public bool Show;
        public string Kind, Title, Text;
    }

    // At most one balloon in ten seconds. Alerts that come in between are held, and the first of them is shown when the time is
    // up, with "and N more" for the others.
    public sealed class AlertThrottle
    {
        public static readonly TimeSpan Gap = TimeSpan.FromSeconds(10);
        DateTime last = DateTime.MinValue;
        int held;
        string heldKind, heldTitle, heldText;

        public int Held
        {
            get { return held; }
        }

        public void Reset()
        {
            last = DateTime.MinValue;
            held = 0;
        }

        public AlertDecision Offer(DateTime now, string kind, string title, string text)
        {
            AlertDecision d = new AlertDecision();
            if (held == 0 && now - last >= Gap)
            {
                last = now;
                d.Show = true;
                d.Kind = kind;
                d.Title = title;
                d.Text = text;
                return d;
            }
            if (held == 0) { heldKind = kind; heldTitle = title; heldText = text; }
            held++;
            return d;
        }

        // Called now and then: shows what was held once the ten seconds are over.
        public AlertDecision Tick(DateTime now)
        {
            AlertDecision d = new AlertDecision();
            if (held == 0 || now - last < Gap) return d;
            last = now;
            d.Show = true;
            d.Kind = heldKind;
            d.Title = heldTitle;
            d.Text = held > 1 ? heldText + " and " + (held - 1) + " more" : heldText;
            held = 0;
            return d;
        }
    }

    // One line of the newest PXE boots.
    public sealed class WatchRow
    {
        public DateTime Utc;
        public string Time, Who, Server, Result;
        public bool Served, NotServiced;
    }

    // The bars of the last hour: a bar for each minute, the oldest first.
    public sealed class HourBars
    {
        public readonly int[] Served = new int[WatchData.Buckets], NotServiced = new int[WatchData.Buckets];
        public int Peak;
        public int Total;
    }

    // What the Watch window shows of the PXE boots.
    public static class WatchData
    {
        public const int Buckets = 60;

        // A bar for each of the 60 minutes before and including now. A boot with no answer yet is not counted.
        public static HourBars Hour(IList<PxeRequest> requests, DateTime nowUtc)
        {
            HourBars h = new HourBars();
            if (requests == null) return h;
            long minute = TimeSpan.TicksPerMinute;
            long end = nowUtc.Ticks / minute;
            foreach (PxeRequest r in requests)
            {
                if (!r.Utc.HasValue || r.Outcome == RequestOutcome.Open) continue;
                long m = r.Utc.Value.Ticks / minute;
                long back = end - m;
                if (back < 0 || back >= Buckets) continue;
                int i = Buckets - 1 - (int)back;
                if (r.Served) h.Served[i]++; else h.NotServiced[i]++;
                h.Total++;
            }
            for (int i = 0; i < Buckets; i++) h.Peak = Math.Max(h.Peak, h.Served[i] + h.NotServiced[i]);
            return h;
        }

        // The newest n boots with an answer, newest first.
        public static List<WatchRow> Newest(IList<PxeRequest> requests, int n, Func<PxeRequest, string> name)
        {
            List<PxeRequest> list = new List<PxeRequest>();
            if (requests != null) foreach (PxeRequest r in requests) if (r.Utc.HasValue && r.Outcome != RequestOutcome.Open) list.Add(r);
            list.Sort(delegate (PxeRequest a, PxeRequest b) { return b.Utc.Value.CompareTo(a.Utc.Value); });
            List<WatchRow> rows = new List<WatchRow>();
            foreach (PxeRequest r in list)
            {
                if (rows.Count >= n) break;
                WatchRow w = new WatchRow();
                w.Utc = r.Utc.Value;
                w.Time = r.Utc.Value.ToLocalTime().ToString("HH:mm:ss", CultureInfo.InvariantCulture);
                w.Who = BootAlerts.Who(r, name);
                w.Server = r.Server ?? "";
                w.Served = r.Served;
                w.NotServiced = !r.Served;
                w.Result = r.Served ? "Offered " + r.OfferId : r.Result;
                rows.Add(w);
            }
            return rows;
        }

        public static string BoundsText(int x, int y, int w, int h)
        {
            return string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3}", x, y, w, h);
        }

        // The saved place of the window, or false when there is none or it makes no sense.
        public static bool ParseBounds(string text, out int x, out int y, out int w, out int h)
        {
            x = y = w = h = 0;
            if (string.IsNullOrEmpty(text)) return false;
            string[] p = text.Split(',');
            if (p.Length != 4) return false;
            if (!int.TryParse(p[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out x) || !int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out y)) return false;
            if (!int.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out w) || !int.TryParse(p[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out h)) return false;
            return w >= 200 && h >= 150 && w <= 4000 && h <= 3000;
        }

        public static string Count(int n, string one, string many)
        {
            return n.ToString("N0", CultureInfo.InvariantCulture) + " " + (n == 1 ? one : many);
        }
    }
}
