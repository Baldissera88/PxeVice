namespace PxeVice
{
    using System;
    using System.Collections.Generic;

    // One value under HKLM\SOFTWARE\Policies\PxeVice that PxeVice reads, and the setting it fixes.
    public sealed class PolicyDef
    {
        // The registry value, which is also the policy name in the ADMX.
        public string Name;
        // The ID of the setting in SettingsCatalog that the policy fixes. Empty when it fixes no setting.
        public string Setting;
        // REG_DWORD or REG_SZ, as the ADMX writes it.
        public string Kind;
        // The values the ADMX can write. Null for a number.
        public string[] Values;
        // The first version that reads it, such as 2.0.
        public string Since;
    }

    // A setting the administrators have fixed: the policy and the value PxeVice uses, as Settings shows it.
    public sealed class PolicyLock
    {
        public PolicyDef Policy;
        public string Value;
    }

    // Every policy PxeVice reads, in one list, so Settings can show what is fixed and a test can hold the ADMX to it.
    public static class SettingsPolicy
    {
        public const string AdmxKey = @"Software\Policies\PxeVice";

        public static readonly PolicyDef[] All =
        {
            Def(Updater.PolicyCheck, "updatecheck", "REG_DWORD", "1.5", "1", "0"),
            Def(Updater.PolicyInstall, "updateinstall", "REG_DWORD", "1.5", "1", "0"),
            Def(LayoutChoice.PolicyValue, "layout", "REG_SZ", "3.0", "Classic", "New"),
            Def("DisableUsageData", "usagedata", "REG_DWORD", "3.0", "1", "0"),
            Def(PxePolicy.ReadOnlyName, "", "REG_DWORD", "2.0", "1", "0"),
            Def(PxePolicy.NoDeleteName, "", "REG_DWORD", "2.0", "1", "0"),
            Def(PxePolicy.RequireTicketName, "", "REG_DWORD", "2.0", "1", "0"),
            Def(PxePolicy.MaxMachinesName, "", "REG_DWORD", "2.0"),
        };

        static PolicyDef Def(string name, string setting, string kind, string since, params string[] values)
        {
            PolicyDef p = new PolicyDef();
            p.Name = name;
            p.Setting = setting;
            p.Kind = kind;
            p.Since = since;
            p.Values = values.Length == 0 ? null : values;
            return p;
        }

        public static PolicyDef Named(string name)
        {
            foreach (PolicyDef p in All) if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)) return p;
            return null;
        }

        public static PolicyDef For(string settingId)
        {
            if (string.IsNullOrEmpty(settingId)) return null;
            foreach (PolicyDef p in All) if (p.Setting == settingId) return p;
            return null;
        }

        // The lock on a setting, or null when no policy fixes it.
        public static PolicyLock Lock(string settingId)
        {
            PolicyDef p = For(settingId);
            if (p == null) return null;
            string value = null;
            try
            {
                switch (p.Setting)
                {
                    case "updatecheck":
                    case "updateinstall":
                    case "usagedata":
                        if (PxePolicy.Read(p.Name) != 0) value = "Off";
                        break;
                    case "layout":
                        string lay = LayoutChoice.FromPolicy();
                        if (lay != null) value = lay == LayoutChoice.New ? "New" : "Classic";
                        break;
                }
            }
            catch (Exception) { value = null; }
            if (value == null) return null;
            PolicyLock l = new PolicyLock();
            l.Policy = p;
            l.Value = value;
            return l;
        }

        // Every setting that a policy fixes now.
        public static List<PolicyLock> Locks()
        {
            List<PolicyLock> l = new List<PolicyLock>();
            foreach (PolicyDef p in All)
            {
                PolicyLock k = Lock(p.Setting);
                if (k != null) l.Add(k);
            }
            return l;
        }

        // The line a locked setting shows before its description.
        public static string Text(PolicyLock l)
        {
            if (l == null) return null;
            return "Locked: your organization has set it to " + l.Value + " with the policy " + l.Policy.Name + ".";
        }

        // The rules for a reset that an administrator has set, one line each, for the Reset subject.
        public static List<string> ResetRules()
        {
            List<string> l = new List<string>();
            try
            {
                if (PxePolicy.ReadOnly) l.Add("Read only: nothing can be changed (policy " + PxePolicy.ReadOnlyName + ").");
                if (PxePolicy.NoDeletion) l.Add("Devices cannot be deleted (policy " + PxePolicy.NoDeleteName + ").");
                if (PxePolicy.RequireTicket) l.Add("A ticket or reference is needed with every reset (policy " + PxePolicy.RequireTicketName + ").");
                int max = PxePolicy.MaxMachines;
                if (max > 0) l.Add("At most " + max + (max == 1 ? " machine" : " machines") + " in one reset (policy " + PxePolicy.MaxMachinesName + ").");
            }
            catch (Exception) { }
            return l;
        }
    }
}
