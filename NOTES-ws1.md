# W1 notes: the new layout, command palette and help pages

## Built
- Optional new layout: sidebar (6 pages, tools, Settings, Help, fold) and top bar (Back, Forward, Commands, site, search, range, window buttons). Classic stays the default and is unchanged apart from the "Try the new UI" button on the Overview.
- Same views and same `search` box and buttons are re-parented between layouts, so nothing is re-read on a switch. The noticeHost, banner and busy bar sit under the top bar.
- Run-time switching (Overview button, Help menu, palette, Settings > Appearance), the Layout policy (hides the switches), `--layout new|classic`, `--fold`, auto fold below 1000 px, Ctrl+B.
- Pages: Overview, Machines, PXE boots, PXE flags, Activity, Health (new page), Settings (embedded once W3 lands).
- Back/Forward with page state (PlaceState), Ctrl+1..6, Alt+Home, Ctrl+Tab/PgDn/PgUp.
- Command palette (Ctrl+K, Ctrl+P): pages, machines (recent and by search), actions, settings, help; calls PaletteUpdate, PaletteSettings, PaletteOps.
- Help > Keyboard shortcuts and Help > Command line pages (HelpTexts.cs), About trimmed.
- Appearance rows (layout, fold sidebar) in Ui.SettingsAppearance.cs.
- Reset is off while Offline.
- Tests in tests/ShellTests.cs (logic in ShellModel.cs, CommandSearch.cs, HelpTexts.cs, Overview.cs).

## Not built
- PaintedAccessible and item-level accessibility: W3 owns it; my controls only set AccessibleName/Role.
- Themed scrollbars on RichTextBox panes.
- A real Watch window: the sidebar row sends Ctrl+Shift+W through OpsKey and says "not in this version" when W4 has no handler.
- Icon-only compact top bar was not verified: no icon font under Mono/Xvfb.

## Expected from other workstreams at merge
- W3: `PageForm.EmbedIn`, `d.Embedded`, `LeaveRequested`, `PageShown`, `ApplyEmbeddedLook`, `Retheme`, `ShowPage`. Until then the Settings page shows an "Open Settings" note and window. W3's WireSettings must NOT subscribe to LayoutChanged/SidebarChanged: W1 does this in WireLayout. The policy lock text in Appearance is W3's Bind (I only disable the control). `ThemedScroll.Attach` may return null.
- W4: `bExport` stays the anchor of ExportMenu. OpsKey handles Ctrl+Shift+W. Offline/ResetRunning are read as in Ui.Hooks.cs.
- W2: ShowWhatsNew and PaletteUpdate hooks only.

## Needs real-Windows checks
- Re-parenting the grids and search box between layouts.
- Compact top bar with the real icon font.
- Settings embed once W3 lands.
- Ctrl+Tab and Ctrl+PgDn routing, mouse back button.
- Palette backdrop snapshot.
- DPI 125 % and 150 %.
- Narrator.
- Export menu anchoring in the top bar.
- Watch window row.

## Integration (after merging W2, W3 and W4)
- Settings page uses W3's EmbedIn, ApplyEmbeddedLook and ShowPage; the Settings entries of the palette (export, import, changed) go to the embedded page.
- Watch window row, Watch balloon and "Open from Watch" use W4's hooks and the page switch.
- Shot cases: update, updatenotes, whatsnew, watch, usage; Cli.cs help names the --page values.
- UsageCounter: palette, layout_new, reset_delete, restart_pxe, settings_import. Selected machine is restored after an update.
- Draw.Follow and Draw.Restyle on the main window; ThemedScroll on the column views.
- In the new layout the chips wrap onto a second row when narrow.
- Still to check on Windows: the update window and Watch window screenshots here are cropped by the main window, so check them live.
