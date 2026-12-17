namespace PxeVice
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;

    // Why PxeVice does not ask GitHub now, as far as the version card is concerned.
    public enum UpdateBlock
    {
        None, Setting, Policy, Gate
    }

    // What the version card on the Start page shows.
    public enum CardState
    {
        Checking, UpToDate, Available, CouldNotCheck, TurnedOff, Gated
    }

    // A button of the card. The window decides what each one does.
    public enum CardButton
    {
        Install, WhatsNew, ReleasePage, Retry, CheckNow
    }

    // The words and the buttons of the version card, the same in every Vice tool: the installed version, how it was installed,
    // and one line for the update. No window code is in here, so the tests can read every state.
    public sealed class VersionCard
    {
        public CardState State = CardState.Checking;
        // For TurnedOff: true when the policy DisableUpdateCheck did it, false when the setting in PxeVice did.
        public bool ByPolicy;
        public string Version;
        // As written in the first line, such as "17 December 2026". Empty when it is not known.
        public string BuildDate;
        // True for the MSI install, false for the exe.
        public bool Msi;
        // When the last check ended, in local time, and the version it found when that is newer.
        public DateTime? CheckedLocal;
        public string Available;
        // Why the check failed, without a full stop. Empty for the usual: GitHub could not be reached.
        public string Reason;
        // True when Install is allowed (the setting, the policy and the device), so that the card offers Install and not Release page.
        public bool CanInstall;

        public const string DefaultReason = "GitHub could not be reached";

        public string InstallType { get { return Msi ? "MSI" : "exe"; } }

        // "Installed: 3.1.0 (MSI), 17 December 2026"
        public string FirstLine()
        {
            string s = "Installed: " + Version + " (" + InstallType + ")";
            if (!string.IsNullOrEmpty(BuildDate)) s += ", " + BuildDate;
            return s;
        }

        // The update line, or "" for a card that shows the version only.
        public string StatusLine(DateTime nowLocal)
        {
            switch (State)
            {
                case CardState.Checking: return "Checking for updates\u2026";
                case CardState.UpToDate: return "Up to date" + CheckedPart(nowLocal);
                case CardState.Available: return Available + " is available";
                case CardState.CouldNotCheck: return "Could not check: " + (string.IsNullOrEmpty(Reason) ? DefaultReason : Reason.TrimEnd('.'));
                case CardState.TurnedOff: return ByPolicy ? "Update check turned off by your organization" : "Update check turned off in Settings";
                default: return "";
            }
        }

        // ", checked at 08:41", with the day when the check was not today.
        string CheckedPart(DateTime nowLocal)
        {
            if (!CheckedLocal.HasValue) return "";
            DateTime c = CheckedLocal.Value;
            string s = ", checked at " + c.ToString("HH:mm", CultureInfo.InvariantCulture);
            if (c.Date != nowLocal.Date) s += " on " + c.ToString("d MMMM", CultureInfo.InvariantCulture);
            return s;
        }

        // Both lines, one under the other.
        public string Text(DateTime nowLocal)
        {
            string status = StatusLine(nowLocal);
            return status.Length == 0 ? FirstLine() : FirstLine() + "\n" + status;
        }

        public List<CardButton> Buttons()
        {
            List<CardButton> l = new List<CardButton>();
            switch (State)
            {
                case CardState.Gated: break;
                case CardState.Available:
                    l.Add(CanInstall ? CardButton.Install : CardButton.ReleasePage);
                    l.Add(CardButton.WhatsNew);
                    break;
                case CardState.CouldNotCheck: l.Add(CardButton.Retry); break;
                case CardState.TurnedOff:
                    if (!ByPolicy) l.Add(CardButton.CheckNow);
                    break;
                default: l.Add(CardButton.CheckNow); break;
            }
            return l;
        }

        public static string Label(CardButton b)
        {
            switch (b)
            {
                case CardButton.Install: return "Install";
                case CardButton.WhatsNew: return "What's new";
                case CardButton.ReleasePage: return "Release page";
                case CardButton.Retry: return "Retry";
                default: return "Check now";
            }
        }

        // The card for a check that ended, or for a check that is not made. block is why PxeVice does not ask now (None when it does).
        public static VersionCard Make(string version, string buildDate, bool msi, UpdateBlock block, UpdateInfo r, bool canInstall)
        {
            VersionCard c = new VersionCard();
            c.Version = version;
            c.BuildDate = buildDate;
            c.Msi = msi;
            if (block == UpdateBlock.Gate) c.State = CardState.Gated;
            else if (block != UpdateBlock.None) { c.State = CardState.TurnedOff; c.ByPolicy = block == UpdateBlock.Policy; }
            else if (r == null) c.State = CardState.Checking;
            else
            {
                if (r.CheckedUtc != default(DateTime)) c.CheckedLocal = r.CheckedUtc.ToLocalTime();
                if (r.Error != null)
                {
                    c.State = CardState.CouldNotCheck;
                    c.Reason = r.Error == "GitHub could not be reached." ? null : r.Error.TrimEnd('.');
                }
                else if (r.Newer) { c.State = CardState.Available; c.Available = r.Latest; c.CanInstall = canInstall; }
                else c.State = CardState.UpToDate;
            }
            return c;
        }
    }
}
