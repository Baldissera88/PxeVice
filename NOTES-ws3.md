# W3 notes (settings, controls, look, accessibility)

## Built
- Pure files: SettingsPolicy.cs (PolicyDef/PolicyLock, all 8 policies, Lock/Locks/Text/ResetRules), SettingsPageState.cs, SettingsTransfer.cs (own small JSON reader and writer: System.Runtime.Serialization is not referenced by build.sh/run.sh), ScrollMath.cs, RowFit.cs, ColumnFit.cs, NarrowFit.AccessoryUnder, Palettes.Readable, SettingValues, SettingsCatalog.ChangedAll/ResetOne/ApplyText.
- `updatecheck` text changed to "8 seconds after PxeVice opens, then every 6 hours, it asks GitHub for the latest release."
- Settings: Changed button beside the search (count, one page of changes with Show and Reset); Reset link beside the changed mark of each setting; Reset on a page and per setting skips locked settings; locked rows ("Locked: your organization has set it to X with the policy Y.", control disabled and faded, "Locked by policy" chip in the embedded look); Reset subject shows an info row with ReadOnly / DisableDeviceDeletion / RequireTicket / MaxMachinesPerReset when set; each row says when it applies (Apply text under the description); Settings file row (`settingstransfer`) with Export and Import (preview with every change, "changes the site PxeVice connects to" flag, locked settings skipped, secrets never exported).
- Embedded look: PageForm.EmbedIn / Embedded / LeaveRequested / EndEmbedded, SettingsDialog.ApplyEmbeddedLook, ShowPage, PageShown, ClearSearch, FocusSearch, SearchHasText, Follow(Theme), ShowChangedList, ExportNow, ImportNow.
- New event `SettingsDialog.SettingChanged(string id)`: raised after a change by hand, Reset or import. WireSettings uses it for `watchseconds` (timer at once).
- WireSettings/AfterSettings kept; new `MainForm.OpenSettingsAt(page, setting, then)` ("export", "import", "changed" or null) in Ui.SettingsHost.cs; `PaletteSettings` adds Export settings..., Import settings..., Changed settings.
- Look: ThemedScroll (ported) attached to every PageForm body; Draw.ScrollTheme / Follow / Restyle (SetWindowTheme DarkMode_Explorer on RichTextBox, ListBox, ListView, grids and their ScrollBar children, DarkMode_CFD on ComboBox, again on theme change and HandleCreated); Table<T> hovered row, state colours through Theme.Readable (4.5:1 on hovered, zebra and selected rows), grid scroll bars themed; Column gets Min, Importance, Right; `Table<T>.Fits = true` shares the width by importance with ColumnFit (off by default so the classic layout is unchanged; W1 may turn it on for new-layout tables); Fill columns keep >= 140 px; row buttons go under the text when less than 200 px is left (NarrowFit.AccessoryUnder, SettingRow.MinTextWidth); disabled Toggle/Segmented are faded.
- Accessibility: PaintedAccessible; Toggle (check button, On/Off), Segmented, TabStrip (tab list), SubjectList, ThemePicker (list with "X, i of n" items, selected state); FlatButton named from its text (icon-only name cleared so a tooltip can name it); SettingRow names its accessory after the row title (buttons get the title as description); settings search box named; Left/Right/Home/End on Segmented, TabStrip, ThemePicker; TabStrip is a tab stop with a focus ring; `TabStrip.Cycle(bool forward)` for Ctrl+Tab.
- Tests: tests/SettingsTests30.cs (580 new checks, 1154 total).

## Deviations
- build.sh and build.ps1 got `Accessibility.dll` (one commit, "Build: reference Accessibility.dll"). mcs and csc need it for any class deriving from Control.ControlAccessibleObject. The lead owns those files: keep the commit or make the same edit. tests/run.sh does not need it.
- Settings file keys: every setting with a default, plus the site fields (SiteServer, SqlServer, Database, PxeServers, PxeLogPath) and LogVicePath, as the plan describes. UpdateInstall is part of the file (a default-off setting), like any other.
- Policy Since values follow the ADMX: updatecheck and updateinstall 1.5 (the plan said 2.0, the ADMX says SUPPORTED_PxeVice_1_5), reset policies 2.0, Layout and DisableUsageData 3.0.
- No Tween/animations (left out of 3.0): Toggle, Segmented, TabStrip, FlatButton are not animated.
- The Appearance subject is still hidden until W1 implements AppearanceReady; nothing changed there.

## Not built, and why
- Dark scroll bars on the RichTextBox details of MainForm, Overview and the other forms that are not PageForm: needs `Draw.Follow(this, () => theme)` and `Draw.Restyle(this, theme)` in the form that owns them (Ui.MainForm.cs is W1's).
- ThemedScroll.Attach on Overview / new-layout pages: ready, call `ThemedScroll.Attach(panel, () => theme)` (W1).
- Icon-only FlatButton names from tooltips (`AccessText.FromTip` in MainForm.Tip): W1's file. AccessText and FlatButton are ready (set `AccessibleName` after the text is empty).
- Rows for `usagedata` and `usagesent` (W4, BuildUsageRows) and `whatsnew` (W2): their rows are locked/marked automatically if they call `Bind("<id>", row)`; locks, Reset and apply text then work for them.

## Integration requests
- W1, OpenSettings: set `d.LayoutNow` before ShowDialog; subscribe `d.LayoutChanged` (and `d.SidebarChanged`) in OpenSettings or in WireSettings if you prefer (WireSettings is mine but you may add lines there at merge; I did not touch layout in it). SettingsDialog raises LayoutChanged with `LayoutPicked` set after an import or a reset of `Layout` (not when a Layout policy locks it); your BuildAppearance rows should raise it themselves when picked by hand.
- W1, new layout: `SettingsDialog.EmbedIn(host)` then `ApplyEmbeddedLook()`; `LeaveRequested` fires for Esc and Close; `EndEmbedded()` runs the closing handlers; call `Follow(theme)` when the theme changes outside the dialog; `PageShown` + `CurrentPage` give the state (use `SettingsPageState.Make/Parse/FromSelect`).
- W1, palette: `OpenSettingsAt(page, setting, then)` lives in Ui.SettingsHost.cs; in the new layout route "export"/"import"/"changed" to the embedded page (`ExportNow`, `ImportNow`, `ShowChangedList`) instead of a dialog.
- W1, shots: the `settings` shot ignores `--size` (the dialog keeps its own size); add "settings" to the list at Ui.MainForm.cs where `help-`/`health`/`reset` get `page.Size = o.Size` if screenshots of narrow Settings are wanted.
- W4: settings rows you add with `Bind(id, row)` inside BuildUsageRows / BuildWatchWindowRows get Reset, the apply text, locks (DisableUsageData) and the changed mark by themselves.
- W2: `Bind("updatecheck"/"updateinstall", ...)` rows are locked by DisableUpdateCheck / DisableUpdateInstall (control disabled). Your Version row text for a policy-off check should name the policy, not "turned off in Settings".

## Real-Windows checks
- Dark scroll bars: SetWindowTheme DarkMode_Explorer / DarkMode_CFD on Windows 10 1809+ and 11; ThemedScroll over the native bar (wheel, drag, click beside the thumb, 100/125/150 % scaling).
- Narrator and NVDA: toggles as check boxes with On/Off, segmented choices and theme tiles as radio buttons in a list, tabs, settings subjects list, locked chip; arrow, Home and End keys; icon buttons.
- Settings file: Export and Import dialogs, an import that changes the site fields (reconnect when Settings closes), UNC and drive paths for PxeLogPath, a LogVicePath import.
- Policies: Layout, DisableUsageData, DisableUpdateCheck, DisableUpdateInstall and the four reset policies set through the ADMX 1.1 in gpedit: locked rows, the info row on Reset.
- Embedded Settings in the new layout (re-parenting the form), Changed button and chip placement at 900 px and 700 px.
- csc build with -warnaserror and the Accessibility.dll reference; Mono vs Windows drawing of the faded disabled controls.
