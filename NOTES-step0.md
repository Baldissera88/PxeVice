# Step 0 notes (lead)

## Deviations from the plan
1. Extra hook in Ui.Hooks.cs: `partial void AppearanceReady(ref bool ready)` (SettingsDialog), implemented by W1 together with BuildAppearance, setting ready = true. Until then the Appearance subject is not listed in Settings and its two settings are left out of the search, so Settings looks exactly like 2.0. The catalog has the Appearance page and rows (the catalog test needs rows on every page). No placeholder text was added.
2. ReadFailed: when handled is true, Loaded() skips both the error banner and the "Reading failed" status line (the plan only says banner).
3. Settings id `settingsfile` already existed ("Where settings are stored"). The Export/Import row is `settingstransfer` (title "Settings file"). W3 may rename.
4. `updatecheck` text still says "Once a day when PxeVice opens" (W2 changes it to "8 seconds after PxeVice opens, then every 6 hours"; W3 owns SettingsCatalog.cs after Step 0, so W2 asks W3 or the lead).
5. New rows on existing pages (watchnotify..watchrows, usagedata, usagesent, settingstransfer, whatsnew) are in the catalog and can be found by the Settings search, but no row exists until W3/W4/W2 build them (Show opens the page without a highlight).
6. noticeHost is made by `MakeNoticeHost()` in Ui.Hooks.cs: Dock Top, AutoSize GrowAndShrink, invisible until a control is added, invisible again when the last one is removed. It is added to MainForm.Controls between `chips` and `banner`, so it sits directly under the banner.
7. ResetRunning / Offline are `public bool` fields (private ones give CS0414/CS0649 under -warnaserror while nothing uses them). ResetRunning is set in Run() and cleared first in Ran().
8. Unused public events (LayoutChanged, SidebarChanged, PageShown, LeaveRequested) have `#pragma warning disable 67` around them; the owner removes the pragma when the event is raised.
9. ShowWhatsNew, PaletteUpdate/PaletteSettings/PaletteOps have no call site yet: the palette (W1) calls the Palette* hooks, and ShowWhatsNew is called by W2/W1 (Help menu, palette, first start).
10. UsageCounter.Add("copy_user") is in Ui.Dialogs.cs (ResetDialog, the "Tell the user how to boot" menu), Add("health") in Ui.Health.cs, because the code is there. "check" is counted in StartCheck (first check of a machine per read), "ticket" in Run() when the ticket is not empty, "settings" in OpenSettings, "start" and "demo" in Shown.
11. OpenSettings stays in Ui.MainForm.cs (W1) and calls WireSettings(d) before ShowDialog and AfterSettings(d) after it; the two methods are in Ui.SettingsHost.cs (W3).
12. DeviceGate: `DeviceContext` (like UpdateContext), `Reason`, `InstallReason`, `ReadDevice(c, Func<string,string,string> read, user, system, tsRunning)`, `ForThisDevice(screenshot, ignorePolicy[, install])`, `DeviceGate.ReadRegistry` (replaceable). The reader takes (path, name); name null/"" asks whether the key exists ("" = yes, null = no). Policy is the update policy Updater.PolicyKey / DisableUpdateCheck.
13. LayoutChoice takes Func<string,string> (PxePolicy.ReadText) instead of IRegSource: `FromPolicy()` and `FromPolicy(Func<string,string>)`. Resolve/Picked/CanSwitch as in TrackVice.
14. Cli.Help gets four rows (--layout, --fold, --watch, --shot with its options including --offline). There is no separate "shot section" in PxeVice's help table.
15. ShownPath.Self/Pretend are set in Program.Main after `demo` is known (Pretend = demo || --shot).
16. Program.Main parses --layout/--fold/--watch/--offline with `--` only (like --shot), not with `/`.
17. Test count 490 -> 574 (GateTests, plus the catalog checks that now cover the new settings and page).

## Final hook signatures (src/Ui.Hooks.cs)
MainForm:
- partial void ReadStarted(bool quiet);                       called in Reload() right after busy = true
- partial void ReadFailed(Exception err, bool connectFailed, bool quiet, ref bool handled);   in Loaded(), err != null
- partial void AfterBind(SiteData d, bool quiet);             last line of Bind()
- partial void WatchChanged(bool on);                         in SetWatch(), before the quiet Reload
- partial void OpsKey(Keys keyData, ref bool handled);        first thing in ProcessCmdKey's try
- partial void StartOps();                                    last line of the Shown handler
- partial void ClosingOps();                                  first line of OnFormClosing
- partial void PaletteUpdate(List<CommandEntry> l);  PaletteSettings(...);  PaletteOps(...);   no caller yet (W1)
- partial void HelpMenuUpdate(ContextMenuStrip m);  HelpMenuOps(ContextMenuStrip m);   in HelpMenu(), after "Tell the author", before the About separator
- partial void ShowWhatsNew();                                no caller yet
- readonly Panel noticeHost; public bool ResetRunning; public bool Offline;
SettingsDialog (public sealed partial):
- partial void BuildAppearance(List<Control> l);              Built(), case Appearance
- partial void AppearanceReady(ref bool ready);               constructor (new, see deviation 1)
- partial void BuildUsageRows(List<Control> l);               end of BuildData
- partial void BuildWatchWindowRows(List<Control> l);         end of BuildWatch
- public string LayoutNow, LayoutPicked; public event EventHandler LayoutChanged, SidebarChanged;
Other frozen stubs: UsageCounter.Add(string) (Usage.cs); ThemedScroll.Attach (Ui.ThemedScroll.cs); PageForm.Embedded / EmbedIn(Control) / LeaveRequested (Ui.Pages.cs); SettingsDialog.ApplyEmbeddedLook() / PageShown (Ui.Settings.cs; ShowPage(string id, string highlight) already existed).
CommandEntry: Group, Title, Detail, Keywords, Hint, Glyph, GroupLabel, Found, Enabled, `Action Run`, Tag. CommandGroups: Pages, Machines, Actions, Settings, Help (Order, EmptyLimit).

## Files each workstream touches (from Step 0)
- W1: Ui.MainForm.cs, Ui.Header.cs, Ui.Overview.cs, Ui.Dialogs.cs, Ui.Health.cs, Overview.cs, ShellModel.cs, CommandSearch.cs, new Ui.Shell*.cs, Ui.V3*.cs, Ui.CommandPalette.cs, Ui.SettingsAppearance.cs (implements BuildAppearance + AppearanceReady), HelpTexts.cs, tests/ShellTests.cs.
- W2: Updater.cs, Ui.Update.cs, Ui.UpdateHost.cs (moved code), Ui.UpdateHelper.cs (moved code), Ui.SettingsUpdates.cs (moved BuildUpdates), Ui.Updater.cs, ReleaseNotes.cs, Ui.Notes.cs, DeviceGate.cs, Cli.cs (update code), tests/UpdateTests30.cs, tests/UpdaterTests.cs.
- W3: Ui.Settings.cs, Ui.SettingsParts.cs, Ui.SettingsHost.cs (moved code), Ui.Pages.cs, Ui.Controls.cs, Ui.Theme.cs, Palettes.cs, Ui.ThemePicker.cs, Ui.DialogFit.cs, NarrowFit.cs, SettingsCatalog.cs, AccessText.cs, SettingsPolicy.cs, SettingsPageState.cs, SettingsTransfer.cs, ScrollMath.cs, ColumnFit.cs, RowFit.cs, Ui.ThemedScroll.cs, tests/SettingsTests30.cs, tests/SettingsTests.cs, tests/ThemeTests.cs.
- W4: Offline.cs, Ui.Offline.cs, PxeWatch.cs, Ui.Watch.cs, Ui.Export.cs (moved code), Usage.cs, Ui.Usage.cs, Ui.SettingsUsage.cs (BuildUsageRows, BuildWatchWindowRows), Report.cs, Engine.cs, PxeLog.cs, tests/OpsTests.cs.
- Lead only: Ui.Hooks.cs, Program.cs, Cli.cs help rows, policy/*.admx/.adml, tests/Harness.cs, tests/run.sh, build.sh, build.ps1, ShownPath.cs, tests/GateTests.cs.
