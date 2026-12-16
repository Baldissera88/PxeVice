namespace PxeVice
{
    using System;

    // When the site may be changed. A reset in progress and a read both use the site that is open now, so it is not switched,
    // reconnected or disposed until they have finished.
    public sealed class SiteSwitchGate
    {
        // A change that came while busy waits here and is done when the window is free.
        public bool Pending { get; private set; }
        public bool AccountPending { get; private set; }
        int generation;

        // The number of the site in use. A read remembers it when it starts, and is dropped when it is not the same when it ends.
        public int Generation { get { return generation; } }

        public static string Reason(bool resetRunning, bool busy)
        {
            if (resetRunning) return "A reset is running. Change the site when it has finished.";
            if (busy) return "PxeVice is reading the site. Change the site when it has finished.";
            return null;
        }

        // For a switch that has not changed anything yet, such as the Site menu or the palette: null to go on, or why not.
        public string Check(bool resetRunning, bool busy)
        {
            return Reason(resetRunning, busy);
        }

        // For a change that is already saved, such as an edit in Settings: null to do it now, or the line to show when it waits.
        public string Request(bool resetRunning, bool busy, bool useAccount)
        {
            string why = Reason(resetRunning, busy);
            if (why == null) return null;
            Pending = true;
            if (useAccount) AccountPending = true;
            return resetRunning ? "The change of the site applies when the reset has finished." : "The change of the site applies when the read has finished.";
        }

        // True when a change that waited can be done now. useAccount tells whether it also changes the account.
        public bool Take(bool busy, out bool useAccount)
        {
            useAccount = false;
            if (!Pending || busy) return false;
            useAccount = AccountPending;
            Pending = false;
            AccountPending = false;
            return true;
        }

        // The site is switched or reconnected: reads that started before are no longer wanted.
        public int Next()
        {
            return ++generation;
        }

        public bool IsStale(int started)
        {
            return started != generation;
        }
    }

    // What happens to the saved site in use when the site fields were changed in Settings.
    public static class SiteEdit
    {
        public enum Outcome
        {
            // The site fields were not changed, or the site in use has no saved copy.
            Nothing,
            // A change typed in the fields goes into the saved copy of the site in use too, so that it stays what the name says.
            SaveCopy,
            // An import or a reset: the fields no longer are what the saved site holds. The saved site is left as it was, and the
            // window shows the server, not its name.
            Detach
        }

        public static Outcome After(bool siteChanged, bool imported, string name, bool savedCopyExists)
        {
            if (!siteChanged) return Outcome.Nothing;
            if (imported) return string.IsNullOrEmpty(name) ? Outcome.Nothing : Outcome.Detach;
            return !string.IsNullOrEmpty(name) && savedCopyExists ? Outcome.SaveCopy : Outcome.Nothing;
        }
    }
}
