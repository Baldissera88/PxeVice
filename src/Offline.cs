namespace PxeVice
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Data.SqlClient;
    using System.Globalization;
    using System.IO;
    using System.Net;
    using System.Net.Sockets;
    using System.Runtime.InteropServices;
    using System.Threading;

    // Whether a failed read failed because there is no connection (and not because of a sign-in or a permission).
    public static class ConnectionLoss
    {
        const int MaxDepth = 8;
        static readonly int[] SqlLost = { -2, 2, 53, 121, 258, 1231, 10053, 10054, 10060, 10061, 11001 };
        static readonly uint[] HResultLost = { 0x80070035u, 0x80070040u, 0x80070043u, 0x800704CFu, 0x800706BAu, 0x800706BFu };
        static readonly int[] Win32Lost = { 53, 64, 67, 1231, 1722, 1727 };

        public static bool Is(Exception ex)
        {
            for (int depth = 0; ex != null && depth < MaxDepth; depth++, ex = ex.InnerException)
            {
                if (ex is UnauthorizedAccessException || ex is System.Security.Authentication.AuthenticationException) return false;
                if (ex is SocketException || ex is TimeoutException) return true;
                WebException w = ex as WebException;
                if (w != null)
                {
                    if (w.Status == WebExceptionStatus.ProtocolError) return false;
                    if (LostStatus(w.Status)) return true;
                    continue;
                }
                SqlException sql = ex as SqlException;
                if (sql != null)
                {
                    foreach (SqlError e in sql.Errors) if (IsSqlNumber(e.Number)) return true;
                    if (IsSqlNumber(sql.Number)) return true;
                    return false;
                }
                System.Management.ManagementException mex = ex as System.Management.ManagementException;
                if (mex != null)
                {
                    if (Has(mex.Message, "RPC server is unavailable")) return true;
                    if (WmiDenied(mex)) return false;
                    continue;
                }
                COMException c = ex as COMException;
                if (c != null)
                {
                    if (c.ErrorCode == unchecked((int)0x80070005)) return false;
                    if (IsHResult(c.ErrorCode)) return true;
                    if (Has(c.Message, "RPC server is unavailable")) return true;
                    continue;
                }
                Win32Exception win = ex as Win32Exception;
                if (win != null)
                {
                    if (win.NativeErrorCode == 5) return false;
                    if (Array.IndexOf(Win32Lost, win.NativeErrorCode) >= 0) return true;
                }
                if (ex is IOException)
                {
                    int h = ex.HResult;
                    if (h == unchecked((int)0x80070005)) return false;
                    if (IsHResult(h)) return true;
                }
            }
            return false;
        }

        static bool WmiDenied(System.Management.ManagementException ex)
        {
            try { return ex.ErrorCode == System.Management.ManagementStatus.AccessDenied; }
            catch (Exception) { return false; }
        }

        // The numbers of the SQL errors that mean the server could not be reached or the link broke. A failed sign-in (18456)
        // and a database that cannot be opened (4060) are not among them.
        public static bool IsSqlNumber(int number)
        {
            return Array.IndexOf(SqlLost, number) >= 0;
        }

        public static bool IsHResult(int hresult)
        {
            return Array.IndexOf(HResultLost, unchecked((uint)hresult)) >= 0;
        }

        static bool LostStatus(WebExceptionStatus s)
        {
            switch (s)
            {
                case WebExceptionStatus.NameResolutionFailure:
                case WebExceptionStatus.ConnectFailure:
                case WebExceptionStatus.Timeout:
                case WebExceptionStatus.ProxyNameResolutionFailure:
                case WebExceptionStatus.ConnectionClosed:
                case WebExceptionStatus.ReceiveFailure:
                case WebExceptionStatus.SendFailure:
                case WebExceptionStatus.KeepAliveFailure:
                    return true;
            }
            return false;
        }

        static bool Has(string text, string part)
        {
            return text != null && text.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }

    // The state of reading one place: when it last worked, and whether the last try lost the connection.
    public sealed class ReadStatus
    {
        public readonly string Name;
        public DateTime LastGoodUtc = DateTime.MinValue, LastFailUtc = DateTime.MinValue;
        public bool Reading;
        public bool Offline;

        public ReadStatus(string name) { Name = name ?? ""; }

        public void Begin() { Reading = true; }

        public void Good(DateTime nowUtc)
        {
            LastGoodUtc = nowUtc;
            Offline = false;
            Reading = false;
        }

        public void Failed(Exception ex, DateTime nowUtc)
        {
            LastFailUtc = nowUtc;
            Offline = ConnectionLoss.Is(ex);
            Reading = false;
        }
    }

    // The read statuses of the window: the site (key "site") and SMSPXE.log on each server (key "log:<server>").
    public sealed class OfflineModel
    {
        public const string SiteKey = "site", LogPrefix = "log:";
        readonly Dictionary<string, ReadStatus> parts = new Dictionary<string, ReadStatus>(StringComparer.OrdinalIgnoreCase);
        readonly ReadStatus site = new ReadStatus("the site");

        public ReadStatus Site { get { return site; } }

        public bool SiteOffline { get { return site.Offline; } }

        public bool AnyOffline
        {
            get
            {
                if (site.Offline) return true;
                foreach (ReadStatus s in parts.Values) if (s.Offline) return true;
                return false;
            }
        }

        public bool Reading
        {
            get { return site.Reading; }
        }

        public void SiteBegin() { site.Begin(); }

        // The site was read (err null) or the read failed. Returns true when it failed because of the connection.
        public bool SiteRead(Exception err, DateTime nowUtc)
        {
            if (err == null) site.Good(nowUtc); else site.Failed(err, nowUtc);
            return site.Offline;
        }

        // After a good read of the site: which PXE servers were read, and which of them lost the connection.
        public void LogsRead(IEnumerable<string> all, ICollection<string> lost, DateTime nowUtc)
        {
            List<string> keep = new List<string>();
            foreach (string server in all ?? new string[0])
            {
                if (string.IsNullOrEmpty(server)) continue;
                string key = LogPrefix + server;
                keep.Add(key);
                ReadStatus s;
                if (!parts.TryGetValue(key, out s)) { s = new ReadStatus(server); parts[key] = s; }
                if (lost != null && lost.Contains(server))
                {
                    s.Offline = true;
                    s.LastFailUtc = nowUtc;
                }
                else s.Good(nowUtc);
            }
            foreach (string k in new List<string>(parts.Keys)) if (!keep.Exists(delegate (string x) { return string.Equals(x, k, StringComparison.OrdinalIgnoreCase); })) parts.Remove(k);
        }

        public void Clear()
        {
            site.Good(DateTime.MinValue);
            site.LastGoodUtc = DateTime.MinValue;
            parts.Clear();
        }

        // Every status that makes the line, the site first.
        public List<ReadStatus> All()
        {
            List<ReadStatus> l = new List<ReadStatus>();
            l.Add(site);
            List<string> keys = new List<string>(parts.Keys);
            keys.Sort(StringComparer.OrdinalIgnoreCase);
            foreach (string k in keys) l.Add(parts[k]);
            return l;
        }

        public string Line(DateTime nowUtc, TimeZoneInfo tz)
        {
            return OfflineText.Line(All(), nowUtc, tz);
        }
    }

    public static class OfflineText
    {
        public const string Retry = "Retry", Trying = "Trying again...";

        // "No connection - showing what was read at 10:42", or null when nothing is offline.
        public static string Line(IList<ReadStatus> all, DateTime nowUtc, TimeZoneInfo tz)
        {
            if (all == null) return null;
            if (tz == null) tz = TimeZoneInfo.Local;
            List<string> names = new List<string>();
            DateTime oldest = DateTime.MaxValue;
            foreach (ReadStatus s in all)
            {
                if (s == null || !s.Offline) continue;
                if (!names.Contains(s.Name)) names.Add(s.Name);
                if (s.LastGoodUtc < oldest) oldest = s.LastGoodUtc;
            }
            if (names.Count == 0) return null;
            string who = "No connection";
            // Named only when some of the places still answer: with everything down the line says it for all.
            if (all.Count > 1 && names.Count < all.Count)
            {
                if (names.Count == 1) who += " to " + names[0];
                else who += " to " + names.Count + " places";
            }
            if (oldest == DateTime.MaxValue || oldest <= DateTime.MinValue) return who + " - nothing has been read yet.";
            DateTime local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(oldest, DateTimeKind.Utc), tz);
            DateTime today = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc), tz);
            string hm = local.ToString("HH:mm", CultureInfo.InvariantCulture);
            if (local.Date == today.Date) return who + " - showing what was read at " + hm;
            return who + " - showing what was read on " + local.ToString("d MMM", CultureInfo.InvariantCulture) + " at " + hm;
        }
    }

    // At most one automatic retry per key in a time (the network watch asks before it reads again).
    public sealed class RetryGate
    {
        readonly TimeSpan every;
        readonly Dictionary<string, DateTime> last = new Dictionary<string, DateTime>();

        public RetryGate(TimeSpan every) { this.every = every; }

        public bool Allow(string key, DateTime nowUtc)
        {
            lock (last)
            {
                DateTime t;
                if (last.TryGetValue(key ?? "", out t) && nowUtc >= t && nowUtc - t < every) return false;
                last[key ?? ""] = nowUtc;
                return true;
            }
        }
    }

    public interface INetworkEvents { event EventHandler Up; }

    // Raises Back once, a little after the network comes back.
    public sealed class NetworkWatch : IDisposable
    {
        public event EventHandler Back;
        readonly INetworkEvents events;
        readonly TimeSpan debounce;
        Timer timer;
        readonly object gate = new object();
        bool disposed;

        public NetworkWatch(INetworkEvents events, TimeSpan debounce)
        {
            this.events = events;
            this.debounce = debounce;
            if (events != null) events.Up += OnUp;
        }

        void OnUp(object sender, EventArgs e)
        {
            lock (gate)
            {
                if (disposed) return;
                if (timer != null) timer.Dispose();
                timer = new Timer(Fire, null, debounce, TimeSpan.FromMilliseconds(-1));
            }
        }

        void Fire(object state)
        {
            EventHandler h;
            lock (gate) { if (disposed) return; h = Back; }
            if (h != null) { try { h(this, EventArgs.Empty); } catch (Exception) { } }
        }

        public void Dispose()
        {
            lock (gate)
            {
                disposed = true;
                if (timer != null) timer.Dispose();
                timer = null;
            }
            if (events != null) events.Up -= OnUp;
        }

        sealed class Never : INetworkEvents { public event EventHandler Up { add { } remove { } } }

        // The system's own events: the network became available, or an address changed while a network is there.
        sealed class Real : INetworkEvents
        {
            public event EventHandler Up;
            readonly global::System.Net.NetworkInformation.NetworkAvailabilityChangedEventHandler avail;
            readonly global::System.Net.NetworkInformation.NetworkAddressChangedEventHandler addr;

            public Real()
            {
                avail = delegate (object s, global::System.Net.NetworkInformation.NetworkAvailabilityEventArgs e) { if (e.IsAvailable) Raise(); };
                addr = delegate (object s, EventArgs e)
                {
                    bool on = false;
                    try { on = global::System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable(); } catch (Exception) { }
                    if (on) Raise();
                };
                global::System.Net.NetworkInformation.NetworkChange.NetworkAvailabilityChanged += avail;
                global::System.Net.NetworkInformation.NetworkChange.NetworkAddressChanged += addr;
            }

            void Raise()
            {
                EventHandler h = Up;
                if (h != null) { try { h(this, EventArgs.Empty); } catch (Exception) { } }
            }
        }

        public static INetworkEvents System()
        {
            try { return new Real(); }
            catch (Exception) { return new Never(); }
        }
    }
}
