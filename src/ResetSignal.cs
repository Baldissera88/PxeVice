namespace PxeVice
{
    using System;
    using System.Globalization;
    using System.Threading;

    // Tells other PxeVice processes, such as the update helper, that this one is running a reset. A named mutex lives as long as
    // the reset runs, and goes with the process if it dies, so the signal can never be left on.
    public static class ResetSignal
    {
        static readonly object gate = new object();
        static Mutex held;
        static int depth;

        public static string NameFor(int pid)
        {
            return "Local\\PxeViceResetRunning-" + pid.ToString(CultureInfo.InvariantCulture);
        }

        // Called when a reset starts and when it ends. Calls nest.
        public static void Begin()
        {
            lock (gate)
            {
                depth++;
                if (held != null) return;
                try { held = new Mutex(false, NameFor(System.Diagnostics.Process.GetCurrentProcess().Id)); }
                catch (Exception) { held = null; }
            }
        }

        public static void End()
        {
            lock (gate)
            {
                if (depth > 0) depth--;
                if (depth > 0 || held == null) return;
                try { held.Dispose(); } catch (Exception) { }
                held = null;
            }
        }

        // True when that PxeVice process is running a reset now.
        public static bool IsRunning(int pid)
        {
            try
            {
                using (Mutex m = Mutex.OpenExisting(NameFor(pid))) return true;
            }
            catch (WaitHandleCannotBeOpenedException) { return false; }
            catch (Exception) { return false; }
        }
    }
}
