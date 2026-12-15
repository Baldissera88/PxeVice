namespace PxeVice
{
    using System;

    // Which layout PxeVice shows: the classic one, or the new one with a sidebar.
    public static class LayoutChoice
    {
        public const string Classic = "classic", New = "new";
        public const string PrefKey = "Layout";
        public const string PolicyValue = "Layout";

        // The layout the policy sets: "classic", "new", or null when it is not set or not known.
        public static string FromPolicy()
        {
            return FromPolicy(PxePolicy.ReadText);
        }

        public static string FromPolicy(Func<string, string> read)
        {
            if (read == null) return null;
            try { return Norm(read(PolicyValue)); }
            catch (Exception) { return null; }
        }

        static string Norm(string s)
        {
            if (s == null) return null;
            s = s.Trim();
            if (string.Equals(s, Classic, StringComparison.OrdinalIgnoreCase)) return Classic;
            if (string.Equals(s, New, StringComparison.OrdinalIgnoreCase)) return New;
            return null;
        }

        // A screenshot run with --layout wins; then the policy; then --layout for this run; then the saved choice; else classic.
        public static string Resolve(string policy, string pref, string cli, bool shot)
        {
            string c = Norm(cli);
            if (shot && c != null) return c;
            string p = Norm(policy);
            if (p != null) return p;
            if (c != null) return c;
            return Norm(pref) ?? Classic;
        }

        // The layout to switch to after the saved choice changed (an import or a reset), or null when the window already
        // shows it. now: the layout shown; saved: the new saved value (null or not known is classic).
        public static string Picked(string now, string saved)
        {
            string want = Norm(saved) ?? Classic;
            return want == (Norm(now) ?? Classic) ? null : want;
        }

        // False when the policy decides the layout.
        public static bool CanSwitch(string policy)
        {
            return Norm(policy) == null;
        }
    }
}
