# W4 notes (operations: lost connection, Watch window, CSV, usage data)

## Built
- Offline.cs (pure): ConnectionLoss.Is / IsSqlNumber / IsHResult, ReadStatus, OfflineModel (keys "site" and "log:<server>"), OfflineText.Line, RetryGate, NetworkWatch.
  PxeLogStore.ReadResult / Servers / LostServers and the two calls in Engine.ReadLogs give each PXE point its own lost-connection state.
- Ui.Offline.cs: OfflineBar (in noticeHost) and the MainForm side. A lost connection with data on screen sets `Offline = true`, shows
  "No connection - showing what was read at HH:mm" with Retry and returns handled = true (no banner). A lost connection before the first
  read keeps the 2.0 banner (it names the error and has the Settings button) and only sets `Offline`, so the network watch still retries.
  Other errors keep the 2.0 banner. A good read clears it (AfterBind). Watch-timer reads that fail while offline are quiet. Network back
  reads again (quiet) at most every 10 s. A lost connection to one PXE point only names that point; `Offline` follows the site only.
  `--offline` with `--demo` or `--shot` shows the bar from StartOps (no change in MainForm needed).
- PxeWatch.cs (pure): WatchOptions, AwaitedMachine, BootAlerts (first read = baseline, each boot once, awaited machines always alert),
  AlertThrottle (10 s, "and N more"), WatchData.Hour (60 bars) / Newest, bounds parse.
- Ui.Watch.cs: WatchView, WatchForm (TopMost, pin, bounds in WatchWindowBounds), WatchTray. Ui.WatchHost.cs: the MainForm side.
  Opening the window turns Watch on. Closing it hides it and keeps watching when "Keep watching from the tray" is on, otherwise stops
  watching. The tray icon exists while watching with the window open or with the tray setting on (balloons need it); plain Watch with the
  tray off has no icon and no balloons, as in 2.0. Ctrl+Shift+W (OpsKey), Help menu, palette. `--watch` minimises the main window and opens the window.
- Report.CsvField (guard) and Report.MachinesCsv; Ui.Export.cs has "Machines on the list as CSV..." and "PXE boots as CSV..." (UTF-8 BOM).
- Usage.cs (pure) / Ui.Usage.cs: ConnectionInfo (same string as LogVice/TrackVice), UsageNames, UsageJson, UsageGate, UsageData, UsageText,
  Telemetry (runtime), UsageBar (the question, in noticeHost: Turn on / No thanks / What is sent), UsageForm (What is sent).
  UsageData.Gate and UsageGate refuse the demo, screenshot runs, SYSTEM, WinPE, OOBE/ESP and task sequences. The update-check policy does not count.
  Pref "UsageData" holds 1 or 0 (unset = not asked). Today is never sent; each finished day once; 7 days kept; HTTPS only.
- Ui.SettingsUsage.cs: BuildUsageRows (Usage data toggle, What is sent / Show) and BuildWatchWindowRows (4 toggles and the rows choice 3/5/8/12/20).
- Ui.Ops.cs: all hooks (ReadStarted, ReadFailed, AfterBind, WatchChanged, OpsKey, StartOps, ClosingOps, PaletteOps, HelpMenuOps).
- tests/OpsTests.cs: about 300 checks (574 -> 878). Includes a test that nothing from the demo site (names, MACs, GUIDs, servers, site code,
  user, PC name) reaches the preview, the sent message or any stored usage value, even when the crash exception message holds all of them.

## Not built, and why
- Counters `reset_delete`, `restart_pxe`, `palette`, `layout_new`, `settings_import`, `update_installed` are on the list, but the code that
  should call them is in W1/W2/W3 files. They are one-liners: `UsageCounter.Add("reset_delete")` etc. (see snippets).
- The `demo` counter can never count: a demo run is never counted or sent (rule from the task). It stays on the list.
- DisableUsageData=1 does not hide the Usage data row: it shows it switched off with "Your organization has turned usage data off with the
  policy DisableUsageData." That matches W3's "Locked by policy" rows. The question bar is never shown with the policy.
- No hiding of the main window to the tray with `--watch` (only minimised).
- Usage data is sent 20 s after start for finished days. A window that stays open for days sends today at the next start.

## Integration snippets
1. Ui.MainForm.cs Shot() (lead): add to the page switch, and add `|| o.Page == "usage"` to the size condition:
```
case "watch": page = ShotWatchWindow(); break;
case "usage": page = new UsageForm(theme, Telemetry.Data, UsageData.SampleId); break;
```
   `--page usage-ask` (the question bar) needs nothing: StartUsage sets Telemetry.ShotDemo for that page. `--offline` needs nothing.
   I did not run these two cases through MainForm.Shot (not my file); I checked the same forms with a small driver under Xvfb.
2. W1, Reset: disable with reason "No connection to the site." when `Offline` is true. `Offline` is set in UpdateOfflineBar, also after a
   quiet read, so refresh the button from the AfterBind side or poll it with the busy state.
3. W1, new layout: Ui.WatchHost.cs uses `tabs.Selected = TabRequests` in two places (OpenFromWatch and the balloon click). Replace by your
   page switch to "PXE boots" (then `requests.Select(r)`), or keep the tabs call if the tab strip still works when hidden.
   noticeHost holds up to two bars (offline, usage question), both Dock = Top; if you re-parent noticeHost, keep AutoSize.
4. W1: `UsageCounter.Add("palette")` when the palette opens, `UsageCounter.Add("layout_new")` when the new layout is switched on.
   Lead: `UsageCounter.Add("reset_delete")` / `("restart_pxe")` where a reset deletes devices / restarts the PXE service.
   W3: `UsageCounter.Add("settings_import")` after an import. W2: `UsageCounter.Add("update_installed")` at the start after an update.
   "start" is accepted as "starts"; Ui.MainForm.cs counts it before StartOps, which is too early (Telemetry has not started), so
   StartUsage counts "starts" itself.
5. W3: a Reset of the Usage data setting removes the pref (= not asked again at next start); the install ID and counts stay until
   usage data is turned off. Never export or import UsageData, UsageId, UsageDay, UsageCounts, UsagePending, UsagePendingCrash, WatchWindowBounds.
   Row titles must stay "Usage data", "What is sent", the five watch titles of the catalog (rows are bound by id in Bind()).
6. Crashes: Telemetry.Start hooks AppDomain.UnhandledException. If Program.cs has its own fatal handler it can also call `Telemetry.Crash(ex)`.
7. The Watch window follows the theme by comparing `theme` once a second; OfflineBar and UsageBar are in `themed`.

## Check on real Windows
- Real failure codes: SQL (Number 53/-2/10060 with a VPN down), WMI "RPC server is unavailable", SMB (0x80070035) for SMSPXE.log; Mono cannot throw these.
  ManagementException.ErrorCode is not implemented on Mono (wrapped in try/catch).
- NetworkChange events over VPN, RDP and sleep/resume; Retry while the first read is still going; noticeHost AutoSize with two bars and DPI 125/150 %.
- Balloons with Focus Assist, elevated or RunAs; tray icon removal after a crash; Watch window TopMost over other windows; bounds on a second monitor.
- Usage endpoint through a proxy and the shared workbook filter on cloud_RoleInstance = PxeVice; the 20 s send and the once a day roll over midnight.
- "Reset off while offline" (W1) and what the Usage data row looks like with the policy set (HKLM\SOFTWARE\Policies\PxeVice\DisableUsageData = 1).
- CSV opened in Excel: names that start with = + - @ show with a leading apostrophe.

## Note
A first attempt to add the two shot cases to Ui.MainForm.cs for my own screenshots was blocked by the permission check and was not
done; the file is untouched. Screenshots (Vice theme, Xvfb :104) were taken from the real main window (--demo --offline) and from a small
driver for the Watch window, the usage form, the question bar and the two Settings subjects.
