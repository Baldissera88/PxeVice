namespace PxeVice.Tests
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.IO;
    using System.Net;
    using System.Net.Sockets;
    using System.Runtime.InteropServices;
    using System.Threading;

    // Lost connection, the Watch window rules, CSV and usage data.
    public static class OpsTests
    {
        static readonly DateTime Now = new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);

        public static void Run()
        {
            Loss();
            Status();
            Gate();
            Network();
            Alerts();
            Throttle();
            Hour();
            Options();
            Csv();
            UsageBasics();
            UsageEnvelope();
            UsageGateCases();
            UsageSending();
            UsageCrash();
            UsageNoNames();
        }

        sealed class HrException : IOException
        {
            public HrException(int hr) : base("failed") { HResult = hr; }
        }

        static void Loss()
        {
            T.Check(ConnectionLoss.Is(new SocketException()), "a socket error is a lost connection");
            T.Check(ConnectionLoss.Is(new TimeoutException()), "a time out is a lost connection");
            T.Check(ConnectionLoss.Is(new WebException("x", WebExceptionStatus.NameResolutionFailure)), "name resolution failure");
            T.Check(ConnectionLoss.Is(new WebException("x", WebExceptionStatus.ConnectFailure)), "connect failure");
            T.Check(!ConnectionLoss.Is(new WebException("x", WebExceptionStatus.ProtocolError)), "a refused request is not a lost connection");
            T.Check(!ConnectionLoss.Is(new UnauthorizedAccessException()), "access denied is not a lost connection");
            T.Check(!ConnectionLoss.Is(new InvalidOperationException("No SMS Provider")), "another error is not a lost connection");
            T.Check(!ConnectionLoss.Is(null), "no error is not a lost connection");
            T.Check(ConnectionLoss.Is(new Exception("outer", new SocketException())), "a lost connection inside another error");
            Exception deep = new SocketException();
            for (int i = 0; i < 9; i++) deep = new Exception("level " + i, deep);
            T.Check(!ConnectionLoss.Is(deep), "only 8 levels are walked");
            Exception sevenDeep = new SocketException();
            for (int i = 0; i < 7; i++) sevenDeep = new Exception("level " + i, sevenDeep);
            T.Check(ConnectionLoss.Is(sevenDeep), "8 levels are walked");
            T.Check(!ConnectionLoss.Is(new Exception("outer", new UnauthorizedAccessException("denied", new SocketException()))), "access denied wins over what is below it");

            foreach (int n in new int[] { -2, 2, 53, 121, 258, 1231, 10053, 10054, 10060, 10061, 11001 })
                T.Check(ConnectionLoss.IsSqlNumber(n), "SQL error " + n + " is a lost connection");
            foreach (int n in new int[] { 18456, 4060, 0, 208, 229, 547 })
                T.Check(!ConnectionLoss.IsSqlNumber(n), "SQL error " + n + " is not a lost connection");

            foreach (int hr in new int[] { unchecked((int)0x80070035), unchecked((int)0x80070040), unchecked((int)0x80070043), unchecked((int)0x800704CF) })
                T.Check(ConnectionLoss.Is(new HrException(hr)), "network file error " + hr.ToString("X8"));
            T.Check(!ConnectionLoss.Is(new HrException(unchecked((int)0x80070005))), "an IO access denied is not a lost connection");
            T.Check(!ConnectionLoss.Is(new HrException(unchecked((int)0x80070002))), "a missing file is not a lost connection");
            T.Check(ConnectionLoss.Is(new COMException("x", unchecked((int)0x800706BA))), "RPC server unavailable");
            T.Check(ConnectionLoss.Is(new COMException("x", unchecked((int)0x800706BF))), "RPC call failed");
            T.Check(!ConnectionLoss.Is(new COMException("x", unchecked((int)0x80070005))), "COM access denied");
            T.Check(ConnectionLoss.Is(new System.Management.ManagementException("The RPC server is unavailable.")), "WMI says the RPC server is unavailable");
            T.Check(!ConnectionLoss.Is(new System.Management.ManagementException("Invalid class")), "another WMI error");
            T.Check(ConnectionLoss.Is(new Win32Exception(53)), "network path not found");
            T.Check(!ConnectionLoss.Is(new Win32Exception(5)), "Win32 access denied");
        }

        static void Status()
        {
            TimeZoneInfo utc = TimeZoneInfo.Utc;
            OfflineModel m = new OfflineModel();
            T.Check(m.Line(Now, utc) == null, "nothing is offline at the start");
            m.SiteRead(null, Now.AddMinutes(-90));
            T.Check(m.Line(Now, utc) == null, "a good read says nothing");
            bool lost = m.SiteRead(new SocketException(), Now.AddMinutes(-1));
            T.Check(lost && m.SiteOffline, "a lost connection sets the site offline");
            T.Equal("No connection - showing what was read at 10:30", m.Line(Now, utc), "the offline line");
            T.Equal("No connection - showing what was read on 15 Dec at 10:30", m.Line(Now.AddDays(1), utc), "the line on another day");
            m.SiteRead(new UnauthorizedAccessException(), Now);
            T.Check(!m.SiteOffline && m.Line(Now, utc) == null, "another failure is not offline");
            m.SiteRead(null, Now);
            T.Check(!m.SiteOffline, "a good read ends it");

            OfflineModel n = new OfflineModel();
            n.SiteRead(new SocketException(), Now);
            T.Equal("No connection - nothing has been read yet.", n.Line(Now, utc), "nothing read yet");

            OfflineModel logs = new OfflineModel();
            logs.SiteRead(null, Now.AddMinutes(-5));
            logs.LogsRead(new string[] { "DP01", "DP02" }, new List<string>(), Now.AddMinutes(-5));
            logs.LogsRead(new string[] { "DP01", "DP02" }, new List<string> { "DP02" }, Now);
            T.Check(logs.AnyOffline && !logs.SiteOffline, "a PXE point can be offline while the site is not");
            T.Equal("No connection to DP02 - showing what was read at 11:55", logs.Line(Now, utc), "the line names the PXE point");
            logs.LogsRead(new string[] { "DP01", "DP02" }, new List<string> { "DP01", "DP02" }, Now);
            T.Equal("No connection to 2 places - showing what was read at 11:55", logs.Line(Now, utc), "the line counts the places");
            logs.LogsRead(new string[] { "DP01", "DP02" }, new List<string>(), Now);
            T.Check(logs.Line(Now, utc) == null, "the PXE points are back");
            T.Equal(3, logs.All().Count, "the site and two PXE points");
            logs.LogsRead(new string[] { "DP01" }, null, Now);
            T.Equal(2, logs.All().Count, "a PXE point that is gone is dropped");
        }

        static void Gate()
        {
            RetryGate g = new RetryGate(TimeSpan.FromSeconds(10));
            T.Check(g.Allow("a", Now), "the first retry is allowed");
            T.Check(!g.Allow("a", Now.AddSeconds(9)), "a second retry within 10 seconds is not");
            T.Check(g.Allow("a", Now.AddSeconds(10)), "after 10 seconds it is");
            T.Check(g.Allow("b", Now.AddSeconds(10)), "each key has its own time");
            T.Check(g.Allow("a", Now.AddMinutes(-1)), "a clock that went back does not block");
        }

        sealed class FakeNetwork : INetworkEvents
        {
            public event EventHandler Up;
            public void Raise() { if (Up != null) Up(this, EventArgs.Empty); }
            public bool Hooked { get { return Up != null; } }
        }

        static void Network()
        {
            FakeNetwork f = new FakeNetwork();
            int fired = 0;
            ManualResetEvent done = new ManualResetEvent(false);
            using (NetworkWatch w = new NetworkWatch(f, TimeSpan.FromMilliseconds(40)))
            {
                w.Back += delegate { Interlocked.Increment(ref fired); done.Set(); };
                f.Raise(); f.Raise(); f.Raise();
                T.Check(done.WaitOne(2000), "the network watch tells when the network is back");
                Thread.Sleep(150);
                T.Equal(1, fired, "three events in a row give one call");
            }
            T.Check(!f.Hooked, "the network watch lets go of the events");
        }

        static PxeRequest Boot(string server, int minutesAgo, bool served, string mac, string netbios)
        {
            PxeRequest r = new PxeRequest();
            r.Server = server;
            r.Thread = "t" + minutesAgo;
            r.Utc = Now.AddMinutes(-minutesAgo);
            r.MacAddress = mac;
            r.Netbios = netbios;
            if (served) r.OfferId = "P0120006"; else r.NotServiced = true;
            return r;
        }

        static void Alerts()
        {
            WatchOptions o = new WatchOptions();
            BootAlerts a = new BootAlerts();
            PxeRequest old = Boot("DP01", 30, false, "00:11:22:33:44:55", null);
            BootNews n = a.Next(new List<PxeRequest> { old }, null, o, null);
            T.Check(n.Boots == 0 && n.Alerts.Count == 0, "the first read is the starting point");
            PxeRequest fresh = Boot("DP01", 1, false, "00:11:22:33:44:66", "PC-A1");
            n = a.Next(new List<PxeRequest> { fresh, old }, null, o, null);
            T.Check(n.Boots == 1 && n.NotServiced == 1 && n.Alerts.Count == 1, "a new PXE boot that was not serviced alerts");
            T.Equal(WatchKinds.NotServiced, n.Alerts[0].Kind, "alert kind");
            T.Check(n.Alerts[0].Text.StartsWith("PC-A1 on DP01"), "the alert names the machine and the server");
            n = a.Next(new List<PxeRequest> { fresh, old }, null, o, null);
            T.Check(n.Boots == 0, "each PXE boot counts once");

            PxeRequest served = Boot("DP02", 0, true, "00:11:22:33:44:77", null);
            n = a.Next(new List<PxeRequest> { served, fresh, old }, null, o, null);
            T.Check(n.Boots == 1 && n.Served == 1 && n.Alerts.Count == 0, "a served PXE boot counts, but does not alert by default");
            o.NotifyServed = true;
            PxeRequest served2 = Boot("DP02", 0, true, "00:11:22:33:44:88", null);
            n = a.Next(new List<PxeRequest> { served2, served, fresh, old }, null, o, null);
            T.Check(n.Alerts.Count == 1 && n.Alerts[0].Kind == WatchKinds.Served, "a served PXE boot alerts when asked");
            T.Check(n.Alerts[0].Text.StartsWith("00:11:22:33:44:88 on DP02"), "a machine without a name shows its MAC address");

            o.Notify = false;
            PxeRequest bad = Boot("DP01", 0, false, "00:11:22:33:44:99", null);
            n = a.Next(new List<PxeRequest> { bad, served2, served, fresh, old }, null, o, null);
            T.Check(n.Boots == 1 && n.Alerts.Count == 0, "not serviced alerts can be turned off");

            // A machine that was reset and is awaited alerts whatever the options say.
            AwaitedMachine aw = new AwaitedMachine();
            aw.Name = "PC-HR-042";
            aw.Mac = "F8:75:A4:0B:7E:21";
            aw.Since = Now.AddMinutes(-10);
            PxeRequest mine = Boot("DP01", 0, true, "F8:75:A4:0B:7E:21", "PC-HR-042");
            mine.Thread = "mine";
            o.NotifyServed = false;
            n = a.Next(new List<PxeRequest> { mine, bad }, new List<AwaitedMachine> { aw }, o, null);
            T.Check(n.Alerts.Count == 1 && n.Alerts[0].Kind == WatchKinds.Awaited, "an awaited machine alerts");
            T.Check(n.Alerts[0].Title.StartsWith("PC-HR-042"), "the awaited alert names the machine");
            T.Check(!aw.Matches(Boot("DP01", 20, true, "F8:75:A4:0B:7E:21", null)), "a boot before the reset is not the awaited one");

            // A PXE boot with no answer yet is counted when the log has its answer.
            BootAlerts b = new BootAlerts();
            b.Next(new List<PxeRequest>(), null, new WatchOptions(), null);
            PxeRequest open = new PxeRequest();
            open.Server = "DP01"; open.Thread = "z"; open.Utc = Now; open.MacAddress = "AA:BB:CC:DD:EE:FF";
            n = b.Next(new List<PxeRequest> { open }, null, new WatchOptions(), null);
            T.Check(n.Boots == 0, "a PXE boot with no answer yet is not counted");
            open.NotServiced = true;
            n = b.Next(new List<PxeRequest> { open }, null, new WatchOptions(), null);
            T.Check(n.Boots == 1 && n.Alerts.Count == 1, "it is counted when it has an answer");
            b.Reset();
            n = b.Next(new List<PxeRequest> { open }, null, new WatchOptions(), null);
            T.Check(n.Boots == 0, "after Reset the next read is a starting point again");
        }

        static void Throttle()
        {
            AlertThrottle t = new AlertThrottle();
            AlertDecision d = t.Offer(Now, "k", "One", "first");
            T.Check(d.Show && d.Text == "first", "the first alert shows");
            d = t.Offer(Now.AddSeconds(2), "k", "Two", "second");
            T.Check(!d.Show && t.Held == 1, "the next one is held");
            t.Offer(Now.AddSeconds(3), "k", "Three", "third");
            t.Offer(Now.AddSeconds(4), "k", "Four", "fourth");
            T.Check(!t.Tick(Now.AddSeconds(9)).Show, "nothing is shown before the 10 seconds are over");
            d = t.Tick(Now.AddSeconds(10));
            T.Check(d.Show && d.Text == "second and 2 more" && d.Title == "Two", "the held alerts come as the first and 'and N more'");
            T.Check(t.Held == 0, "nothing is held after that");
            d = t.Offer(Now.AddSeconds(15), "k", "Five", "fifth");
            T.Check(!d.Show, "the gap starts again after a held alert");
            d = t.Tick(Now.AddSeconds(20));
            T.Check(d.Show && d.Text == "fifth", "a single held alert has no 'and more'");
        }

        static void Hour()
        {
            List<PxeRequest> l = new List<PxeRequest>();
            l.Add(Boot("DP01", 0, true, "a", null));
            l.Add(Boot("DP01", 0, false, "b", null));
            l.Add(Boot("DP01", 59, false, "c", null));
            l.Add(Boot("DP01", 60, false, "d", null));
            l.Add(Boot("DP01", -5, false, "e", null));
            PxeRequest open = new PxeRequest(); open.Utc = Now; open.Server = "DP01";
            l.Add(open);
            HourBars h = WatchData.Hour(l, Now);
            T.Equal(60, h.Served.Length, "60 bars");
            T.Equal(1, h.Served[59], "the newest bar holds the served boot");
            T.Equal(1, h.NotServiced[59], "and the one not serviced");
            T.Equal(1, h.NotServiced[0], "a boot 59 minutes ago is the oldest bar");
            T.Equal(3, h.Total, "boots older than an hour, in the future or without an answer are left out");
            T.Equal(2, h.Peak, "the peak");
            T.Equal(0, WatchData.Hour(null, Now).Total, "no boots");

            List<WatchRow> rows = WatchData.Newest(l, 2, null);
            T.Equal(2, rows.Count, "the newest two");
            T.Check(rows[0].Utc >= rows[1].Utc, "newest first");
            T.Equal(0, WatchData.Newest(null, 5, null).Count, "no rows from nothing");
            T.Equal("1 PXE boot", WatchData.Count(1, "PXE boot", "PXE boots"), "count text one");
            T.Equal("1,234 PXE boots".Replace(",", ""), WatchData.Count(1234, "PXE boot", "PXE boots").Replace(",", ""), "count text many");
        }

        static void Options()
        {
            T.Check(WatchWindowRule.StopsWatch(true, false, true), "closing the window stops the Watch it turned on");
            T.Check(!WatchWindowRule.StopsWatch(true, false, false), "closing the window keeps Watch that was on before, such as the follow-up of a reset");
            T.Check(!WatchWindowRule.StopsWatch(true, true, true), "the tray keeps Watch on");
            T.Check(!WatchWindowRule.StopsWatch(false, false, true), "Watch that is already off stays off");
            MemorySettingStore s = new MemorySettingStore();
            WatchOptions o = WatchOptions.Load(s);
            T.Check(o.Notify && !o.NotifyServed && !o.Sound && !o.Tray && o.Rows == 8, "Watch defaults");
            s.Set("WatchNotify", "0"); s.Set("WatchNotifyServed", "1"); s.Set("WatchSound", "true"); s.Set("WatchTray", "1"); s.Set("WatchRows", "12");
            o = WatchOptions.Load(s);
            T.Check(!o.Notify && o.NotifyServed && o.Sound && o.Tray && o.Rows == 12, "Watch settings are read");
            s.Set("WatchRows", "1");
            T.Equal(3, WatchOptions.Load(s).Rows, "rows are at least 3");
            s.Set("WatchRows", "99");
            T.Equal(20, WatchOptions.Load(s).Rows, "rows are at most 20");
            s.Set("WatchRows", "many");
            T.Equal(8, WatchOptions.Load(s).Rows, "rows that are not a number give the default");
            s.Set("WatchNotify", "maybe");
            T.Check(WatchOptions.Load(s).Notify, "junk gives the default");
            int x, y, w, h;
            T.Check(WatchData.ParseBounds(WatchData.BoundsText(10, 20, 560, 440), out x, out y, out w, out h) && x == 10 && y == 20 && w == 560 && h == 440, "bounds round trip");
            T.Check(!WatchData.ParseBounds("1,2,3", out x, out y, out w, out h), "bounds need four numbers");
            T.Check(!WatchData.ParseBounds("1,2,50,50", out x, out y, out w, out h), "a tiny window is not kept");
            T.Check(!WatchData.ParseBounds(null, out x, out y, out w, out h), "no bounds");
        }

        static void Csv()
        {
            T.Equal("abc", Report.CsvField("abc"), "plain field");
            T.Equal("", Report.CsvField(null), "null field");
            T.Equal("\"a,b\"", Report.CsvField("a,b"), "comma is quoted");
            T.Equal("\"a\"\"b\"", Report.CsvField("a\"b"), "quote is doubled");
            T.Equal("'=1+1", Report.CsvField("=1+1"), "a formula gets an apostrophe");
            T.Equal("'+1", Report.CsvField("+1"), "plus");
            T.Equal("'-1", Report.CsvField("-1"), "minus");
            T.Equal("'@SUM(A1)", Report.CsvField("@SUM(A1)"), "at");
            T.Equal("'\tx", Report.CsvField("\tx"), "tab");
            T.Equal("\"'\rx\"", Report.CsvField("\rx"), "carriage return gets an apostrophe and quotes");
            T.Equal("\"'=a,b\"", Report.CsvField("=a,b"), "a formula with a comma is guarded and quoted");
            T.Equal("a=b", Report.CsvField("a=b"), "an equals sign inside is left alone");

            SiteData d = Engine.Read(new DemoSite(Now), new PxeLogStore());
            string csv = Report.MachinesCsv(d.Machines, Now);
            string[] lines = csv.Split(new string[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries);
            T.Equal("Name,Kind,MAC addresses,SMBIOS GUID,Last PXE boot,Result,Flags,Unknown records,Deployment", lines[0], "machines CSV header");
            T.Equal(d.Machines.Count + 1, lines.Length, "a row for each machine");
            T.Check(csv.Contains("PC-HR-042,Device,F8:75:A4:0B:7E:21"), "a machine row");
            T.Check(csv.EndsWith("\r\n"), "rows end with CR LF");

            Machine evil = new Machine();
            evil.Key = "mac:AA";
            DeviceRecord rec = new DeviceRecord();
            rec.Name = "=HYPERLINK(\"http://x\")";
            rec.Client = true;
            evil.Devices.Add(rec);
            string ev = Report.MachinesCsv(new List<Machine> { evil }, Now);
            T.Check(ev.Contains("\"'=HYPERLINK("), "a machine name that is a formula is guarded");
            T.Check(!ev.Contains("\r\n=") && !ev.Contains(",="), "no cell starts with =");

            List<PxeRequest> reqs = new List<PxeRequest> { Boot("DP01", 1, false, "00:11:22:33:44:55", "=cmd|' /C calc'!A0") };
            string rc = Report.RequestsCsv(reqs, null);
            T.Check(rc.Contains(",'=cmd|"), "a NetBIOS name that is a formula is guarded in the PXE boots CSV");
            T.Equal("", Report.MachinesCsv(null, Now).Substring(Report.MachinesCsv(null, Now).IndexOf("\r\n") + 2), "no machines, only the header");
        }

        // ---------- usage data ----------

        static readonly ConnectionInfo Info = ConnectionInfo.Parse("InstrumentationKey=11111111-2222-3333-4444-555555555555;IngestionEndpoint=https://example.invalid/");

        static UsageData NewData(MemorySettingStore s, Dictionary<string, string> reg, List<string> posted, Func<DateTime> clock)
        {
            UsageData u = new UsageData(s, delegate (string p, string n) { string v; return reg.TryGetValue(p + "|" + n, out v) ? v : null; }, Info, clock);
            u.Post = delegate (string url, string body) { posted.Add(body); return true; };
            u.Env = delegate
            {
                UsageEnvironment e = new UsageEnvironment();
                e.Version = "3.0.0"; e.WindowsBuild = "26100"; e.WindowsVersion = "24H2"; e.DotNetRelease = "533320"; e.Theme = "Vice"; e.Language = "en-US";
                e.InstallType = "msi"; e.Layout = "new"; e.Account = "own"; e.PxePoints = "2-5"; e.Sites = "1";
                return e;
            };
            return u;
        }

        static void UsageBasics()
        {
            MemorySettingStore s = new MemorySettingStore();
            Dictionary<string, string> reg = new Dictionary<string, string>();
            List<string> posted = new List<string>();
            DateTime clock = new DateTime(2026, 12, 15, 10, 0, 0);
            UsageData u = NewData(s, reg, posted, delegate { return clock; });
            T.Check(u.Available, "the connection string is usable");
            T.Check(!u.IsOn, "usage data is off by default");
            T.Check(u.NeedsQuestion, "it is asked when nobody answered");
            u.Count("reset");
            T.Equal(0, u.Counted("reset"), "nothing is counted while it is off");
            // Looking at What is sent while it is off writes nothing.
            string pid; bool ptoday;
            u.Preview(DateTime.UtcNow, out pid, out ptoday);
            T.Check(s.Get("UsageDay") == null && s.Get("UsageCounts") == null && s.Get("UsagePending") == null && s.Get("UsageId") == null, "the What is sent page writes nothing while usage data is off");
            u.SetOn(true);
            u.SetOn(false);
            u.Preview(DateTime.UtcNow, out pid, out ptoday);
            T.Check(s.Get("UsageDay") == null && s.Get("UsageCounts") == null && s.Get("UsageId") == null, "nor after it was turned off again");
            T.Check(!u.SendPending(DateTime.UtcNow) && posted.Count == 0, "nothing is sent while it is off");
            u.SetOn(true);
            T.Check(u.IsOn && !u.NeedsQuestion, "turned on");
            T.Equal("1", s.Get("UsageData"), "the choice is kept as 1");
            T.Check(!string.IsNullOrEmpty(u.InstallId), "an install ID is made");
            u.Count("reset"); u.Count("reset"); u.Count("start"); u.Count("nonsense");
            T.Equal(2, u.Counted("reset"), "counted");
            T.Equal(1, u.Counted("starts"), "start counts as starts");
            T.Equal(0, u.Counted("nonsense"), "a name that is not on the list is not counted");
            u.SetOn(false);
            T.Equal("0", s.Get("UsageData"), "No is kept as 0");
            T.Check(s.Get("UsageId") == null && s.Get("UsageCounts") == null, "turning it off deletes the ID and the counts");
            T.Check(!u.NeedsQuestion && !u.IsOn, "it is not asked again after No");

            // The policy.
            reg["HKLM\\SOFTWARE\\Policies\\PxeVice|DisableUsageData"] = "1";
            MemorySettingStore s2 = new MemorySettingStore();
            UsageData p = NewData(s2, reg, posted, delegate { return clock; });
            T.Check(p.PolicyOff && !p.NeedsQuestion, "the policy stops the question");
            p.SetOn(true);
            T.Check(!p.IsOn && s2.Get("UsageData") == null, "the policy stops turning it on");
            s2.Set("UsageData", "1");
            T.Check(!p.IsOn, "the policy beats a saved yes");
            p.Count("reset");
            T.Equal(0, p.Counted("reset"), "the policy stops counting");
            reg["HKLM\\SOFTWARE\\Policies\\PxeVice|DisableUsageData"] = "0";
            T.Check(!new UsageData(s2, delegate (string a, string b) { string v; return reg.TryGetValue(a + "|" + b, out v) ? v : null; }, Info, null).PolicyOff, "policy value 0 is not off");

            T.Equal("0", UsageNames.Range(0), "range 0");
            T.Equal("1", UsageNames.Range(1), "range 1");
            T.Equal("2-5", UsageNames.Range(2), "range 2");
            T.Equal("2-5", UsageNames.Range(5), "range 5");
            T.Equal("6-20", UsageNames.Range(6), "range 6");
            T.Equal("6-20", UsageNames.Range(20), "range 20");
            T.Equal("21+", UsageNames.Range(21), "range 21");
            T.Check(ConnectionInfo.Parse(ConnectionInfo.BuildString) != null, "the build has a connection string");
            T.Check(ConnectionInfo.Parse("InstrumentationKey=11111111-2222-3333-4444-555555555555;IngestionEndpoint=http://x/") == null, "an endpoint that is not HTTPS is refused");
            T.Check(ConnectionInfo.Parse("") == null && ConnectionInfo.Parse("InstrumentationKey=nope") == null, "no usable key");
            T.Check(UsageNames.IsCounter("export_csv") && UsageNames.IsCounter("offline_retry") && UsageNames.IsCounter("watch_window"), "the new counters are on the list");
        }

        static void UsageEnvelope()
        {
            MemorySettingStore s = new MemorySettingStore();
            Dictionary<string, string> reg = new Dictionary<string, string>();
            List<string> posted = new List<string>();
            DateTime clock = new DateTime(2026, 12, 15, 10, 0, 0);
            UsageData u = NewData(s, reg, posted, delegate { return clock; });
            u.SetOn(true);
            u.Count("starts");
            u.Count("watch");
            string id; bool today;
            string json = u.Preview(DateTime.UtcNow, out id, out today);
            T.Check(today, "the first preview is today so far");
            T.Check(json.Contains("\"ai.cloud.roleInstance\": \"PxeVice\""), "the role instance is PxeVice");
            T.Check(json.Contains("\"ai.internal.sdkVersion\": \"pxevice:3.0.0\""), "the SDK tag");
            T.Check(json.Contains("\"name\": \"DailyUsage\""), "the event is DailyUsage");
            foreach (string p in new string[] { "version", "day", "windowsBuild", "windowsVersion", "dotnetRelease", "theme", "uiLanguage", "installType", "layout", "account", "pxePoints", "sites" })
                T.Check(json.Contains("\"" + p + "\":"), "property " + p + " is sent");
            foreach (string said in new string[] { "language of Windows", ".NET release", "MSI", "install ID", "Windows build", "theme", "layout", "service account", "crash" })
                T.Check(UsageText.What.Contains(said), "the text about what is sent names: " + said);
            T.Check(json.Contains("\"layout\": \"new\"") && json.Contains("\"account\": \"own\"") && json.Contains("\"pxePoints\": \"2-5\"") && json.Contains("\"sites\": \"1\""), "the PxeVice properties");
            T.Check(!json.Contains("\"exception\"") && !json.Contains("\"frames\""), "exception and frames are only on a Crash");
            T.Check(json.Contains("\"starts\": 1") && json.Contains("\"watch\": 1"), "the counts");

            // Every key in the message is on the allowed lists.
            List<string> keys = KeysOf(json);
            List<string> allowed = new List<string>();
            allowed.AddRange(UsageNames.Properties);
            allowed.AddRange(UsageNames.Tags);
            allowed.AddRange(UsageNames.Counters);
            allowed.AddRange(new string[] { "name", "time", "iKey", "tags", "data", "baseType", "baseData", "ver", "properties", "measurements" });
            foreach (string k in keys) T.Check(allowed.Contains(k), "key '" + k + "' is allowed");
            T.Check(!json.Contains("TrackVice") && !json.Contains("LogVice"), "no other Vice tool in the message");

            // Characters outside the allowed ones are replaced.
            UsageEnvironment evil = new UsageEnvironment();
            evil.Version = "3.0.0"; evil.Theme = "a b\\c\"d";
            string raw = UsageJson.Envelope(Info, "DailyUsage", Now, "id", "2026-12-15", evil, null, null);
            T.Check(raw.Contains("\"theme\":\"a_b_c_d\""), "odd characters become underscores");
            T.Equal("[a,b]", UsageJson.JoinArray(new List<string> { "a", "b" }), "joined array");
        }

        static List<string> KeysOf(string json)
        {
            List<string> keys = new List<string>();
            bool inStr = false;
            int start = 0;
            for (int i = 0; i < json.Length; i++)
            {
                char c = json[i];
                if (inStr)
                {
                    if (c == '\\') { i++; continue; }
                    if (c == '"')
                    {
                        inStr = false;
                        int j = i + 1;
                        while (j < json.Length && json[j] == ' ') j++;
                        if (j < json.Length && json[j] == ':') keys.Add(json.Substring(start, i - start));
                    }
                }
                else if (c == '"') { inStr = true; start = i + 1; }
            }
            return keys;
        }

        static void UsageGateCases()
        {
            DeviceContext c = new DeviceContext();
            T.Check(UsageGate.Reason(c, false) != null, "no window, nothing is sent");
            c.Window = true;
            T.Check(UsageGate.Reason(c, false) == null, "the window may send");
            T.Check(UsageGate.Reason(c, true) != null, "the demo never sends");
            foreach (string what in new string[] { "Screenshot", "WinPE", "System", "Oobe", "TaskSequence" })
            {
                DeviceContext x = new DeviceContext();
                x.Window = true;
                typeof(DeviceContext).GetField(what).SetValue(x, true);
                T.Check(UsageGate.Reason(x, false) != null, what + " stops usage data");
            }
            DeviceContext pol = new DeviceContext();
            pol.Window = true;
            pol.Policy = true;
            T.Check(UsageGate.Reason(pol, false) == null, "the update check policy does not stop usage data");

            // The data itself obeys the gate.
            MemorySettingStore s = new MemorySettingStore();
            List<string> posted = new List<string>();
            DateTime clock = new DateTime(2026, 12, 15, 10, 0, 0);
            UsageData u = NewData(s, new Dictionary<string, string>(), posted, delegate { return clock; });
            u.SetOn(true);
            string why = "Not while a task sequence runs on this device.";
            u.Gate = delegate { return why; };
            u.Count("reset");
            T.Equal(0, u.Counted("reset"), "a closed gate stops counting");
            clock = clock.AddDays(1);
            T.Check(!u.SendPending(DateTime.UtcNow) && posted.Count == 0, "a closed gate stops sending");
            u.RecordCrash(new InvalidOperationException("x"));
            T.Check(s.Get("UsagePendingCrash") == null, "a closed gate stops recording a crash");
            u.Gate = null;
            u.Count("reset");
            T.Equal(1, u.Counted("reset"), "an open gate counts");
        }

        static void UsageSending()
        {
            MemorySettingStore s = new MemorySettingStore();
            List<string> posted = new List<string>();
            DateTime clock = new DateTime(2026, 12, 15, 10, 0, 0);
            UsageData u = NewData(s, new Dictionary<string, string>(), posted, delegate { return clock; });
            u.SetOn(true);
            u.Count("starts");
            T.Check(u.SendPending(clock) && posted.Count == 0, "today is not sent: it is not over");
            clock = clock.AddDays(1);
            u.Count("starts");
            T.Equal(1, u.PendingDays().Count, "yesterday waits to be sent");
            T.Check(u.SendPending(clock), "the day is sent");
            T.Equal(1, posted.Count, "one message");
            T.Check(posted[0].StartsWith("[") && posted[0].Contains("\"day\":\"2026-12-15\""), "it holds yesterday");
            T.Check(!posted[0].Contains("\"day\":\"2026-12-16\""), "and not today");
            T.Check(u.SendPending(clock) && posted.Count == 1, "once a day: nothing more to send");
            T.Equal(0, u.PendingDays().Count, "nothing waits");

            // A failed send keeps the day, and days older than 7 are dropped.
            MemorySettingStore s2 = new MemorySettingStore();
            DateTime c2 = new DateTime(2026, 12, 1, 10, 0, 0);
            UsageData f = NewData(s2, new Dictionary<string, string>(), new List<string>(), delegate { return c2; });
            f.Post = delegate { return false; };
            f.SetOn(true);
            f.Count("starts");
            c2 = c2.AddDays(1);
            f.Count("starts");
            T.Check(!f.SendPending(DateTime.UtcNow), "a failed send is not done");
            T.Equal(1, f.PendingDays().Count, "the day stays");
            c2 = c2.AddDays(9);
            f.Load();
            T.Equal(0, f.PendingDays().Count, "days older than 7 are dropped");

            // Counts survive a restart.
            MemorySettingStore s3 = new MemorySettingStore();
            DateTime c3 = new DateTime(2026, 12, 15, 10, 0, 0);
            UsageData a = NewData(s3, new Dictionary<string, string>(), new List<string>(), delegate { return c3; });
            a.SetOn(true);
            a.Count("health"); a.Count("health");
            a.Flush();
            UsageData b = NewData(s3, new Dictionary<string, string>(), new List<string>(), delegate { return c3; });
            b.Load();
            T.Equal(2, b.Counted("health"), "counts are kept");
            T.Equal("health=2", UsageData.EncodeCounts(new Dictionary<string, int> { { "health", 2 }, { "zzz", 5 }, { "reset", 0 } }), "encoding keeps only known counters above 0");
            T.Equal(1, UsageData.DecodeCounts("health=2;zzz=1;reset=x").Count, "decoding skips junk");
        }

        static void UsageCrash()
        {
            Exception ex = null;
            try { throw new InvalidOperationException("PC-HR-042 could not be read from CM01 as ada"); }
            catch (Exception e) { ex = e; }
            string text = UsageData.CrashText(ex);
            T.Check(text.StartsWith("System.InvalidOperationException"), "the type of the exception");
            T.Check(!text.Contains("PC-HR-042") && !text.Contains("CM01") && !text.Contains("ada") && !text.Contains("could not"), "no message in a crash");
            T.Check(!text.Contains(".cs") && !text.Contains("\\") && !text.Contains(" "), "no file path or line text in a crash");
            string[] parts = text.Split('|');
            T.Check(parts.Length <= 9, "at most 8 frames");
            for (int i = 1; i < parts.Length; i++) T.Check(parts[i].StartsWith("PxeVice."), "only PxeVice frames");

            MemorySettingStore s = new MemorySettingStore();
            List<string> posted = new List<string>();
            DateTime clock = new DateTime(2026, 12, 15, 10, 0, 0);
            UsageData u = NewData(s, new Dictionary<string, string>(), posted, delegate { return clock; });
            u.RecordCrash(ex);
            T.Check(s.Get("UsagePendingCrash") == null, "a crash is not kept while usage data is off");
            u.SetOn(true);
            u.RecordCrash(ex);
            T.Check(s.Get("UsagePendingCrash") != null, "a crash is kept when it is on");
            T.Check(u.SendPending(DateTime.UtcNow) && posted.Count == 1, "the crash is sent");
            T.Check(posted[0].Contains("\"name\":\"Crash\"") && posted[0].Contains("\"exception\":\"System.InvalidOperationException\""), "a Crash event with the type");
            T.Check(!posted[0].Contains("PC-HR-042") && !posted[0].Contains("CM01"), "no machine or server in a crash message");
            T.Check(s.Get("UsagePendingCrash") == null, "the crash is gone after it was sent");
        }

        // Nothing of the demo site may reach a message.
        static void UsageNoNames()
        {
            DemoSite site = new DemoSite(Now);
            SiteData d = Engine.Read(site, new PxeLogStore());
            List<string> secrets = new List<string>();
            foreach (Machine m in d.Machines)
            {
                if (!m.Name.StartsWith("Unknown")) secrets.Add(m.Name);
                secrets.AddRange(m.AllMacs);
                if (m.SmbiosGuid != null) secrets.Add(m.SmbiosGuid);
            }
            foreach (PxeRequest r in d.Requests) { secrets.Add(r.Server); if (r.MacAddress != null) secrets.Add(r.MacAddress); if (r.SmbiosGuid != null) secrets.Add(r.SmbiosGuid); }
            SiteInfo info = site.Info;
            secrets.AddRange(new string[] { info.SiteServer, info.SqlServer, info.Database, info.SiteCode, "contoso", "DP01", "CM01", Environment.UserName, Environment.MachineName, "ada" });
            secrets.RemoveAll(delegate (string x) { return string.IsNullOrEmpty(x) || x.Length < 3; });
            T.Check(secrets.Count > 20, "the demo gives a list of names to look for");

            MemorySettingStore s = new MemorySettingStore();
            List<string> posted = new List<string>();
            DateTime clock = new DateTime(2026, 12, 15, 10, 0, 0);
            UsageData u = NewData(s, new Dictionary<string, string>(), posted, delegate { return clock; });
            u.SetOn(true);
            foreach (string name in UsageNames.Counters) u.Count(name);
            u.RecordCrash(new InvalidOperationException(string.Join(" ", secrets.ToArray())));
            string id; bool today;
            string preview = u.Preview(DateTime.UtcNow, out id, out today);
            clock = clock.AddDays(1);
            u.Count("starts");
            u.SendPending(DateTime.UtcNow);
            T.Check(posted.Count == 1, "a message was sent");
            string all = preview + posted[0] + string.Join(" ", s.Values.Values);
            foreach (string secret in secrets)
                T.Check(all.IndexOf(secret, StringComparison.OrdinalIgnoreCase) < 0, "'" + secret + "' is not in any message or stored value");
            // The role instance and the install ID are the only identifiers, and the ID is random.
            T.Check(u.InstallId != null && u.InstallId.Length == 36, "the install ID is a random GUID");
        }
    }
}
