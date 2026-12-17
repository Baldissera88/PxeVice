namespace PxeVice
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Net;
    using System.Security.Cryptography;
    using System.Text;
    using System.Text.RegularExpressions;
    using System.Threading;
    using Microsoft.Win32;

    // What GitHub says about the latest release of PxeVice.
    public sealed class UpdateInfo
    {
        public string Latest;
        public string Url;
        public bool Newer;
        public bool Prerelease;
        public string Error;
        public string MsiUrl;
        public string ExeUrl;
        public string SumsUrl;
        // The SHA-256 GitHub gives for a file of the release, in lower case, when it does. Used when the release has no SHA256SUMS.txt.
        public string MsiDigest, ExeDigest;
        // The release notes as markdown, without the "Verify this download" part.
        public string Notes;
        public DateTime CheckedUtc;
    }

    // The steps of an update, in the order the window shows them.
    public enum UpdateStep
    {
        Downloading, Checking, Closing, Installing, Starting
    }

    // What the person picks when an update did not work.
    public enum UpdateChoice
    {
        Retry, ReleasePage, Close
    }

    // The words of the update window, one line for each step.
    public static class UpdateSteps
    {
        public const int Count = 5;

        public static int Number(UpdateStep s)
        {
            return (int)s + 1;
        }

        public static string Text(UpdateStep s, string version, bool msi)
        {
            string v = string.IsNullOrEmpty(version) ? "" : " " + version;
            switch (s)
            {
                case UpdateStep.Downloading: return "Downloading PxeVice" + v + "\u2026";
                case UpdateStep.Checking: return "Checking the download against the release's checksums\u2026";
                case UpdateStep.Closing: return "Closing PxeVice\u2026";
                case UpdateStep.Installing: return msi ? "Installing PxeVice" + v + ". Windows asks for administrator rights." : "Replacing PxeVice.exe\u2026";
                default: return "Starting PxeVice again\u2026";
            }
        }

        // The short name of a step, for the list in the update window.
        public static string Name(UpdateStep s)
        {
            switch (s)
            {
                case UpdateStep.Downloading: return "Download";
                case UpdateStep.Checking: return "Check the download";
                case UpdateStep.Closing: return "Close PxeVice";
                case UpdateStep.Installing: return "Install";
                default: return "Start PxeVice again";
            }
        }

        public static string Counter(UpdateStep s)
        {
            return "Step " + Number(s) + " of " + Count;
        }
    }

    // What the update window shows while an update runs. The window is PxeVice's own: Windows Installer shows none.
    public interface IUpdateProgress
    {
        void Step(UpdateStep step, string text);
        // Shows what went wrong and waits for the choice. Called on the worker thread.
        UpdateChoice Failed(string message, string logPath);
        void Finish();
    }

    // Checks the GitHub releases of PxeVice for a newer version, and can install it.
    // The check is on by default and can be turned off in Settings, or for everyone with the policy value DisableUpdateCheck.
    // Installing is off until it is turned on in Settings, and the policy value DisableUpdateInstall turns it off for everyone.
    public static class Updater
    {
        public const string Repo = "Baldissera88/PxeVice";
        public const string ReleasesUrl = "https://github.com/" + Repo + "/releases";
        public const string ApiUrl = "https://api.github.com/repos/" + Repo + "/releases/latest";
        public const string MsiName = "PxeVice.msi";
        public const string ExeName = "PxeVice.exe";
        public const string SumsName = "SHA256SUMS.txt";
        public const string PolicyKey = @"SOFTWARE\Policies\PxeVice";
        public const string PolicyCheck = "DisableUpdateCheck";
        public const string PolicyInstall = "DisableUpdateInstall";
        public const string FolderPrefix = "PxeVice-update-";
        // The version an install was started for, kept until PxeVice opens again.
        public const string ExpectedPref = "UpdateExpected";

        // The first check comes this long after the window is shown (at once, on a worker thread), then one every CheckEvery while
        // PxeVice stays open.
        public static readonly TimeSpan FirstCheckAfter = TimeSpan.Zero;
        public static readonly TimeSpan CheckEvery = TimeSpan.FromHours(6);

        // Where the settings are kept. Replaced in the tests.
        public static Func<string, string> GetPref = delegate (string name) { return Prefs.Get(name, null); };
        public static Action<string, string> SetPref = delegate (string name, string value) { Prefs.Set(name, value); };
        // Reads a policy value of this PC, 1 when it is on. Replaced in the tests.
        public static Func<string, bool> Policy = ReadPolicy;
        // Reads a URL as text. Replaced in the tests.
        public static Func<string, string> Fetch = FetchText;
        // Writes a URL to a new file: url, path, progress (bytes so far, whole size or 0), cancelled. Replaced in the tests.
        public static Action<string, string, Action<long, long>, Func<bool>> Downloader = DownloadFile;
        // What the device says against a check or an install now (SYSTEM, Windows PE, setup, a task sequence, a screenshot run):
        // null when nothing does. UseGates sets them for the window, the demo and the command line; the tests leave them empty.
        public static Func<string> CheckGate, InstallGate;

        public const string NotInDemo = "Not in the demo.";

        // Sets the gates for this run. Every way to ask GitHub or install goes through them: the window, the command line and the
        // demo. The demo (without a screenshot) neither asks nor installs. A screenshot run draws the update pages and does nothing.
        public static void UseGates(bool demo, bool screenshot)
        {
            if (screenshot)
            {
                // The picture of an update page shows the buttons as on a normal PC. The run asks for nothing and closes by itself.
                CheckGate = null;
                InstallGate = null;
                return;
            }
            CheckGate = delegate { return demo ? NotInDemo : DeviceGate.ForThisDevice(false, false); };
            InstallGate = delegate { return demo ? NotInDemo : DeviceGate.ForThisDevice(false, false, true); };
        }

        // The result of the last check in this run, or null.
        public static UpdateInfo Last;

        public static string Current
        {
            get { return Cli.Version; }
        }

        static bool ReadPolicy(string name)
        {
            try
            {
                using (RegistryKey b = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
                using (RegistryKey k = b.OpenSubKey(PolicyKey))
                {
                    if (k == null) return false;
                    long n;
                    return long.TryParse(Convert.ToString(k.GetValue(name), CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out n) && n != 0;
                }
            }
            catch (Exception) { return false; }
        }

        static string Gated(Func<string> gate)
        {
            try { return gate == null ? null : gate(); }
            catch (Exception) { return null; }
        }

        // Null when PxeVice may ask GitHub, otherwise why not.
        public static string CheckBlocked
        {
            get
            {
                if (Policy(PolicyCheck)) return "Your organization has turned off the update check with the policy value " + PolicyCheck + ".";
                if (GetPref("UpdateCheck") == "0") return "The update check is turned off in Settings.";
                return Gated(CheckGate);
            }
        }

        // What stops the check now, for the version card: the policy, the setting or the device (demo, SYSTEM, Windows PE, setup).
        public static UpdateBlock CheckBlockKind
        {
            get
            {
                if (Policy(PolicyCheck)) return UpdateBlock.Policy;
                if (GetPref("UpdateCheck") == "0") return UpdateBlock.Setting;
                return Gated(CheckGate) != null ? UpdateBlock.Gate : UpdateBlock.None;
            }
        }

        // Null when PxeVice may install an update, otherwise why not.
        public static string InstallBlocked
        {
            get
            {
                if (Policy(PolicyCheck)) return "Your organization has turned off the update check with the policy value " + PolicyCheck + ".";
                if (Policy(PolicyInstall)) return "Your organization has turned off installing updates with the policy value " + PolicyInstall + ".";
                if (GetPref("UpdateInstall") != "1") return "Installing updates from PxeVice is turned off in Settings.";
                return Gated(InstallGate);
            }
        }

        public static bool CheckOn
        {
            get { return GetPref("UpdateCheck") != "0"; }
            set { SetPref("UpdateCheck", value ? null : "0"); }
        }

        public static bool InstallOn
        {
            get { return GetPref("UpdateInstall") == "1"; }
            set { SetPref("UpdateInstall", value ? "1" : null); }
        }

        public static DateTime? LastChecked
        {
            get
            {
                long ticks;
                string s = GetPref("UpdateChecked");
                if (string.IsNullOrEmpty(s) || !long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out ticks)) return null;
                try { return new DateTime(ticks, DateTimeKind.Utc); }
                catch (ArgumentException) { return null; }
            }
        }

        public static void CheckAsync(Action<UpdateInfo> done)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                UpdateInfo r = Check();
                if (done != null) done(r);
            });
        }

        public static UpdateInfo Check()
        {
            UpdateInfo r = new UpdateInfo();
            string blocked = CheckBlocked;
            if (blocked != null) { r.Error = blocked; return r; }
            try
            {
                Parse(Fetch(ApiUrl), Current, r);
                r.CheckedUtc = DateTime.UtcNow;
                if (StillPublishing(r)) return r;
                if (r.Error == null) SetPref("UpdateChecked", r.CheckedUtc.Ticks.ToString(CultureInfo.InvariantCulture));
                Last = r;
            }
            catch (WebException ex)
            {
                HttpWebResponse hr = ex.Response as HttpWebResponse;
                r.Error = hr != null && hr.StatusCode == HttpStatusCode.NotFound ? "No release has been published yet." : "GitHub could not be reached.";
            }
            catch (Exception) { r.Error = "GitHub could not be reached."; }
            return r;
        }

        // A new release whose files are not attached yet: GitHub Actions adds them a few minutes after it is published. It is not
        // offered as a download then, and the check is not counted, so the next check asks again.
        public static bool StillPublishing(UpdateInfo r)
        {
            if (r == null || !r.Newer || r.SumsUrl != null || r.MsiDigest != null || r.ExeDigest != null) return false;
            r.Newer = false;
            r.Error = "PxeVice " + r.Latest + " is being published. Its files are added a few minutes after the release; check again then.";
            return true;
        }

        static readonly Regex RxTag = new Regex("\"tag_name\"\\s*:\\s*\"([^\"]+)\"");
        static readonly Regex RxUrl = new Regex("\"html_url\"\\s*:\\s*\"(https://github\\.com/" + Regex.Escape(Repo) + "/releases/tag/[^\"]+)\"", RegexOptions.IgnoreCase);
        static readonly Regex RxPre = new Regex("\"prerelease\"\\s*:\\s*true");
        static readonly Regex RxDraft = new Regex("\"draft\"\\s*:\\s*true");
        static readonly Regex RxDigest = new Regex("\"digest\"\\s*:\\s*\"sha256:([0-9a-fA-F]{64})\"");
        static readonly Regex RxAnyAsset = new Regex("\"browser_download_url\"\\s*:\\s*\"[^\"]*\"");
        static readonly Regex RxBody = new Regex("\"body\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
        static readonly Regex RxTagPart = new Regex("\\A[A-Za-z0-9][A-Za-z0-9._+-]{0,63}\\z", RegexOptions.CultureInvariant);

        // The most of the release notes that is kept.
        public const int MaxNotes = 60000;

        // Reads a reply of releases/latest. Only files of this repository's own releases are taken.
        public static void Parse(string json, string current, UpdateInfo r)
        {
            json = json ?? "";
            Match tag = RxTag.Match(json);
            if (!tag.Success) { r.Error = "GitHub returned no version."; return; }
            r.Latest = tag.Groups[1].Value.Trim().TrimStart('v', 'V');
            Match url = RxUrl.Match(json);
            r.Url = url.Success ? url.Groups[1].Value : ReleasesUrl;
            // releases/latest skips pre-releases and drafts; a tag like 3.1.0-beta is not offered either.
            r.Prerelease = RxPre.IsMatch(json) || RxDraft.IsMatch(json) || r.Latest.IndexOf('-') >= 0;
            r.Newer = !r.Prerelease && IsNewer(r.Latest, current);
            Regex files = new Regex("\"browser_download_url\"\\s*:\\s*\"(https://github\\.com/" + Regex.Escape(Repo) + "/releases/download/([^\"/]+)/(" + Regex.Escape(MsiName) + "|" + Regex.Escape(ExeName) + "|" + Regex.Escape(SumsName) + "))\"", RegexOptions.IgnoreCase);
            // The digest of an asset is the one between the address of the asset before it, of any name, and its own address.
            // An asset with no digest does not take the digest of another one.
            List<int> ends = new List<int>();
            foreach (Match u in RxAnyAsset.Matches(json)) ends.Add(u.Index + u.Length);
            foreach (Match m in files.Matches(json))
            {
                string digest = null;
                int after = 0;
                foreach (int e in ends) if (e <= m.Index && e > after) after = e;
                foreach (Match d in RxDigest.Matches(json.Substring(after, m.Index - after))) digest = d.Groups[1].Value.ToLowerInvariant();
                // A plain tag in the address (no "..", "%" or spaces), so a changed answer cannot point an update elsewhere.
                string tagPart = m.Groups[2].Value;
                if (!RxTagPart.IsMatch(tagPart) || tagPart.IndexOf("..", StringComparison.Ordinal) >= 0) continue;
                string name = m.Groups[3].Value;
                if (string.Equals(name, MsiName, StringComparison.OrdinalIgnoreCase) && r.MsiUrl == null) { r.MsiUrl = m.Groups[1].Value; r.MsiDigest = digest; }
                else if (string.Equals(name, ExeName, StringComparison.OrdinalIgnoreCase) && r.ExeUrl == null) { r.ExeUrl = m.Groups[1].Value; r.ExeDigest = digest; }
                else if (string.Equals(name, SumsName, StringComparison.OrdinalIgnoreCase) && r.SumsUrl == null) r.SumsUrl = m.Groups[1].Value;
            }
            Match body = RxBody.Match(json);
            if (body.Success)
            {
                string notes = ReleaseNotes.FromRelease(JsonString(body.Groups[1].Value));
                if (notes != null && notes.Length > MaxNotes) notes = notes.Substring(0, MaxNotes);
                r.Notes = notes;
            }
        }

        static bool TryVersion(string s, out int[] parts)
        {
            parts = new int[3];
            if (string.IsNullOrEmpty(s)) return false;
            string[] p = s.Trim().Split('.');
            if (p.Length < 3 || p.Length > 4) return false;
            for (int i = 0; i < 3; i++)
                if (!int.TryParse(p[i], NumberStyles.None, CultureInfo.InvariantCulture, out parts[i])) return false;
            return true;
        }

        public static bool IsNewer(string latest, string current)
        {
            int[] a, b;
            if (!TryVersion(latest, out a) || !TryVersion(current, out b)) return false;
            for (int i = 0; i < 3; i++)
                if (a[i] != b[i]) return a[i] > b[i];
            return false;
        }

        // True when both are the same version (a 4th part is not looked at). False for text that is no version.
        public static bool SameVersion(string a, string b)
        {
            int[] x, y;
            if (!TryVersion(a, out x) || !TryVersion(b, out y)) return false;
            return x[0] == y[0] && x[1] == y[1] && x[2] == y[2];
        }

        public static string JsonString(string s)
        {
            StringBuilder sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c != '\\' || i + 1 >= s.Length) { sb.Append(c); continue; }
                char n = s[++i];
                int code;
                switch (n)
                {
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'u':
                        if (i + 4 < s.Length && int.TryParse(s.Substring(i + 1, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out code))
                        {
                            sb.Append((char)code);
                            i += 4;
                        }
                        else sb.Append(n);
                        break;
                    default: sb.Append(n); break;
                }
            }
            return sb.ToString();
        }

        // After an install, at the next start: what to say when PxeVice is still older than the version that was installed. Null when
        // it is that version or newer, or when no install was started. The usual cause is a release that holds the files of an older
        // version: the checksums match, so nothing else notices.
        public static string NotInstalled(string expected, string running)
        {
            if (string.IsNullOrEmpty(expected) || string.IsNullOrEmpty(running)) return null;
            if (!IsNewer(expected, running)) return null;
            return "PxeVice " + expected + " was installed, but this is still PxeVice " + running + ".\r\n\r\n"
                + "Most likely the release " + expected + " on GitHub holds the files of an older version: PxeVice.msi, PxeVice.exe and SHA256SUMS.txt belong together, so the check of the download finds nothing wrong. "
                + "It can also be that the installer was stopped, or that this PxeVice is not the installed one.";
        }

        // ---------- the way to GitHub ----------

        public const long MaxDownload = 256L * 1024 * 1024;
        public const long MaxText = 16L * 1024 * 1024;
        public const int MaxRedirects = 5;

        // Only https to GitHub's own hosts, on the default port and without a user name: the API, the release pages and the
        // storage the release files are redirected to.
        public static bool AllowedUrl(string url)
        {
            Uri u;
            // Some runtimes throw from TryCreate on odd text instead of saying no.
            try { if (string.IsNullOrEmpty(url) || !Uri.TryCreate(url, UriKind.Absolute, out u)) return false; }
            catch (Exception) { return false; }
            if (u.Scheme != Uri.UriSchemeHttps || !u.IsDefaultPort || !string.IsNullOrEmpty(u.UserInfo) || u.HostNameType != UriHostNameType.Dns) return false;
            string h = u.Host.ToLowerInvariant();
            return h == "github.com" || h == "api.github.com" || h.EndsWith(".githubusercontent.com", StringComparison.Ordinal);
        }

        // Where a redirect from url leads, checked like the first address. Throws when it leads anywhere else.
        public static string NextUrl(string url, string location)
        {
            if (string.IsNullOrEmpty(location)) throw new WebException("GitHub sent a redirect without an address.");
            Uri next;
            if (!Uri.TryCreate(new Uri(url), location.Trim(), out next)) throw new WebException("GitHub sent a redirect PxeVice cannot read.");
            string s = next.AbsoluteUri;
            if (!AllowedUrl(s)) throw new WebException("A download from GitHub was sent to " + next.Scheme + "://" + next.Host + ", which PxeVice does not trust, so it stopped.");
            return s;
        }

        static HttpWebRequest Request(string url, int timeout)
        {
            if (!AllowedUrl(url)) throw new WebException("PxeVice downloads only over https from GitHub.");
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = "PxeVice/" + Current;
            req.Timeout = timeout;
            req.ReadWriteTimeout = timeout;
            // Redirects are followed by Open, so that each address is checked before it is asked.
            req.AllowAutoRedirect = false;
            IWebProxy proxy = WebRequest.GetSystemWebProxy();
            if (proxy != null) proxy.Credentials = CredentialCache.DefaultNetworkCredentials;
            req.Proxy = proxy;
            return req;
        }

        // Asks url and follows at most MaxRedirects redirects, each to an allowed address only.
        static WebResponse Open(string url, int timeout, string accept)
        {
            for (int hop = 0; hop <= MaxRedirects; hop++)
            {
                HttpWebRequest req = Request(url, timeout);
                if (accept != null) req.Accept = accept;
                HttpWebResponse resp = (HttpWebResponse)req.GetResponse();
                int code = (int)resp.StatusCode;
                if (code < 300 || code > 399) return resp;
                string location = resp.Headers["Location"];
                resp.Close();
                url = NextUrl(url, location);
            }
            throw new WebException("GitHub sent too many redirects.");
        }

        static string FetchText(string url)
        {
            using (WebResponse resp = Open(url, 10000, "application/vnd.github+json"))
            using (Stream s = resp.GetResponseStream())
                return ReadText(s, MaxText);
        }

        // Reads UTF-8 text up to max bytes; a longer reply is refused rather than held in memory.
        public static string ReadText(Stream s, long max)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                byte[] buf = new byte[81920];
                int n;
                while ((n = s.Read(buf, 0, buf.Length)) > 0)
                {
                    if (ms.Length + n > max) throw new IOException("The reply from GitHub is larger than expected.");
                    ms.Write(buf, 0, n);
                }
                return new UTF8Encoding(false).GetString(ms.GetBuffer(), 0, (int)ms.Length);
            }
        }

        // Writes the file to a new path. A part file is removed when the download fails or is cancelled.
        static void DownloadFile(string url, string path, Action<long, long> progress, Func<bool> cancelled)
        {
            bool ok = false, created = false;
            try
            {
                using (WebResponse resp = Open(url, 60000, null))
                using (Stream src = resp.GetResponseStream())
                {
                    if (resp.ContentLength > MaxDownload) throw new IOException("The download is larger than expected.");
                    using (FileStream dst = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    {
                        created = true;
                        long length = resp.ContentLength > 0 ? resp.ContentLength : 0;
                        byte[] buf = new byte[81920];
                        int n;
                        long total = 0;
                        while ((n = src.Read(buf, 0, buf.Length)) > 0)
                        {
                            if (cancelled != null && cancelled()) throw new OperationCanceledException("The download was cancelled.");
                            dst.Write(buf, 0, n);
                            total += n;
                            if (total > MaxDownload) throw new IOException("The download is larger than expected.");
                            if (progress != null) progress(total, length);
                        }
                    }
                }
                ok = true;
            }
            finally
            {
                // Only a file this download made is removed, never one that was there before.
                if (!ok && created) try { File.Delete(path); } catch (Exception) { }
            }
        }

        static void Download(string url, string path, Action<int> progress, Func<bool> cancelled)
        {
            int last = -1;
            Downloader(url, path, delegate (long done, long length)
            {
                if (progress == null || length <= 0) return;
                int pct = (int)Math.Min(100, done * 100 / length);
                if (pct != last) { last = pct; progress(pct); }
            }, cancelled);
        }

        // ---------- checking the download ----------

        // The hash SHA256SUMS.txt gives for file, in lower case, or null. Lines are "<hash>  <file>" as sha256sum writes them.
        public static string ExpectedHash(string sums, string file)
        {
            foreach (string raw in (sums ?? "").Split('\n'))
            {
                string line = raw.Trim();
                int sp = line.IndexOf(' ');
                if (sp != 64 || !IsHex(line.Substring(0, 64))) continue;
                string name = line.Substring(sp).Trim().TrimStart('*');
                if (string.Equals(name, file, StringComparison.OrdinalIgnoreCase)) return line.Substring(0, 64).ToLowerInvariant();
            }
            return null;
        }

        // SHA256SUMS.txt lists a few files in a few hundred bytes. A larger one is not read.
        public const long MaxSums = 64 * 1024;

        public static bool IsHex(string s)
        {
            foreach (char c in s)
                if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F'))) return false;
            return true;
        }

        public static string FileHash(string path)
        {
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (SHA256 sha = SHA256.Create())
            {
                byte[] h = sha.ComputeHash(fs);
                StringBuilder sb = new StringBuilder(64);
                foreach (byte b in h) sb.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return sb.ToString();
            }
        }

        // True when the file has the hash SHA256SUMS.txt gives for name.
        public static bool Matches(string sums, string name, string file)
        {
            string want = ExpectedHash(sums, name);
            return want != null && File.Exists(file) && FileHash(file) == want;
        }

        // Opens the file so that it cannot be changed while it is used, after checking it still has the hash it was checked
        // against when it was downloaded. The folder is the user's, so anything running as the user could otherwise swap it
        // before Windows asks for administrator rights to install it.
        public static FileStream OpenChecked(string file, string hash)
        {
            if (hash == null || hash.Length != 64 || !IsHex(hash)) throw new InvalidOperationException("The update has no checksum to check it against, so it was not installed.");
            FileStream fs = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read);
            bool changed = false;
            try
            {
                StringBuilder sb = new StringBuilder(64);
                using (SHA256 h = SHA256.Create())
                    foreach (byte x in h.ComputeHash(fs)) sb.Append(x.ToString("x2", CultureInfo.InvariantCulture));
                if (!string.Equals(sb.ToString(), hash, StringComparison.OrdinalIgnoreCase))
                {
                    changed = true;
                    throw new InvalidOperationException("The downloaded " + Path.GetFileName(file) + " was changed after it was checked, so it was not installed.");
                }
                fs.Position = 0;
                return fs;
            }
            catch
            {
                fs.Dispose();
                // A file that does not match is deleted, as after the first check.
                if (changed) try { File.Delete(file); } catch (Exception) { }
                throw;
            }
        }

        // ---------- the work folder ----------

        // A folder only this user can write: under %LOCALAPPDATA%, made new for each download.
        public static string UpdatesRoot
        {
            get
            {
                string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (string.IsNullOrEmpty(local)) local = Path.GetTempPath();
                return Path.Combine(Path.Combine(local, "PxeVice"), "Updates");
            }
        }

        public static string NewWorkFolder(string root, string version)
        {
            string safe = Regex.Replace(version ?? "", "[^0-9A-Za-z.\\-]", "");
            string dir = Path.Combine(root, FolderPrefix + safe);
            if (Directory.Exists(dir))
            {
                try { Directory.Delete(dir, true); }
                catch (Exception) { dir = Path.Combine(root, FolderPrefix + safe + "-" + DateTime.UtcNow.Ticks.ToString(CultureInfo.InvariantCulture)); }
            }
            Directory.CreateDirectory(dir);
            return dir;
        }

        // The version in a work folder's name, or null.
        public static string FolderVersion(string file)
        {
            string folder = Path.GetFileName(Path.GetDirectoryName(file ?? "") ?? "") ?? "";
            if (!folder.StartsWith(FolderPrefix, StringComparison.OrdinalIgnoreCase)) return null;
            string v = folder.Substring(FolderPrefix.Length);
            int dash = v.IndexOf('-');
            return dash > 0 && v.Length - dash > 12 ? v.Substring(0, dash) : v;
        }

        // True when this copy was installed with the MSI, which writes InstallDir.
        public static bool IsInstalled(string exePath)
        {
            try
            {
                string dir;
                using (RegistryKey b = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
                using (RegistryKey k = b.OpenSubKey(@"SOFTWARE\PxeVice"))
                    dir = k != null ? k.GetValue("InstallDir") as string : null;
                return SameFolder(dir, Path.GetDirectoryName(exePath));
            }
            catch (Exception) { return false; }
        }

        public static bool SameFolder(string a, string b)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return false;
            try { return string.Equals(Path.GetFullPath(a).TrimEnd('\\', '/'), Path.GetFullPath(b).TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase); }
            catch (Exception) { return false; }
        }

        // Why this release cannot be installed from PxeVice, or null when it can.
        public static string WhyNotInstall(UpdateInfo r, bool installed)
        {
            if (r == null || !r.Newer) return "There is no newer version.";
            string blocked = InstallBlocked;
            if (blocked != null) return blocked;
            string name = installed ? MsiName : ExeName;
            if ((installed ? r.MsiUrl : r.ExeUrl) == null) return "This release has no " + name + ", so PxeVice cannot install it.";
            if (r.SumsUrl == null && (installed ? r.MsiDigest : r.ExeDigest) == null) return "This release has no " + SumsName + ", and GitHub gives no checksum for " + name + ", so PxeVice cannot check it before installing.";
            return null;
        }

        public static bool CanInstall(UpdateInfo r, bool installed)
        {
            return WhyNotInstall(r, installed) == null;
        }

        // Downloads SHA256SUMS.txt and the MSI or exe to a new folder and checks the hash. Returns the checked file and gives the
        // hash it was checked against, for the helper to check it again before it installs. report gets the step and the percent
        // of the download (-1 when there is none). cancelled is asked while the file comes in.
        public static string Prepare(UpdateInfo r, bool installed, Action<UpdateStep, int> report, Func<bool> cancelled, out string hash)
        {
            hash = null;
            string why = WhyNotInstall(r, installed);
            if (why != null) throw new InvalidOperationException(why + (r != null && r.Newer ? " Download it from the release page." : ""));
            string url = installed ? r.MsiUrl : r.ExeUrl;
            string name = installed ? MsiName : ExeName;
            string dir = NewWorkFolder(UpdatesRoot, r.Latest);
            string file = Path.Combine(dir, name);
            if (report != null) report(UpdateStep.Downloading, 0);
            // SHA256SUMS.txt from the release first; the checksum GitHub gives for the file when the release has none.
            string want = null;
            if (r.SumsUrl != null)
            {
                string sumsPath = Path.Combine(dir, SumsName);
                Download(r.SumsUrl, sumsPath, null, cancelled);
                string sums;
                using (FileStream fs = new FileStream(sumsPath, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    if (fs.Length > MaxSums) throw new InvalidOperationException(SumsName + " in the release is larger than expected, so nothing was installed.");
                    using (StreamReader sr = new StreamReader(fs, new UTF8Encoding(false), true)) sums = sr.ReadToEnd();
                }
                want = ExpectedHash(sums, name);
            }
            if (want == null) want = installed ? r.MsiDigest : r.ExeDigest;
            if (want == null) throw new InvalidOperationException(SumsName + " in the release does not list " + name + ". Download it from the release page.");
            want = want.ToLowerInvariant();
            Download(url, file, delegate (int pct) { if (report != null) report(UpdateStep.Downloading, pct); }, cancelled);
            if (report != null) report(UpdateStep.Checking, -1);
            if (FileHash(file) != want)
            {
                try { File.Delete(file); } catch (Exception) { }
                throw new InvalidOperationException("The downloaded " + name + " does not match its checksum, so it was not installed. Try again later, or download it from the release page.");
            }
            hash = want;
            return file;
        }

        // The arguments the new PxeVice starts with: the machine that was selected.
        public static string[] ReopenArgs(string selectedMachine)
        {
            if (string.IsNullOrEmpty(selectedMachine)) return new string[0];
            return new string[] { "--select", selectedMachine };
        }

        // The arguments for the helper: --apply-update msi|exe:<sha256> "<file>" "<target>" <pid> ["--select" "<machine>"].
        // The helper is a copy of this same exe, so both ends always agree on this form. The hash is not optional: a helper that
        // gets none installs nothing, so it is refused here already.
        public static string HelperArgs(string file, string hash, string target, int pid, string[] reopen)
        {
            if (hash == null || hash.Length != 64 || !IsHex(hash)) throw new ArgumentException("The update helper needs the SHA-256 of the file.", "hash");
            bool msi = file.EndsWith(".msi", StringComparison.OrdinalIgnoreCase);
            StringBuilder a = new StringBuilder();
            a.Append("--apply-update ").Append(msi ? "msi" : "exe").Append(':').Append(hash.ToLowerInvariant());
            a.Append(' ').Append(Quote(file));
            a.Append(' ').Append(Quote(target));
            a.Append(' ').Append(pid.ToString(CultureInfo.InvariantCulture));
            if (reopen != null)
                foreach (string p in reopen)
                    if (!string.IsNullOrEmpty(p)) a.Append(' ').Append(Quote(p));
            return a.ToString();
        }

        // A quoted argument. Backslashes at the end are doubled, so that "D:\\" reads as D:\ and not as an escaped quote.
        public static string Quote(string s)
        {
            string v = (s ?? "").Replace("\"", "");
            int tail = 0;
            while (tail < v.Length && v[v.Length - 1 - tail] == '\\') tail++;
            return "\"" + v + new string('\\', tail) + "\"";
        }

        public static bool HandedOff;

        // Starts a copy of this exe from the work folder as the helper. It closes PxeVice, installs and starts it again.
        // Returns the helper, so that the caller can wait until its window is up. When the helper cannot start there is no other
        // way to install: nothing would hold the checked file while msiexec reads it. The caller offers Retry and the release page.
        public static System.Diagnostics.Process Launch(string file, string hash, string[] reopen, string exePath)
        {
            string dir = Path.GetDirectoryName(file);
            string helper = Path.Combine(dir, "PxeVice-updater.exe");
            string args = HelperArgs(file, hash, exePath, System.Diagnostics.Process.GetCurrentProcess().Id, reopen);
            try
            {
                File.Copy(exePath, helper, true);
                System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo(helper, args);
                psi.UseShellExecute = false;
                psi.WorkingDirectory = dir;
                return System.Diagnostics.Process.Start(psi);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("The update helper could not start: " + ex.Message);
            }
        }

        // Removes work folders of earlier updates, but not the one this copy runs from, nor one just made.
        public static void CleanUp(string exePath)
        {
            try
            {
                string root = UpdatesRoot;
                if (!Directory.Exists(root)) return;
                string mine = Path.GetDirectoryName(exePath) ?? "";
                foreach (string d in Directory.GetDirectories(root, FolderPrefix + "*"))
                {
                    if (mine.StartsWith(d, StringComparison.OrdinalIgnoreCase)) continue;
                    if (DateTime.UtcNow - Directory.GetLastWriteTimeUtc(d) < TimeSpan.FromMinutes(10)) continue;
                    try { Directory.Delete(d, true); } catch (Exception) { }
                }
            }
            catch (Exception) { }
        }
    }

    // The helper started with --apply-update: closes PxeVice, installs the MSI or replaces the exe, and starts PxeVice again.
    // What it does is shown in the update window, one step after the other.
    public sealed class UpdateJob
    {
        public readonly bool Msi;
        public readonly string File, Target, Hash, Version;
        public readonly int Pid;
        public readonly string[] Reopen;
        public int Result = 1;

        // Each of these can be replaced in the tests. They return what went wrong, or null.
        public Func<string> Close, Install;
        public Func<string> StartAgain;
        public Action OpenReleasePage;
        // Forgets the version the install was started for, so that the next start does not say it was installed.
        public Action ForgetExpected;

        public UpdateJob(string[] args)
        {
            if (!Is(args)) throw new ArgumentException("These are not the arguments of the update helper.", "args");
            // "msi" or "exe", then ":" and the hash the file was checked against.
            string kind = args[1];
            int colon = kind.IndexOf(':');
            Hash = kind.Substring(colon + 1).ToLowerInvariant();
            kind = kind.Substring(0, colon);
            Msi = kind == "msi";
            File = args[2];
            Target = args[3];
            int pid;
            int.TryParse(args[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out pid);
            Pid = pid;
            // Only "--select <machine>" is passed on to the new PxeVice.
            List<string> reopen = new List<string>();
            for (int i = 5; i + 1 < args.Length; i += 2)
            {
                if (args[i] != "--select" || string.IsNullOrEmpty(args[i + 1])) break;
                reopen.Add(args[i]);
                reopen.Add(args[i + 1]);
            }
            Reopen = reopen.ToArray();
            Version = Updater.FolderVersion(File);
            OtherPids = OtherPxeVices;
            ResetRunningIn = ResetSignal.IsRunning;
            AskToClose = AskProcessToClose;
            Exited = ProcessGone;
            Pause = Thread.Sleep;
            Close = ClosePxeVice;
            Install = delegate { return Msi ? InstallMsi() : ReplaceExe(); };
            StartAgain = StartPxeVice;
            OpenReleasePage = delegate { try { System.Diagnostics.Process.Start(Updater.ReleasesUrl); } catch (Exception) { } };
            ForgetExpected = delegate { Updater.SetPref(Updater.ExpectedPref, null); };
        }

        // True for the arguments of the helper: msi:<sha256> or exe:<sha256>. Arguments without the hash are not the helper's: nothing
        // is installed that was not checked.
        public static bool Is(string[] args)
        {
            if (args == null || args.Length < 5 || args[0] != "--apply-update") return false;
            string k = args[1] ?? "";
            int colon = k.IndexOf(':');
            if (colon < 0) return false;
            string kind = k.Substring(0, colon), hash = k.Substring(colon + 1);
            return (kind == "msi" || kind == "exe") && hash.Length == 64 && Updater.IsHex(hash);
        }

        // Where Windows Installer writes its log.
        public string LogPath
        {
            get { return Msi ? Path.Combine(Path.GetDirectoryName(File) ?? "", "install.log") : null; }
        }

        public const string ResetInOtherWindow = "PxeVice is running a reset in another window. Wait until it has finished, then try again.";
        public const string CloseOtherWindows = "Close the other PxeVice windows first, then try again.";

        public void Run(IUpdateProgress ui)
        {
            string problem;
            while (true)
            {
                ui.Step(UpdateStep.Closing, UpdateSteps.Text(UpdateStep.Closing, Version, Msi));
                try { problem = Close(); }
                catch (Exception ex) { problem = "PxeVice could not be closed: " + ex.Message; }
                if (problem == null)
                {
                    ui.Step(UpdateStep.Installing, UpdateSteps.Text(UpdateStep.Installing, Version, Msi));
                    try { problem = Install(); }
                    catch (Exception ex) { problem = "The update stopped: " + ex.Message; }
                    if (problem == null) break;
                }
                UpdateChoice c = ui.Failed(problem, LogPath != null && System.IO.File.Exists(LogPath) ? LogPath : null);
                if (c == UpdateChoice.Retry) continue;
                if (c == UpdateChoice.ReleasePage) OpenReleasePage();
                break;
            }
            // The person was told already: the old version that starts now must not say again that the update did not work.
            if (problem != null) try { ForgetExpected(); } catch (Exception) { }
            ui.Step(UpdateStep.Starting, UpdateSteps.Text(UpdateStep.Starting, Version, Msi));
            string again = null;
            try { again = StartAgain(); }
            catch (Exception ex) { again = "PxeVice could not start again: " + ex.Message; }
            Result = problem == null && again == null ? 0 : 1;
            if (again != null) ui.Failed(again, null);
            ui.Finish();
        }

        // What the helper needs to know about other PxeVice processes. Each can be replaced in the tests.
        public Func<List<int>> OtherPids;
        public Func<int, bool> ResetRunningIn;
        public Action<int> AskToClose;
        public Func<int, bool> Exited;
        public Action<int> Pause;
        public int ParentWaitMs = 15000, OthersWaitMs = 30000;

        // Waits for the PxeVice that started the update, then asks the other PxeVice windows to close. Nothing is ever killed: a
        // reset that runs in a window would stop half way. Returns what keeps the update from going on, or null.
        string ClosePxeVice()
        {
            if (!WaitGone(new List<int>(new int[] { Pid }), ParentWaitMs))
                return ResetRunningIn(Pid) ? ResetInOtherWindow : "PxeVice did not close. Close it, then try again.";
            return CloseOthers();
        }

        // Waits until all of the processes have gone, in steps of a quarter of a second. A reset that starts in the meantime stops it.
        bool WaitGone(List<int> pids, int ms)
        {
            for (int waited = 0; ; waited += 250)
            {
                pids.RemoveAll(delegate (int p) { return Exited(p); });
                if (pids.Count == 0) return true;
                if (waited >= ms) return false;
                foreach (int p in pids) if (ResetRunningIn(p)) return false;
                Pause(250);
            }
        }

        // Other windows of the same PxeVice.exe: one that runs a reset stops the update. The others are asked to close, and waited for.
        public string CloseOthers()
        {
            List<int> pids = OtherPids();
            if (pids.Count == 0) return null;
            foreach (int p in pids) if (ResetRunningIn(p)) return ResetInOtherWindow;
            foreach (int p in pids) { try { AskToClose(p); } catch (Exception) { } }
            if (WaitGone(pids, OthersWaitMs)) return null;
            foreach (int p in pids) if (ResetRunningIn(p)) return ResetInOtherWindow;
            return CloseOtherWindows;
        }

        string StartPxeVice()
        {
            StringBuilder a = new StringBuilder();
            foreach (string p in Reopen) if (!string.IsNullOrEmpty(p)) a.Append(' ').Append(Updater.Quote(p));
            System.Diagnostics.ProcessStartInfo start = new System.Diagnostics.ProcessStartInfo(Target, a.ToString().Trim());
            start.UseShellExecute = false;
            start.WorkingDirectory = Path.GetDirectoryName(Target);
            System.Diagnostics.Process.Start(start);
            return null;
        }

        static bool ProcessGone(int pid)
        {
            try
            {
                using (System.Diagnostics.Process p = System.Diagnostics.Process.GetProcessById(pid)) return p.HasExited;
            }
            catch (Exception) { return true; }
        }

        List<int> OtherPxeVices()
        {
            List<int> found = new List<int>();
            string name = Path.GetFileNameWithoutExtension(Target);
            string full = Path.GetFullPath(Target);
            System.Diagnostics.Process[] all;
            try { all = System.Diagnostics.Process.GetProcessesByName(name); }
            catch (Exception) { return found; }
            int self = System.Diagnostics.Process.GetCurrentProcess().Id;
            foreach (System.Diagnostics.Process p in all)
                using (p)
                {
                    if (p.Id == self || p.Id == Pid) continue;
                    string path = null;
                    try { path = p.MainModule.FileName; } catch (Exception) { }
                    if (path == null || !string.Equals(Path.GetFullPath(path), full, StringComparison.OrdinalIgnoreCase)) continue;
                    found.Add(p.Id);
                }
            return found;
        }

        static void AskProcessToClose(int pid)
        {
            using (System.Diagnostics.Process p = System.Diagnostics.Process.GetProcessById(pid)) p.CloseMainWindow();
        }

        // What an exit code of msiexec means for the person, with the log to read. Null when it is a success.
        public static string ExitProblem(int code, string log)
        {
            if (code == 0 || code == 3010 || code == 1641) return null;
            string where = log == null ? "" : " The installer log is " + log + ".";
            if (code == 1618) return "Another installation is running. Wait until it has finished, then try again." + where;
            if (code == 1602 || code == 1223) return "The update was not installed, because the installation was cancelled." + where;
            if (code == 1638) return "A newer version of PxeVice is already installed." + where;
            if (code == 1603) return "Windows Installer could not finish the installation (code 1603)." + where;
            return "Windows Installer stopped with code " + code + "." + where;
        }

        // /qn: Windows Installer shows no window of its own, so the only window is the update window. /l*v: its log, which is
        // named in the message when something goes wrong. Windows asks for administrator rights once.
        // The file held open for reading, after checking its hash again.
        FileStream Hold()
        {
            return Updater.OpenChecked(File, Hash);
        }

        string InstallMsi()
        {
            string log = LogPath;
            try
            {
                System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo(
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "msiexec.exe"),
                    "/i " + Updater.Quote(File) + " /qn /norestart /l*v " + Updater.Quote(log));
                psi.UseShellExecute = true;
                psi.Verb = "runas";
                psi.WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden;
                // Held open for reading only until msiexec has finished, so the checked MSI is the one installed.
                using (FileStream held = Hold())
                using (System.Diagnostics.Process p = System.Diagnostics.Process.Start(psi))
                {
                    p.WaitForExit();
                    return ExitProblem(p.ExitCode, System.IO.File.Exists(log) ? log : null);
                }
            }
            catch (System.ComponentModel.Win32Exception ex)
            {
                return ex.NativeErrorCode == 1223 ? "The update was not installed, because administrator rights were not given." : "The installer could not start: " + ex.Message;
            }
        }

        string ReplaceExe()
        {
            Exception last = null;
            using (FileStream held = Hold())
                for (int i = 0; i < 20; i++)
                {
                    try
                    {
                        System.IO.File.Copy(File, Target, true);
                        return null;
                    }
                    catch (Exception ex)
                    {
                        last = ex;
                        Thread.Sleep(500);
                    }
                }
            return "PxeVice could not replace " + Target + ": " + last.Message + "\r\n\r\nThe new version is in " + File + ". Copy it there yourself.";
        }
    }
}
