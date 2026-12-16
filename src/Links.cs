namespace PxeVice
{
    using System;

    // Which links PxeVice opens on its own: https links on github.com, such as its project page, the releases and the issues.
    // Any other link is refused and the status line says so.
    public static class Links
    {
        public const string Refused = "PxeVice opens only links to github.com. This one was not opened.";

        public static bool IsGitHub(string url)
        {
            if (string.IsNullOrEmpty(url) || url.Length > Feedback.MaxIssueUrl + 512) return false;
            foreach (char c in url) if (c <= ' ' || c == '"' || c == '<' || c == '>' || c == '\\' || c > '~') return false;
            Uri u;
            if (!Uri.TryCreate(url, UriKind.Absolute, out u)) return false;
            if (u.Scheme != Uri.UriSchemeHttps || u.UserInfo.Length > 0 || !u.IsDefaultPort) return false;
            return string.Equals(u.Host, "github.com", StringComparison.OrdinalIgnoreCase);
        }
    }
}
