# W2 notes: update and release notes

## Built
- Updater.cs: AllowedUrl / NextUrl (https, github.com, api.github.com, *.githubusercontent.com, default port, no user info), requests with AllowAutoRedirect=false and at most 5 redirects, 256 MB / 16 MB / 64 KB limits; pre-releases, drafts, `-suffix` tags and another repository's html_url or files are refused; StillPublishing (a release without SHA256SUMS.txt and without GitHub digests is not offered and the check is not counted); Prepare(r, installed, report, cancelled, out hash); OpenChecked (hash checked again, file held with FileShare.Read until msiexec or the copy ends); HelperArgs(file, hash, target, pid, reopen); Quote; ExitProblem (1602/1603/1618/1223/1638, 3010/1641 are fine); ExpectedPref "UpdateExpected" + NotInstalled; FirstCheckAfter 8 s, CheckEvery 6 h; UpdatesRoot = %LOCALAPPDATA%\PxeVice\Updates. DueAt (once a day) is gone.
- Gates: `Updater.CheckGate` / `Updater.InstallGate` (Func<string>) are set by MainForm.StartUpdateCheck to DeviceGate.ForThisDevice (SYSTEM, WinPE, OOBE/ESP, task sequence, shot run). The command line (`/checkupdate`) leaves them empty, so Cli.cs needed no change. Policies DisableUpdateCheck / DisableUpdateInstall and the prefs UpdateCheck / UpdateInstall / UpdateChecked are unchanged.
- UpdateJob: five steps (Closing, Installing, Starting shown by the helper; Downloading and Checking by PxeVice's own window). `msiexec /i "<msi>" /qn /norestart /l*v "<dir>\install.log"` with runas while the checked MSI is held. Helper arguments: `--apply-update msi|exe[:sha256] "<file>" "<target>" <pid> ["--select" "<machine>"]`. The 2.0 form (5 arguments, no hash) is still read; without a hash the file is held but not re-hashed. Only `--select <name>` is passed on to the new PxeVice.
- ReleaseNotes.cs (pure): Parse, FromRelease, Tidy, Versions (Current flag), Section(s), BreakWord, IsWebLink (https only), OlderText, MaxVersions = 6, Changelog from resource `PxeVice.CHANGELOG.md`.
- Ui.Notes.cs: NotesView, NotesCard, IntroText, NotesForm (What's new: 6 newest versions + "N older versions are in the changelog on GitHub").
- Ui.Updater.cs: UpdaterForm (mark, five-step list, themed bar that fills with the download or moves, Retry / Show the log / Release page on failure, same window in PxeVice and in the helper).
- Ui.Update.cs: UpdateDialog (question before install; Install = Yes, Release page = No).
- Ui.UpdateHost.cs: MainForm timer (8 s, then 6 h), banner "PxeVice X is available" with the Update button, InstallUpdate / RunUpdate, wait while ResetRunning, "version did not change" message at next start (and UsageCounter "update_installed" when it did), partials ShowWhatsNew, HelpMenuUpdate (What's new..., Check for updates now), PaletteUpdate (Update PxeVice to X, Check for updates now, What's new in PxeVice). Static `UpdateHost` (Choose, ShowNotes, OpenRelease, DemoInfo, ShotPage, Install hook).
- Ui.SettingsUpdates.cs: "What's new" row with Show; Update button asks, then installs after Settings has closed (at once when Settings is embedded).
- Ui.UpdateHelper.cs: UpdateHelper.Run now shows UpdaterForm with the saved theme.
- Fixed on the way: the old UpdateDialog's Release page button called MainForm.OpenPath, which opens nothing for a URL. It uses Process.Start through UpdateHost.OpenRelease now.
- Tests: tests/UpdateTests30.cs (182 checks) and UpdaterTests.cs adapted (notes are markdown now, DueAt removed, HelperArgs has 5 arguments). Final count: 756 passed, 0 failed.

## Not built, and why
- The `--select <machine>` that the new PxeVice is started with is read by Program.Main into Start.Select but only used in a shot run. Applying it in a normal start needs MainForm (see snippet 3). Until then the update works and the selection is not restored.
- Settings > Updates texts live in SettingsCatalog.cs (W3): "updatecheck" still says "Once a day when PxeVice opens". It should say "8 seconds after PxeVice opens, then every 6 hours".
- The update from 2.0 to 3.0 still shows the 2.0 helper window (the helper is a copy of the running 2.0 exe); it already reads and writes nothing new. From 3.0 on the new window is used.
- No Cli.cs change: /checkupdate prints r.Error, which now also carries "being published".

## Integration (lead / W1)
1. Screenshot pages, in MainForm.Shot's `switch (o.Page)` (Ui.MainForm.cs):
```
case "update": case "updatenotes": case "whatsnew": page = UpdateHost.ShotPage(o.Page, theme, o.Select); break;
```
`--page update --select installing|downloading|checking|closing|starting|failed|failed-exe`, `--page updatenotes`, `--page whatsnew`. Rendered and checked under Xvfb in light and Vice themes. Add the three values to the Cli.cs shot help. In `Shot()` the `--select` loop also runs for these pages and finds no machine, which is harmless.
2. Palette: call `PaletteUpdate(list);` where the palette entries are built (W1). It adds the entries to Actions and Help itself. `ShowWhatsNew()` is implemented, so Help > Keyboard... style pages in W1 can call it.
3. Selected machine after an update, once data is bound (for example in the first Bind, or AfterBind in W4's part), only when `Program.Start.Shot == null`:
```
if (Program.Start.Select != null && Program.Start.Shot == null && !selectApplied) { selectApplied = true; tabs.Selected = TabMachines; foreach (Machine m in data.Machines) if (string.Equals(m.Name, Program.Start.Select, StringComparison.OrdinalIgnoreCase)) { Reveal(m); break; } }
```
In the new layout use W1's page switch instead of `tabs.Selected`.
4. `StartUpdateCheck()` is still called from the Shown handler (`!demo && Shot == null`); `ShowUpdate()` from BannerClick. If W1 moves the banner into the new layout, the "Update" banner action keeps working as long as `Banner(text, false, "Update")` and `BannerClick` stay. W1 needs `machines.SelectedItems` (a Table<Machine>) to keep existing: SelectedMachineName() reads it.
5. MainForm closing: after handoff the window calls `Hide(); Close();`. ClosingOps / usage flush run as for any close.
6. The usage part (W4) can add `UsageCounter.Add("check")` in CheckUpdatesNow if wanted; "update_installed" is already counted.

## Check on real Windows
- msiexec /qn with runas while the MSI is held open (FileShare.Read): that msiexec can still read it; UAC prompt appears behind or over the update window; the 1223 message when UAC is declined.
- File lock on Mono is checked in the tests; on Windows verify that File.Copy over PxeVice.exe works while the checked copy is held (exe path), and that the helper window appears at the same place as PxeVice's own (CenterScreen both).
- The helper window handoff: PxeVice's window waits until the helper's MainWindowHandle exists (5 s at most), then closes.
- Proxy with credentials: the redirects are now followed by hand with the same proxy settings.
- Release page link, https links in the notes, Show the log (explorer /select).
- 100 / 125 / 150 % scaling of UpdaterForm and the notes cards; Mono drawing differs from Windows.
- The update waits while a reset runs: start a reset, press Update, expect the message; after the reset it installs.
- Gate: run as SYSTEM, in WinPE or during OOBE to see "Not ..." instead of a check; a shot run does not check.
- Narrator: the step list is painted text and not exposed (W3's accessibility work can add names to UpdateStepList).
