namespace PxeVice.Tests
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text;

    // The update window's logic (the way to GitHub, the check of the download, the helper) and the release notes.
    public static class UpdateTests30
    {
        static readonly string Tag = "https://github.com/Baldissera88/PxeVice/releases/download/v9.1.0/";

        static string Release(string tag, string extra, string assets)
        {
            return "{\"tag_name\":\"" + tag + "\"," + extra + "\"html_url\":\"https://github.com/Baldissera88/PxeVice/releases/tag/" + tag + "\",\"assets\":[" + assets + "],\"body\":\"### What's new\\r\\n\\r\\n- one\"}";
        }

        static string Asset(string url)
        {
            return "{\"browser_download_url\":\"" + url + "\"}";
        }

        public static void Run()
        {
            Dictionary<string, string> prefs = new Dictionary<string, string>();
            Updater.GetPref = delegate (string n) { string v; return prefs.TryGetValue(n, out v) ? v : null; };
            Updater.SetPref = delegate (string n, string v) { if (v == null) prefs.Remove(n); else prefs[n] = v; };
            Updater.Policy = delegate (string n) { return false; };
            Updater.CheckGate = null;
            Updater.InstallGate = null;
            Urls();
            Digests();
            Parsing();
            Schedule();
            Steps();
            Args();
            Checked();
            Messages();
            Prepared(prefs);
            Gates(prefs);
            Job();
            OtherWindows();
            Notes();
            Updater.CheckGate = null;
            Updater.InstallGate = null;
        }

        static void Digests()
        {
            string A = new string('a', 64), B = new string('b', 64);
            string other = "{\"digest\":\"sha256:" + A + "\",\"browser_download_url\":\"https://github.com/Baldissera88/PxeVice/releases/download/v9.1.0/notes.zip\"}";
            string msiNone = "{\"name\":\"PxeVice.msi\",\"browser_download_url\":\"" + Tag + "PxeVice.msi\"}";
            string exeB = "{\"digest\":\"sha256:" + B + "\",\"browser_download_url\":\"" + Tag + "PxeVice.exe\"}";
            UpdateInfo r = new UpdateInfo();
            Updater.Parse(Release("v9.1.0", "", other + "," + msiNone + "," + exeB), "9.0.0", r);
            T.Equal(null, r.MsiDigest, "an asset with no digest does not take the digest of the asset before it");
            T.Equal(B, r.ExeDigest, "an asset takes its own digest");
            r = new UpdateInfo();
            Updater.Parse(Release("v9.1.0", "", exeB + "," + msiNone), "9.0.0", r);
            T.Check(r.MsiDigest == null && r.ExeDigest == B, "the order does not matter");
        }

        static void Urls()
        {
            string[] ok = {
                "https://api.github.com/repos/Baldissera88/PxeVice/releases/latest",
                "https://github.com/Baldissera88/PxeVice/releases/download/v3.0.0/PxeVice.msi",
                "https://objects.githubusercontent.com/github-production-release-asset/1",
                "https://release-assets.githubusercontent.com/x",
                "https://GitHub.com/a/b" };
            foreach (string u in ok) T.Check(Updater.AllowedUrl(u), "allowed: " + u);
            string[] bad = {
                null, "", "not a url", "http://github.com/a", "https://evil.example/github.com", "https://github.com.evil.example/a",
                "https://githubusercontent.com/a", "https://evilgithubusercontent.com/a", "https://user@github.com/a", "https://user:pw@github.com/a",
                "https://github.com:8443/a", "ftp://github.com/a", "file:///C:/x", "https://127.0.0.1/a", "https://[::1]/a", "//github.com/a" };
            foreach (string u in bad) T.Check(!Updater.AllowedUrl(u), "not allowed: " + (u ?? "null"));

            string from = "https://github.com/Baldissera88/PxeVice/releases/download/v9.1.0/PxeVice.msi";
            T.Equal("https://objects.githubusercontent.com/a/b?x=1", Updater.NextUrl(from, "https://objects.githubusercontent.com/a/b?x=1"), "redirect to GitHub storage");
            T.Equal("https://github.com/other", Updater.NextUrl(from, "/other"), "a relative redirect stays on the host");
            string[] refused = { null, "", "http://github.com/a", "https://evil.example/a", "https://github.com:81/a", "https://u@github.com/a" };
            foreach (string loc in refused)
            {
                bool threw = false;
                try { Updater.NextUrl(from, loc); }
                catch (System.Net.WebException) { threw = true; }
                T.Check(threw, "redirect refused: " + (loc ?? "null"));
            }
            T.Equal(5, Updater.MaxRedirects, "at most 5 redirects");
        }

        static void Parsing()
        {
            string all = Asset(Tag + "PxeVice.msi") + "," + Asset(Tag + "PxeVice.exe") + "," + Asset(Tag + "SHA256SUMS.txt");
            UpdateInfo r = new UpdateInfo();
            Updater.Parse(Release("v9.1.0", "\"draft\":false,\"prerelease\":false,", all), "9.0.0", r);
            T.Check(r.Newer && !r.Prerelease && r.Notes == "### What's new\n\n- one", "a plain release is offered with its notes as markdown");

            UpdateInfo pre = new UpdateInfo();
            Updater.Parse(Release("v9.1.0", "\"prerelease\":true,", all), "9.0.0", pre);
            T.Check(pre.Prerelease && !pre.Newer, "a pre-release is not offered");
            UpdateInfo draft = new UpdateInfo();
            Updater.Parse(Release("v9.1.0", "\"draft\":true,", all), "9.0.0", draft);
            T.Check(draft.Prerelease && !draft.Newer, "a draft is not offered");
            UpdateInfo beta = new UpdateInfo();
            Updater.Parse(Release("v9.1.0-beta.1", "", all), "9.0.0", beta);
            T.Check(!beta.Newer, "a tag with a suffix is not offered");

            UpdateInfo other = new UpdateInfo();
            Updater.Parse(Release("v9.1.0", "", all).Replace("Baldissera88/PxeVice/releases/tag", "evil/other/releases/tag"), "9.0.0", other);
            T.Equal(Updater.ReleasesUrl, other.Url, "the page of another repository is not taken");

            UpdateInfo dots = new UpdateInfo();
            Updater.Parse(Release("v9.1.0", "", Asset("https://github.com/Baldissera88/PxeVice/releases/download/..%2F..%2Fx/PxeVice.exe") + "," + Asset("https://github.com/Baldissera88/PxeVice/releases/download/../PxeVice.msi")), "9.0.0", dots);
            T.Check(dots.ExeUrl == null && dots.MsiUrl == null, "a tag part with .. or % is not taken");

            // A release whose files are not attached yet is not offered, and the check is not counted.
            UpdateInfo bare = new UpdateInfo();
            Updater.Parse(Release("v9.1.0", "", ""), "9.0.0", bare);
            T.Check(bare.Newer, "a release without files is newer to begin with");
            T.Check(Updater.StillPublishing(bare), "no files: still being published");
            T.Check(!bare.Newer && bare.Error != null && bare.Error.Contains("9.1.0") && bare.Error.Contains("published"), "and it is not offered");
            UpdateInfo done = new UpdateInfo();
            Updater.Parse(Release("v9.1.0", "", all), "9.0.0", done);
            T.Check(!Updater.StillPublishing(done) && done.Newer, "a release with SHA256SUMS.txt is published");
            T.Check(!Updater.StillPublishing(null), "no release, nothing publishing");
            UpdateInfo same = new UpdateInfo();
            Updater.Parse(Release("v9.0.0", "", ""), "9.0.0", same);
            T.Check(!Updater.StillPublishing(same), "the version in use is not 'being published'");

            int fetched = 0;
            Updater.Fetch = delegate (string u) { fetched++; return Release("v9.1.0", "", ""); };
            Updater.SetPref("UpdateChecked", null);
            UpdateInfo c = Updater.Check();
            T.Check(fetched == 1 && !c.Newer && c.Error != null && Updater.LastChecked == null, "a release still publishing is not counted as checked");
            Updater.Fetch = delegate (string u) { return Release("v9.1.0", "", all); };
            c = Updater.Check();
            T.Check(Updater.LastChecked != null && Updater.Last == c, "a finished release is counted and kept");

            T.Check(Updater.SameVersion("2.0.0", "2.0.0") && !Updater.SameVersion("2.0.0", "2.0.1") && !Updater.SameVersion("x", "x"), "same version");
        }

        static void Schedule()
        {
            T.Equal(0.0, Updater.FirstCheckAfter.TotalSeconds, "first check right after the window is shown");
            T.Equal(6.0, Updater.CheckEvery.TotalHours, "then every 6 hours");
        }

        static void Steps()
        {
            T.Equal(5, UpdateSteps.Count, "five steps");
            T.Equal(Enum.GetValues(typeof(UpdateStep)).Length, UpdateSteps.Count, "the enum has five steps");
            T.Equal("Step 1 of 5", UpdateSteps.Counter(UpdateStep.Downloading), "counter of the first step");
            T.Equal("Step 5 of 5", UpdateSteps.Counter(UpdateStep.Starting), "counter of the last step");
            T.Equal("Downloading PxeVice 3.0.0\u2026", UpdateSteps.Text(UpdateStep.Downloading, "3.0.0", true), "download text");
            T.Equal("Downloading PxeVice\u2026", UpdateSteps.Text(UpdateStep.Downloading, null, true), "download text without a version");
            T.Check(UpdateSteps.Text(UpdateStep.Installing, "3.0.0", true).Contains("administrator"), "the MSI install says Windows asks for rights");
            T.Equal("Replacing PxeVice.exe\u2026", UpdateSteps.Text(UpdateStep.Installing, "3.0.0", false), "exe install text");
            foreach (UpdateStep s in Enum.GetValues(typeof(UpdateStep)))
                T.Check(UpdateSteps.Text(s, "1.2.3", true).Length > 0 && UpdateSteps.Name(s).Length > 0, "step has words: " + s);
        }

        static void Args()
        {
            string hash = new string('a', 64);
            string a = Updater.HelperArgs("C:\\u\\x\\PxeVice.msi", hash.ToUpperInvariant(), "C:\\Program Files\\PxeVice\\PxeVice.exe", 7, new string[] { "--select", "PC 01" });
            T.Equal("--apply-update msi:" + hash + " \"C:\\u\\x\\PxeVice.msi\" \"C:\\Program Files\\PxeVice\\PxeVice.exe\" 7 \"--select\" \"PC 01\"", a, "helper arguments with hash and machine");
            foreach (string bad in new string[] { null, "", "short", new string('a', 63), new string('a', 65), new string('g', 64) })
            {
                bool threw = false;
                try { Updater.HelperArgs("C:\\u\\PxeVice.exe", bad, "C:\\a\\PxeVice.exe", 3, new string[0]); }
                catch (ArgumentException) { threw = true; }
                T.Check(threw, "a hash that is no hash is refused: " + (bad ?? "null"));
            }
            T.Equal("\"D:\\\\\"", Updater.Quote("D:\\"), "a trailing backslash is doubled");
            T.Equal("\"ab\"", Updater.Quote("a\"b"), "quotes are dropped");
            T.Equal(0, Updater.ReopenArgs(null).Length, "no machine, no arguments");
            T.Equal("--select|PC01", string.Join("|", Updater.ReopenArgs("PC01")), "reopen arguments");

            // Round trip: the helper reads what Updater wrote.
            string dir = Path.Combine(Path.GetTempPath(), "PxeVice-update-9.1.0");
            string file = Path.Combine(dir, "PxeVice.msi");
            string[] args = { "--apply-update", "msi:" + hash, file, "/opt/x/PxeVice.exe", "42", "--select", "PC01" };
            T.Check(UpdateJob.Is(args), "helper arguments with a hash are recognised");
            UpdateJob j = new UpdateJob(args);
            T.Check(j.Msi && j.Hash == hash && j.File == file && j.Target == "/opt/x/PxeVice.exe" && j.Pid == 42, "helper reads the arguments");
            T.Equal("9.1.0", j.Version, "version from the work folder");
            T.Equal("--select|PC01", string.Join("|", j.Reopen), "helper keeps the machine");
            T.Equal(Path.Combine(dir, "install.log"), j.LogPath, "log next to the MSI");

            // The form of PxeVice 2.0, and any form without a hash, is not the helper's: nothing is installed unchecked.
            string exeFile = file.Replace(".msi", ".exe");
            string[] old = { "--apply-update", "exe", exeFile, "/opt/x/PxeVice.exe", "42" };
            T.Check(!UpdateJob.Is(old), "arguments without a hash are refused");
            T.Check(!UpdateJob.Is(new string[] { "--apply-update", "msi:", file, "/t", "1" }) && !UpdateJob.Is(new string[] { "--apply-update", "msi:abc", file, "/t", "1" })
                && !UpdateJob.Is(new string[] { "--apply-update", "msi:" + new string('z', 64), file, "/t", "1" }), "a short or non-hex hash is refused");
            T.Check(!UpdateJob.Is(new string[] { "--apply-update", "zip:" + hash, "a", "b", "1" }) && !UpdateJob.Is(new string[] { "--apply-update", "msi:" + hash, "a" }) && !UpdateJob.Is(null) && !UpdateJob.Is(new string[] { "/list" }), "other arguments are not");
            bool refused = false;
            try { new UpdateJob(old); }
            catch (ArgumentException) { refused = true; }
            T.Check(refused, "the job does not start from arguments without a hash");
            UpdateJob o = new UpdateJob(new string[] { "--apply-update", "exe:" + hash.ToUpperInvariant(), exeFile, "/opt/x/PxeVice.exe", "42" });
            T.Check(!o.Msi && o.Hash == hash && o.Reopen.Length == 0 && o.LogPath == null, "an exe job has a hash (lower case) and nothing to reopen");

            // What Updater writes comes through Program.Main's first step intact, with the machine to select again.
            string line = Updater.HelperArgs(file, hash, "C:\\Program Files\\PxeVice\\PxeVice.exe", 42, Updater.ReopenArgs("PC 01"));
            string[] split = SplitLine(line);
            T.Check(UpdateJob.Is(split), "the helper's own line is recognised as it is");
            UpdateJob r = new UpdateJob(split);
            T.Equal("--select|PC 01", string.Join("|", r.Reopen), "the machine to select again reaches the helper");
            T.Equal("C:\\Program Files\\PxeVice\\PxeVice.exe", r.Target, "and the target with its spaces");

            // Only --select is passed on: nothing else can ride along.
            UpdateJob x = new UpdateJob(new string[] { "--apply-update", "exe:" + hash, file, "/t", "1", "--select", "A", "/reset", "B" });
            T.Equal("--select|A", string.Join("|", x.Reopen), "other arguments are not passed on");
            UpdateJob y = new UpdateJob(new string[] { "--apply-update", "exe:" + hash, file, "/t", "1", "/reset", "B" });
            T.Equal(0, y.Reopen.Length, "an argument that is not --select ends the list");
        }

        // The command line as Windows splits it: quotes group, a backslash before a quote is an escape.
        static string[] SplitLine(string line)
        {
            List<string> r = new List<string>();
            StringBuilder cur = new StringBuilder();
            bool inQ = false, any = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '\\')
                {
                    int n = 0;
                    while (i < line.Length && line[i] == '\\') { n++; i++; }
                    if (i < line.Length && line[i] == '"') { cur.Append('\\', n / 2); if (n % 2 == 1) { cur.Append('"'); any = true; continue; } i--; continue; }
                    cur.Append('\\', n); i--; any = true; continue;
                }
                if (c == '"') { inQ = !inQ; any = true; continue; }
                if (c == ' ' && !inQ) { if (any) r.Add(cur.ToString()); cur.Length = 0; any = false; continue; }
                cur.Append(c); any = true;
            }
            if (any) r.Add(cur.ToString());
            return r.ToArray();
        }

        static void Checked()
        {
            string dir = Path.Combine(Path.GetTempPath(), "pxevice-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                string f = Path.Combine(dir, "PxeVice.msi");
                File.WriteAllText(f, "hello");
                string hash = Updater.FileHash(f);
                using (FileStream held = Updater.OpenChecked(f, hash))
                {
                    T.Equal(0L, held.Position, "the checked file is open from the start");
                    bool locked = false;
                    try { using (FileStream w = new FileStream(f, FileMode.Open, FileAccess.Write, FileShare.ReadWrite)) { } }
                    catch (IOException) { locked = true; }
                    T.Check(locked, "the checked file cannot be written while it is held");
                }
                T.Check(CanWrite(f), "and can be again afterwards");

                bool threw = false;
                try { Updater.OpenChecked(f, new string('0', 64)); }
                catch (InvalidOperationException ex) { threw = ex.Message.Contains("changed"); }
                T.Check(threw, "another hash: not opened, and it says the file changed");
                T.Check(!File.Exists(f), "a file that does not match is deleted");
                File.WriteAllText(f, "hello");
                threw = false;
                try { Updater.OpenChecked(f, null); }
                catch (InvalidOperationException) { threw = true; }
                T.Check(threw, "no hash: not opened");
                threw = false;
                try { Updater.OpenChecked(f, "xyz"); }
                catch (InvalidOperationException) { threw = true; }
                T.Check(threw, "a bad hash: not opened");
                T.Check(File.Exists(f), "a file that was not checked, for want of a hash, is left alone");
                File.WriteAllText(f, "changed");
                threw = false;
                try { Updater.OpenChecked(f, hash); }
                catch (InvalidOperationException) { threw = true; }
                T.Check(threw, "a file changed after the check is refused");
                T.Check(!File.Exists(f), "and deleted");
            }
            finally { try { Directory.Delete(dir, true); } catch (Exception) { } }
        }

        static bool CanWrite(string f)
        {
            try
            {
                using (FileStream w = new FileStream(f, FileMode.Open, FileAccess.Write, FileShare.ReadWrite)) { }
                return true;
            }
            catch (IOException) { return false; }
        }

        static void Messages()
        {
            T.Equal(null, Updater.NotInstalled("3.0.0", "3.0.0"), "installed: nothing to say");
            T.Equal(null, Updater.NotInstalled("3.0.0", "3.1.0"), "a newer one is running: nothing to say");
            T.Equal(null, Updater.NotInstalled(null, "3.0.0"), "no install was started");
            T.Equal(null, Updater.NotInstalled("", "3.0.0"), "no version expected");
            string still = Updater.NotInstalled("3.0.0", "2.0.0");
            T.Check(still != null && still.Contains("3.0.0") && still.Contains("2.0.0") && still.Contains("older version"), "still the old version: says so and why");

            T.Equal(null, UpdateJob.ExitProblem(0, null), "exit 0 is fine");
            T.Equal(null, UpdateJob.ExitProblem(3010, null), "3010 (restart needed) is fine");
            T.Equal(null, UpdateJob.ExitProblem(1641, null), "1641 (restarting) is fine");
            T.Check(UpdateJob.ExitProblem(1618, null).Contains("Another installation"), "1618: another installation");
            T.Check(UpdateJob.ExitProblem(1602, null).Contains("cancelled"), "1602: cancelled");
            T.Check(UpdateJob.ExitProblem(1223, null).Contains("cancelled"), "1223: cancelled");
            T.Check(UpdateJob.ExitProblem(1603, "L.log").Contains("1603") && UpdateJob.ExitProblem(1603, "L.log").Contains("L.log"), "1603 names the code and the log");
            T.Check(UpdateJob.ExitProblem(1638, null).Contains("newer version"), "1638: a newer version is installed");
            T.Check(UpdateJob.ExitProblem(1234, null).Contains("1234") && !UpdateJob.ExitProblem(1234, null).Contains("log"), "another code is named, no log");

            string root = Updater.UpdatesRoot;
            T.Check(root.EndsWith(Path.Combine("PxeVice", "Updates")), "the work folder is PxeVice\\Updates");
            T.Check(!root.StartsWith(Path.GetTempPath().TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar + "PxeVice"), "and not in Temp");
        }

        sealed class FakeFiles
        {
            public string Msi = "msi bytes", Sums, Exe = "exe bytes";
            public int Downloads;
            public string Wrong;

            public void Install()
            {
                Updater.Downloader = delegate (string url, string path, Action<long, long> progress, Func<bool> cancelled)
                {
                    Downloads++;
                    string text = url.EndsWith("SHA256SUMS.txt") ? Sums : url.EndsWith(".msi") ? (Wrong ?? Msi) : (Wrong ?? Exe);
                    byte[] b = Encoding.UTF8.GetBytes(text);
                    if (progress != null) { progress(b.Length / 2, b.Length); progress(b.Length, b.Length); }
                    if (cancelled != null && cancelled()) throw new OperationCanceledException();
                    File.WriteAllBytes(path, b);
                };
            }
        }

        static string Sha(string text)
        {
            string tmp = Path.GetTempFileName();
            try { File.WriteAllText(tmp, text, new UTF8Encoding(false)); return Updater.FileHash(tmp); }
            finally { File.Delete(tmp); }
        }

        static void Prepared(Dictionary<string, string> prefs)
        {
            Updater.InstallOn = true;
            string all = Asset(Tag + "PxeVice.msi") + "," + Asset(Tag + "PxeVice.exe") + "," + Asset(Tag + "SHA256SUMS.txt");
            UpdateInfo r = new UpdateInfo();
            Updater.Parse(Release("v9.1.0", "", all), "9.0.0", r);
            FakeFiles ff = new FakeFiles();
            ff.Sums = Sha(ff.Msi) + "  PxeVice.msi\n" + Sha(ff.Exe) + "  PxeVice.exe\n";
            ff.Install();
            List<string> steps = new List<string>();
            string dir = null;
            try
            {
                string hash;
                string file = Updater.Prepare(r, true, delegate (UpdateStep s, int pct) { steps.Add(s + (pct >= 0 ? ":" + pct : "")); }, null, out hash);
                dir = Path.GetDirectoryName(file);
                T.Check(File.Exists(file) && Path.GetFileName(file) == "PxeVice.msi" && Path.GetFileName(dir).StartsWith("PxeVice-update-9.1.0"), "the MSI is in a work folder of its version");
                T.Equal(Sha(ff.Msi), hash, "the hash it was checked against is given");
                T.Check(steps.Count > 2 && steps[0] == "Downloading:0" && steps.Contains("Downloading:100") && steps[steps.Count - 1] == "Checking", "steps: downloading with percent, then checking");
                T.Check(steps.IndexOf("Checking") > steps.IndexOf("Downloading:100"), "the check comes after the download");
                using (FileStream held = Updater.OpenChecked(file, hash)) { }

                // The exe for a copy that is not installed.
                string h2;
                string exe = Updater.Prepare(r, false, null, null, out h2);
                T.Check(Path.GetFileName(exe) == "PxeVice.exe" && h2 == Sha(ff.Exe), "the exe for a copy that is not installed");
                TryDelete(Path.GetDirectoryName(exe));

                // A file that is not the one SHA256SUMS.txt lists is deleted and refused.
                ff.Wrong = "something else";
                bool threw = false;
                string bad = null;
                try { Updater.Prepare(r, true, null, null, out bad); }
                catch (InvalidOperationException ex) { threw = ex.Message.Contains("does not match"); }
                T.Check(threw && bad == null, "a download with another hash is refused");
                int left = 0;
                foreach (string d in Directory.GetDirectories(Updater.UpdatesRoot, Updater.FolderPrefix + "9.1.0*")) left += Directory.GetFiles(d, "PxeVice.msi").Length;
                T.Equal(0, left, "and deleted");
                ff.Wrong = null;

                // Cancelled while the file comes in.
                threw = false;
                try { Updater.Prepare(r, true, null, delegate { return true; }, out bad); }
                catch (OperationCanceledException) { threw = true; }
                T.Check(threw, "a cancelled download stops");

                // SHA256SUMS.txt that does not list the file.
                ff.Sums = Sha("x") + "  Other.msi\n";
                threw = false;
                try { Updater.Prepare(r, true, null, null, out bad); }
                catch (InvalidOperationException ex) { threw = ex.Message.Contains("does not list"); }
                T.Check(threw, "SHA256SUMS.txt without the file is refused");
                ff.Sums = Sha(ff.Msi) + "  PxeVice.msi\n";

                // Without SHA256SUMS.txt the digest GitHub gives is used.
                UpdateInfo dg = new UpdateInfo();
                string withDigest = "{\"tag_name\":\"v9.1.0\",\"assets\":[{\"digest\":\"sha256:" + Sha(ff.Msi) + "\",\"browser_download_url\":\"" + Tag + "PxeVice.msi\"}]}";
                Updater.Parse(withDigest, "9.0.0", dg);
                string h3;
                string viaDigest = Updater.Prepare(dg, true, null, null, out h3);
                T.Equal(Sha(ff.Msi), h3, "the digest of GitHub is used without SHA256SUMS.txt");
                TryDelete(Path.GetDirectoryName(viaDigest));

                // Not allowed: install off.
                Updater.InstallOn = false;
                threw = false;
                try { Updater.Prepare(r, true, null, null, out bad); }
                catch (InvalidOperationException) { threw = true; }
                T.Check(threw, "nothing is downloaded while install is off");
                Updater.InstallOn = true;
            }
            finally
            {
                if (dir != null) TryDelete(dir);
                try
                {
                    foreach (string d in Directory.GetDirectories(Updater.UpdatesRoot, Updater.FolderPrefix + "9.1.0*")) TryDelete(d);
                    if (Directory.GetFileSystemEntries(Updater.UpdatesRoot).Length == 0) Directory.Delete(Updater.UpdatesRoot);
                }
                catch (Exception) { }
                Updater.Downloader = null;
            }
        }

        static void TryDelete(string d)
        {
            try { Directory.Delete(d, true); } catch (Exception) { }
        }

        static void Gates(Dictionary<string, string> prefs)
        {
            string all = Asset(Tag + "PxeVice.msi") + "," + Asset(Tag + "PxeVice.exe") + "," + Asset(Tag + "SHA256SUMS.txt");
            int fetched = 0;
            Updater.Fetch = delegate (string u) { fetched++; return Release("v9.1.0", "", all); };
            Updater.InstallOn = true;
            Updater.CheckOn = true;
            Updater.CheckGate = delegate { return "Not as SYSTEM."; };
            UpdateInfo c = Updater.Check();
            T.Check(fetched == 0 && c.Error == "Not as SYSTEM." && Updater.CheckBlocked == "Not as SYSTEM.", "the device gate stops the check before GitHub is asked");
            Updater.CheckGate = delegate { throw new InvalidOperationException("broken"); };
            T.Check(Updater.CheckBlocked == null, "a gate that fails does not stop the check");
            Updater.CheckGate = null;

            UpdateInfo r = new UpdateInfo();
            Updater.Parse(Release("v9.1.0", "", all), "9.0.0", r);
            T.Check(Updater.CanInstall(r, true), "install is possible without a gate");
            Updater.InstallGate = delegate { return "Not during a task sequence."; };
            T.Equal("Not during a task sequence.", Updater.WhyNotInstall(r, true), "the device gate stops the install and says why");
            Updater.InstallGate = null;

            // The demo neither asks GitHub nor installs; the command line is gated like the window.
            Updater.UseGates(true, false);
            T.Equal(Updater.NotInDemo, Updater.CheckBlocked, "the demo does not check");
            T.Equal(Updater.NotInDemo, Updater.InstallBlocked, "the demo does not install");
            fetched = 0;
            UpdateInfo dm = Updater.Check();
            T.Check(fetched == 0 && dm.Error == Updater.NotInDemo, "the demo never asks GitHub");
            Updater.UseGates(true, true);
            T.Check(Updater.CheckGate == null && Updater.InstallGate == null, "a screenshot run draws the update pages as on a normal PC");
            Updater.UseGates(false, false);
            T.Check(Updater.CheckGate != null && Updater.InstallGate != null, "the command line has the device gates, like the window");
            Updater.CheckGate = delegate { return "Not as SYSTEM."; };
            fetched = 0;
            T.Check(Updater.Check().Error == "Not as SYSTEM." && fetched == 0, "a gate that says no stops the command line check before GitHub is asked");
            Updater.CheckGate = null;
            Updater.InstallGate = null;
            Updater.Policy = delegate (string n) { return n == Updater.PolicyCheck; };
            T.Check(Updater.CheckBlocked.Contains(Updater.PolicyCheck) && Updater.InstallBlocked.Contains(Updater.PolicyCheck), "DisableUpdateCheck stops both");
            Updater.Policy = delegate (string n) { return n == Updater.PolicyInstall; };
            T.Check(Updater.CheckBlocked == null && Updater.InstallBlocked.Contains(Updater.PolicyInstall), "DisableUpdateInstall stops only the install");
            Updater.Policy = delegate (string n) { return false; };
            Updater.Fetch = delegate (string u) { throw new System.Net.WebException("offline"); };
        }

        sealed class FakeUi : IUpdateProgress
        {
            public List<string> Log = new List<string>();
            public Queue<UpdateChoice> Answers = new Queue<UpdateChoice>();
            public void Step(UpdateStep step, string text) { Log.Add(step.ToString()); }
            public UpdateChoice Failed(string message, string logPath) { Log.Add("Failed:" + message + (logPath != null ? "@" + logPath : "")); return Answers.Count > 0 ? Answers.Dequeue() : UpdateChoice.Close; }
            public void Finish() { Log.Add("Finish"); }
        }

        static void Job()
        {
            string dir = Path.Combine(Path.GetTempPath(), "pxevice-test-" + Guid.NewGuid().ToString("N"), "PxeVice-update-9.1.0");
            Directory.CreateDirectory(dir);
            try
            {
                string[] args = { "--apply-update", "msi:" + new string('a', 64), Path.Combine(dir, "PxeVice.msi"), "/t/PxeVice.exe", "1" };
                UpdateJob j = new UpdateJob(args);
                int installs = 0, starts = 0, pages = 0, forgot = 0;
                j.Close = delegate { return null; };
                j.Install = delegate { installs++; return null; };
                j.StartAgain = delegate { starts++; return null; };
                j.OpenReleasePage = delegate { pages++; };
                j.ForgetExpected = delegate { forgot++; };
                FakeUi ui = new FakeUi();
                j.Run(ui);
                T.Equal("Closing,Installing,Starting,Finish", string.Join(",", ui.Log.ToArray()), "steps of a good update");
                T.Check(j.Result == 0 && installs == 1 && starts == 1 && forgot == 0, "a good update ends with 0");

                // A failed install: Retry, then it works.
                j = new UpdateJob(args);
                int tries = 0;
                j.Close = delegate { return null; };
                j.Install = delegate { return ++tries == 1 ? "Windows Installer stopped with code 1603." : null; };
                j.StartAgain = delegate { starts++; return null; };
                j.OpenReleasePage = delegate { pages++; };
                j.ForgetExpected = delegate { forgot++; };
                ui = new FakeUi();
                ui.Answers.Enqueue(UpdateChoice.Retry);
                j.Run(ui);
                T.Equal("Closing,Installing,Failed:Windows Installer stopped with code 1603.,Closing,Installing,Starting,Finish", string.Join(",", ui.Log.ToArray()), "Retry closes and runs the install again");
                T.Check(j.Result == 0 && forgot == 0, "and then the update is good");

                // A failed install: the release page, and PxeVice starts again.
                starts = 0;
                j = new UpdateJob(args);
                j.Close = delegate { return null; };
                j.Install = delegate { throw new InvalidOperationException("boom"); };
                j.StartAgain = delegate { starts++; return null; };
                j.OpenReleasePage = delegate { pages++; };
                j.ForgetExpected = delegate { forgot++; };
                ui = new FakeUi();
                ui.Answers.Enqueue(UpdateChoice.ReleasePage);
                j.Run(ui);
                T.Check(pages == 1 && forgot == 1 && starts == 1 && j.Result == 1, "release page opens, the expected version is forgotten, PxeVice starts again, result 1");
                T.Check(ui.Log[2].StartsWith("Failed:The update stopped: boom"), "an exception is shown as a problem");
                T.Equal("Finish", ui.Log[ui.Log.Count - 1], "the window is told to finish");

                // Close: no retry.
                j = new UpdateJob(args);
                installs = 0;
                j.Close = delegate { return null; };
                j.Install = delegate { installs++; return "no"; };
                j.StartAgain = delegate { return "PxeVice could not start again: x"; };
                j.OpenReleasePage = delegate { pages++; };
                j.ForgetExpected = delegate { };
                ui = new FakeUi();
                j.Run(ui);
                T.Check(installs == 1 && j.Result == 1, "Close does not retry");
                T.Check(ui.Log.Exists(delegate (string s) { return s.StartsWith("Failed:PxeVice could not start again"); }), "a start that fails is told");

                // The log of Windows Installer is offered only when it exists.
                File.WriteAllText(Path.Combine(dir, "install.log"), "x");
                j = new UpdateJob(args);
                j.Close = delegate { return null; };
                j.Install = delegate { return "no"; };
                j.StartAgain = delegate { return null; };
                j.ForgetExpected = delegate { };
                ui = new FakeUi();
                j.Run(ui);
                T.Check(ui.Log.Exists(delegate (string s) { return s.StartsWith("Failed:no@") && s.EndsWith("install.log"); }), "the log is offered when it is there");
            }
            finally { TryDelete(Path.GetDirectoryName(dir)); }
        }

        // Other PxeVice windows: asked to close, waited for, never killed, and a reset in one of them stops the update.
        static void OtherWindows()
        {
            T.Check(!ResetSignal.IsRunning(System.Diagnostics.Process.GetCurrentProcess().Id), "no reset signal at first");
            ResetSignal.Begin();
            ResetSignal.Begin();
            int me = System.Diagnostics.Process.GetCurrentProcess().Id;
            T.Check(ResetSignal.IsRunning(me), "a running reset is signalled");
            ResetSignal.End();
            T.Check(ResetSignal.IsRunning(me), "the signal stays while a second reset runs");
            ResetSignal.End();
            T.Check(!ResetSignal.IsRunning(me), "and goes when the last reset has ended");
            ResetSignal.End();
            T.Check(!ResetSignal.IsRunning(me), "an extra End does no harm");

            string[] args = { "--apply-update", "exe:" + new string('a', 64), "/t/PxeVice-update-9.1.0/PxeVice.exe", "/t/PxeVice.exe", "1" };
            UpdateJob j = new UpdateJob(args);
            List<int> asked = new List<int>();
            HashSet<int> gone = new HashSet<int>();
            HashSet<int> resetting = new HashSet<int>();
            int pauses = 0;
            j.OtherPids = delegate { return new List<int>(new int[] { 11, 12 }); };
            j.ResetRunningIn = delegate (int p) { return resetting.Contains(p); };
            j.AskToClose = delegate (int p) { asked.Add(p); };
            j.Exited = delegate (int p) { return gone.Contains(p); };
            j.Pause = delegate (int ms) { pauses++; };
            j.OthersWaitMs = 1000;
            j.ParentWaitMs = 1000;

            // A reset in one window: nobody is asked to close.
            resetting.Add(12);
            T.Equal(UpdateJob.ResetInOtherWindow, j.CloseOthers(), "a reset in another window stops the update");
            T.Equal(0, asked.Count, "and no window is asked to close");
            resetting.Clear();

            // Windows that close after being asked.
            j.AskToClose = delegate (int p) { asked.Add(p); gone.Add(p); };
            T.Equal(null, j.CloseOthers(), "windows that close let the update go on");
            T.Equal("11,12", string.Join(",", asked.ConvertAll<string>(delegate (int p) { return p.ToString(); }).ToArray()), "both were asked");

            // A window that stays open: the update says so and kills nothing.
            gone.Clear();
            asked.Clear();
            pauses = 0;
            j.AskToClose = delegate (int p) { asked.Add(p); };
            T.Equal(UpdateJob.CloseOtherWindows, j.CloseOthers(), "a window that does not close is named as the problem");
            T.Check(pauses > 0 && pauses <= 5, "it waited, but not forever");

            // A reset that starts while waiting.
            gone.Clear();
            asked.Clear();
            j.AskToClose = delegate (int p) { asked.Add(p); resetting.Add(11); };
            T.Equal(UpdateJob.ResetInOtherWindow, j.CloseOthers(), "a reset that starts while waiting stops the update");
            resetting.Clear();

            // No other windows.
            j.OtherPids = delegate { return new List<int>(); };
            T.Equal(null, j.CloseOthers(), "no other windows, nothing to do");

            // The Close step of the job: its problem is shown, Retry closes again, and nothing is installed without it.
            string dir = Path.Combine(Path.GetTempPath(), "pxevice-test-" + Guid.NewGuid().ToString("N"), "PxeVice-update-9.1.0");
            Directory.CreateDirectory(dir);
            try
            {
                string[] a2 = { "--apply-update", "msi:" + new string('a', 64), Path.Combine(dir, "PxeVice.msi"), "/t/PxeVice.exe", "1" };
                UpdateJob k = new UpdateJob(a2);
                int closes = 0, installs = 0, starts = 0;
                k.Close = delegate { return ++closes == 1 ? UpdateJob.ResetInOtherWindow : null; };
                k.Install = delegate { installs++; return null; };
                k.StartAgain = delegate { starts++; return null; };
                k.ForgetExpected = delegate { };
                FakeUi ui = new FakeUi();
                ui.Answers.Enqueue(UpdateChoice.Retry);
                k.Run(ui);
                T.Equal("Closing,Failed:" + UpdateJob.ResetInOtherWindow + ",Closing,Installing,Starting,Finish", string.Join(",", ui.Log.ToArray()), "Retry closes again, then installs");
                T.Check(k.Result == 0 && closes == 2 && installs == 1, "the update goes through after the reset has finished");

                k = new UpdateJob(a2);
                closes = 0; installs = 0; starts = 0;
                int forgot = 0;
                k.Close = delegate { closes++; return UpdateJob.CloseOtherWindows; };
                k.Install = delegate { installs++; return null; };
                k.StartAgain = delegate { starts++; return null; };
                k.ForgetExpected = delegate { forgot++; };
                ui = new FakeUi();
                k.Run(ui);
                T.Check(installs == 0 && starts == 1 && forgot == 1 && k.Result == 1, "a window that stays open: nothing is installed, PxeVice starts again, result 1");
            }
            finally { TryDelete(Path.GetDirectoryName(dir)); }
        }

        static void Notes()
        {
            // The changelog is inside the program.
            string log = ReleaseNotes.Changelog;
            T.Check(log.Contains("## PxeVice 2.0.0"), "the changelog is an embedded resource");
            List<ReleaseNotes.NoteVersion> vs = ReleaseNotes.Versions(log, Cli.Version);
            T.Check(vs.Count >= 3, "the changelog has versions");
            for (int i = 1; i < vs.Count; i++) T.Check(Updater.IsNewer(vs[i - 1].Version, vs[i].Version), "newest first: " + vs[i - 1].Version + " before " + vs[i].Version);

            string md =
                "# Title **bold**\n\n## Part\n\n### Small\n\nText with `code` and a [link](https://example.com/x) and **bold words**.\nSecond line.\n\n"
                + "- one\n- two **bold**\n    - nested\n        - deeper\n\n| Product code | {ABC} |\n|---|---|\n| Name | Value |\n\n```\nline 1\n  line 2\n```\n![pic](x.png)\n";
            List<NoteBlock> b = ReleaseNotes.Parse(md);
            T.Equal(NoteKind.Heading, b[0].Kind, "# is a heading");
            T.Check(b[0].Runs.Count == 2 && b[0].Runs[1].Bold && b[0].Runs[1].Text == "bold", "bold in a heading");
            T.Equal(NoteKind.Heading, b[1].Kind, "## is a heading");
            T.Equal(NoteKind.Subheading, b[2].Kind, "### is a subheading");
            T.Equal(NoteKind.Paragraph, b[3].Kind, "a paragraph");
            List<NoteRun> p = b[3].Runs;
            T.Check(p[0].Text == "Text with " && !p[0].Bold && p[1].Code && p[1].Text == "code", "`code` is a code run");
            NoteRun link = p.Find(delegate (NoteRun r) { return r.Url != null; });
            T.Check(link != null && link.Text == "link" && link.Url == "https://example.com/x", "a link run has its text and address");
            NoteRun bold = p.Find(delegate (NoteRun r) { return r.Bold; });
            T.Check(bold != null && bold.Text == "bold words", "**bold** is a bold run");
            T.Check(p[p.Count - 1].Text.Contains("Second line."), "lines of one paragraph are joined");
            T.Check(b[4].Kind == NoteKind.Bullet && b[4].Depth == 0 && b[5].Depth == 0, "bullets");
            T.Check(b[5].Runs.Exists(delegate (NoteRun r) { return r.Bold; }), "bold in a bullet");
            T.Check(b[6].Depth == 1 && b[7].Depth == 2, "nested bullets have a depth");
            T.Check(b[8].Kind == NoteKind.Row && b[8].Cells.Count == 2 && b[8].Cells[0][0].Text == "Product code", "a table row has cells");
            T.Check(b[9].Kind == NoteKind.Row && b[9].Cells[1][0].Text == "Value", "the rule line of a table is skipped");
            T.Check(b[10].Kind == NoteKind.Code && b[10].Lines.Count == 2 && b[10].Lines[1] == "  line 2", "a code block keeps its lines");
            T.Equal(11, b.Count, "a picture line is skipped");

            T.Check(ReleaseNotes.IsWebLink("https://github.com/a") && !ReleaseNotes.IsWebLink("http://github.com/a") && !ReleaseNotes.IsWebLink("javascript:alert(1)")
                && !ReleaseNotes.IsWebLink("file:///C:/x") && !ReleaseNotes.IsWebLink("C:\\Windows\\notepad.exe") && !ReleaseNotes.IsWebLink(null) && !ReleaseNotes.IsWebLink("https://a b"), "only https links can be opened");

            string body = "### Verify this download\n\nHash text\n\n```\nsha\n```\n\n### What's new\n\n- one\n- two\n\n### Deployment\n\n| Product code | x |\n\n### SHA256\n\nabc";
            T.Equal("- one\n- two", ReleaseNotes.FromRelease(body), "release notes: no verify part, stop at Deployment");
            T.Equal("- one\n\n- two", ReleaseNotes.FromRelease("- one\n\n- two\n\n### SHA256\n\nabc"), "release notes stop at SHA256");
            T.Equal(null, ReleaseNotes.FromRelease(null), "no body, no notes");
            T.Equal(null, ReleaseNotes.FromRelease("### Verify this download\n\nonly this"), "only the verify part: no notes");
            T.Equal(null, ReleaseNotes.FromRelease("\n\n"), "blank body, no notes");

            string cl = "# Changelog\n\n## PxeVice 3.0.0\n\n1 December 2026.\n\nIntro.\n\n| Product code | {A} |\n| Name | PxeVice |\n\n- new\n\n## PxeVice 2.0.0\n\n24 November 2026.\n\n- old\n\n## Other 9.9.9\n\n- x\n\n## PxeVice 1.0.0\n\n- first\n";
            string d0;
            List<ReleaseNotes.NoteVersion> v = ReleaseNotes.Versions(cl, "2.0.0");
            T.Equal(3, v.Count, "three PxeVice versions");
            T.Check(v[0].Version == "3.0.0" && !v[0].Current && v[1].Current && !v[2].Current, "the version in use is marked");
            T.Equal("1 December 2026", v[0].Date, "the date line is taken out");
            T.Equal("PxeVice 3.0.0", v[0].Title, "the title");
            T.Check(!v[0].Body.Contains("Product code") && !v[0].Body.Contains("PxeVice |") && v[0].Body.Contains("- new"), "Tidy drops the product code table");
            T.Equal(null, v[2].Date, "no date line, no date");
            T.Check(ReleaseNotes.Tidy("| a | b |\n| c | d |", out d0) == "| a | b |\n| c | d |", "another table is kept");
            T.Equal("## PxeVice 2.0.0\n\n24 November 2026.\n\n- old", ReleaseNotes.Section(cl, "2.0.0"), "one section");
            T.Check(ReleaseNotes.Sections(cl, "1.0.0", "2.0.0").StartsWith("## PxeVice 2.0.0") && !ReleaseNotes.Sections(cl, "1.0.0", "2.0.0").Contains("3.0.0"), "sections after one version up to another");
            string d;
            T.Equal("Intro.", ReleaseNotes.Tidy("## PxeVice 3.0.0\n\n1 December 2026.\n\nIntro.\n", out d), "Tidy drops the title and the date");
            T.Equal("1 December 2026", d, "and gives the date");
            T.Equal(0, ReleaseNotes.Versions("no versions here", "1.0.0").Count, "text without versions");

            // Long words are broken to fit.
            List<string> parts = ReleaseNotes.BreakWord("abcdefghij", 3, delegate (string s) { return s.Length; });
            T.Equal("abc|def|ghi|j", string.Join("|", parts.ToArray()), "BreakWord splits a long word");
            T.Equal("a|b", string.Join("|", ReleaseNotes.BreakWord("ab", 0, delegate (string s) { return s.Length; }).ToArray()), "BreakWord makes progress even when nothing fits");
            T.Equal("word", string.Join("|", ReleaseNotes.BreakWord("word", 10, delegate (string s) { return s.Length; }).ToArray()), "a word that fits stays whole");

            T.Equal("1 older version is in the [changelog on GitHub](" + ReleaseNotes.ChangelogUrl + ").", ReleaseNotes.OlderText(1), "one older version");
            T.Check(ReleaseNotes.OlderText(4).StartsWith("4 older versions are in the"), "four older versions");
            T.Equal(6, ReleaseNotes.MaxVersions, "What's new shows six versions");
            T.Check(ReleaseNotes.ChangelogUrl == "https://github.com/Baldissera88/PxeVice/blob/main/CHANGELOG.md", "link to the changelog on GitHub");
        }
    }
}
