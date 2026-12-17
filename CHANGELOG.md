# Changelog

All versions of PxeVice, newest first.

### At a glance

| Version | Highlights | Upgrade |
|---|---|---|
| **3.1.1** (latest) | The version card is now the same as in every Vice app: the Overview shows the installed version and the update state, and PxeVice checks for a new version every time it opens | Run the MSI, or select Update when PxeVice says a new version is out. It replaces every earlier version |
| 3.1.0 | A version card on the Overview: the installed version, MSI or exe, and whether it is the newest, checked when PxeVice opens | Run the MSI, or select Install when PxeVice says a new version is out. It replaces every earlier version |
| 3.0.0 | An optional new layout with a sidebar and a command palette (Ctrl+K), one update window that shows each step, What's new, a Watch window with notifications, a lost connection that keeps what was read, machines as CSV, keyboard and screen reader support, eight policies, and anonymous usage data that is off until you turn it on | Run the MSI, or select Install when PxeVice says a new version is out. It replaces every earlier version. The update to 3.0.0 still shows the 2.0 update window |
| 2.0.0 | Overview, Back and Forward, Settings by subject, PXE health of the site, tickets, a file before a device is deleted, policies for administrators, boot keys for the user, and releases built by GitHub Actions | |
| 0.8.0 | Help menu with Report a problem and Suggest a feature, and a narrow window that folds the buttons into More | |
| 0.7.0 | The top of every check answers in plain words: will it get an installation, why not, who can fix it | |
| 0.6.1 | No deletion of devices that share an SMBIOS GUID | |
| 0.6.0 | Deleting a device is shown as high risk, and asks twice | |
| 0.5.3 | Restart as administrator, when the PXE service cannot be restarted | |
| 0.5.2 | Install no longer needs SHA256SUMS.txt, and the update page says why Install is missing | |
| 0.5.1 | Clear message when the PXE service cannot be restarted | |
| 0.5.0 | The themes of TrackVice: Terminal, Amber and Synthwave, and Vice as the default | |
| 0.4.0 | Update check with release notes, Install from PxeVice, and policies for both | |
| 0.3.2 | Deleted devices are checked, and the PXE service is restarted with them | |
| 0.3.1 | Service account without the Secondary Logon service | |
| 0.3.0 | Service account, and every PXE distribution point read at once | |
| 0.2.0 | PXE boots from SMSPXE.log, the PXE check, Watch, saved sites and reports | |
| 0.1.0 | Machines, reset, PXE flags, Activity and the activity log | |

![PxeVice 3.0 in the new layout](docs/images/pxevice-new-overview.png)

## PxeVice 3.1.1

17 December 2026.

| | |
|---|---|
| Product code | `{DE96CD45-4772-4E40-AEAA-29ADBC2B637B}` |
| Upgrade code | `{BAC16563-96B0-438B-879E-8C73285C0DDC}` (unchanged) |
| Files | `PxeVice.msi`, `PxeVice.exe`, `SHA256SUMS.txt` |

PxeVice 3.1.1 makes the version card the same as in every Vice app. The start page, the Overview, shows the installed version and the update state, and the check runs every time PxeVice opens.

### Changed

- The version card at the top of the Overview is now the same card as in the other Vice tools: "Up to date, checked at 08:41", "3.2.0 is ready" with Update, What's new and Check now, "GitHub could not be reached" with Check again, "Update check is off" and "Updates are managed by your organization". The installed version, MSI or exe, and build date are on its second line.
- PxeVice checks for a new version the moment it opens, also when the last check was a minute ago, and then every 6 hours. Only one check runs at a time.
- Update on the card looks at the release again before it installs, so a release whose files were attached after it was published still installs. If a check fails, a newer version found earlier stays on the card.
- With the policy DisableUpdateInstall the card shows the news without an Update button. In Windows PE, as SYSTEM, during setup or in a task sequence it says why PxeVice does not check.
- The card is one tab stop; Left and Right move between its buttons, and screen readers read it as one sentence.
- A release that is still being published is shown as ready, and Update says so when its files are not there yet.
- --update uptodate, available, noinstall, checking, failed, off or managed draws that state of the card in a --shot picture (replaces --select update-available and the others).

## PxeVice 3.1.0

17 December 2026.

| | |
|---|---|
| Product code | `{566CA25F-7874-4B27-A2A9-ADC83D4512CD}` |
| Upgrade code | `{BAC16563-96B0-438B-879E-8C73285C0DDC}` (unchanged) |
| Files | `PxeVice.msi`, `PxeVice.exe`, `SHA256SUMS.txt` |

PxeVice 3.1.0 shows which version is installed, and whether it is the newest, at the top of the Overview, with the same words as the other Vice tools.

### Version and update status on the Overview

- **A version card at the top of the Overview**, in the classic and the new layout: **Installed: 3.1.0 (MSI), 17 December 2026** (the version, whether it is the MSI or the exe, and the build date) and the state of the update in one line: *Checking for updates…*, *Up to date, checked at 08:41*, *3.2.0 is available* with **Install** and **What's new**, *Could not check: GitHub could not be reached* with **Retry**, *Update check turned off in Settings* or *Update check turned off by your organization*. The card changes by itself when a check starts and when it ends.
- **Install** on the card looks at the release again before it asks, so an old answer is never installed. When installing is off in Settings or by policy, the card has **Release page** instead. **What's new** opens What's new. **Check now** asks again.
- **On a device that does not check** (as SYSTEM, in Windows PE, during Windows setup or in a task sequence) the card shows the version only.
- **Settings > Updates** shows the same line in its Version row, and **Check now** there updates the card.
- **The demo** shows the card as up to date without asking GitHub. `--select update-available`, `could-not-check`, `turned-off`, `turned-off-policy` and `checking` with `--shot` draw the other states.

### When it checks

- **The check runs the moment PxeVice opens**, not 8 seconds later. It runs on its own thread, so the window opens as fast as before. Then it checks every 6 hours while PxeVice is open.
- **The same rules as before.** Only published releases are offered, never pre-releases. The setting, the policy `DisableUpdateCheck` and `DisableUpdateInstall`, and the stop in the demo, in screenshots, on the command line, as SYSTEM, in Windows PE and during setup are unchanged. Nothing but the request for the latest release is sent.
- The text of the setting and of the policy `DisableUpdateCheck` says when PxeVice checks (when it opens, then every 6 hours).

## PxeVice 3.0.0

16 December 2026.

| | |
|---|---|
| Product code | `{A81044A1-7B98-4E85-8CF8-D2BB983C3CD6}` |
| Upgrade code | `{BAC16563-96B0-438B-879E-8C73285C0DDC}` (unchanged) |
| Files | `PxeVice.msi`, `PxeVice.exe`, `SHA256SUMS.txt` |

PxeVice 3.0.0 has an optional new layout with a sidebar and a command palette, one update window that shows every step, a Watch window with notifications, and a window that keeps working when the network is gone. PxeVice, LogVice and TrackVice now share the major version 3.0.

### New layout (optional)

- **A second layout beside the classic one.** The sidebar has **Overview**, **Machines**, **PXE boots**, **PXE flags**, **Activity** and **Health**. Under Tools are **SMSPXE.log**, **Watch window** and **Activity log in LogVice**. **Settings**, **Help** and the fold button are at the bottom. The top bar has Back and Forward, the commands button, the site, one search box, the range **PXE boots from the last**, **Watch**, **Refresh**, **Reset** and the theme button. The lists, the detail pane and the reset are the same ones as in the classic layout, so nothing is read again when you switch.
- **Health is a page** in the new layout. The classic layout opens it from the Help menu, as before.
- **Settings is a page** in the new layout. A change applies at once.
- **Keys of the new layout.** Ctrl+1 to Ctrl+6 go to the six pages, Alt+Home goes to the Overview, Ctrl+B folds the sidebar to icons, and Ctrl+Tab goes through the pages. The sidebar folds by itself when the window is narrower than 1000 pixels. Back and Forward remember the selected machine, the filter and the search of the page.
- **How to switch.** Select **New layout** on the Overview or in the Help menu, or **Settings > Appearance > Layout**, or use the command palette. **Classic layout** in the same places switches back. `--layout new` or `--layout classic` chooses the layout for one run, and `--fold` starts with the sidebar folded.
- **The classic layout stays the default and is unchanged**, apart from the New layout button on the Overview and the new subject Appearance in Settings.
- **Policy.** The new policy **Layout of the PxeVice window** (`Layout`, Classic or New) fixes the layout for everyone, shows no switch and ignores `--layout`.

### Command palette

- **Ctrl+K or Ctrl+P**, in both layouts, finds a page, a machine, an action, a setting or a Help page by typing, and opens it. Machines you opened lately are listed first. The keys of the commands are shown next to them.

### Updates

- **One update window.** **Updating PxeVice** shows the steps (downloading, checking, closing PxeVice, installing, starting again) with a bar in the colours of the theme. Windows still asks for administrator rights once for the MSI.
- **A failed update says why.** The window shows the step that failed and where the installer log is (`install.log` in the update folder), and has **Retry**, **Show the log** and **Release page**.
- **A version that did not change.** When an update was started but PxeVice is still the old version, it says so at the next start, with the likely cause.
- **Safer downloads.** The files go to `%LOCALAPPDATA%\PxeVice\Updates`. The checksum is checked after the download and again, with the file locked, just before it is installed. PxeVice only downloads from GitHub's own hosts, and pre-releases and drafts are not offered.
- **A release that is still being published is not offered.** A release without its files (`SHA256SUMS.txt` or the checksums GitHub gives) is skipped, and PxeVice asks again at the next check.
- **When it checks.** 8 seconds after PxeVice opens, then every 6 hours, instead of once a day. It does not check as SYSTEM, in Windows PE, during Windows setup or the Enrollment Status Page, or while a task sequence runs.
- **It waits for a reset.** An update waits while a reset runs, also in another PxeVice window. The helper asks the other windows to close and waits, never ends one, and stops with a message when one is running a reset. A window that runs a reset does not close until it has finished.
- Installing from PxeVice is still **off** until you turn it on in Settings > Updates.
- **The update to 3.0.0 itself still shows the 2.0 update window**, because the version you have runs it. From the next update you see the new window.

### Release notes and What's new

- **What's new** in the Help menu and in Settings > Updates shows the changes of the six newest versions, read from the changelog inside PxeVice, with a link to the older ones. The update window and the Update page show the release notes of the new version in the same way: headings, bullets, bold, `code` and links.
- A word that is longer than a line, such as a long path, is broken to fit instead of being cut off.

### Settings

- **Changed** beside the search lists every setting that differs from its default, with **Show** and **Reset** for each.
- **Reset** next to a setting puts back its default. A setting that a policy fixes is skipped.
- **Locked by policy.** A setting that an administrator has fixed is faded and says which policy fixed it and to what.
- **When it applies.** Each setting says whether a change applies at once, when Settings closes, at the next read of the site or at the next start.
- **Settings file.** **Export** saves your settings to a file. **Import** shows every change first, says when a change would move PxeVice to another site, skips locked settings, and never reads or writes the service account, passwords, saved sites or usage data.
- **Appearance** is a new subject with the layout and the sidebar.
- **Watch window** rows in Settings > Watch and PXE boots, and **Usage data** and **What is sent** in Data and privacy.
- On the Reset subject, the policies `ReadOnly`, `DisableDeviceDeletion`, `RequireTicket` and `MaxMachinesPerReset` are shown when they are set.

### Lost connection

- When the site, its database or SMSPXE.log cannot be reached after PxeVice has read them, it keeps the last data on screen and shows **No connection - showing what was read at 10:42** with **Retry**. When one PXE distribution point is out, the line names it.
- PxeVice reads again by itself when the network is back, at most every 10 seconds. A read that fails in the background says nothing more.
- **Reset is off** while there is no connection to the site, and says why.
- A lost connection before the first read still shows the error banner with the Settings button.

### Watch window

- **A small window that stays on top**: **Watch window** under Tools, Help > Watch window, the command palette, Ctrl+Shift+W, or `--watch` at start. It shows how many PXE boots and how many were not serviced since it opened, the last hour as bars, and the newest PXE boots (3 to 20 rows, you choose). **Open in PxeVice** goes to the boot, and **Stop watching** stops.
- **Notifications** for a new PXE boot that was not serviced, and for a machine you reset that boots again. Served boots can be added. There is at most one notification every 10 seconds, with "and N more" for the rest. They need the tray icon, which is there while the window is open, or always with **Keep watching from the tray**.
- Closing the window keeps PxeVice watching when **Keep watching from the tray** is on. Opening the window turns Watch on.
- The tray icon has Pause alerts and Stop watching.

### Export

- **Machines on the list as CSV** is new, beside **PXE boots as CSV**. Both are UTF-8 with a byte order mark, so Excel opens them right.
- A cell that starts with `=`, `+`, `-` or `@` gets a leading apostrophe, so a spreadsheet does not run it as a formula.

### Accessibility

- Toggles, tabs, choices, the list of settings subjects, the theme tiles and the icon buttons have names and roles for Narrator and NVDA, such as "Check for updates, check box, On".
- Left, Right, Home and End move within choices, tabs and the theme tiles. Ctrl+Tab, Ctrl+Shift+Tab, Ctrl+PgDn and Ctrl+PgUp move between tabs or pages.
- The tab strip is a tab stop with a visible focus ring.
- A selected or hovered row is readable in every theme (4.5 to 1 contrast at least).

### Look

- Scroll bars follow the theme on the pages, in Settings, the update window, What's new, and the grids and text panes (dark scroll bars in dark themes).
- A hovered row is marked in the lists.
- The columns of a list share the width by importance, and a row's button moves under its text when there is less than about 200 pixels left.
- With `--demo` and `--shot`, local paths on screen are made-up Windows paths.

### Usage data (off until you turn it on)

- **Anonymous usage data** is new. PxeVice asks once, with a bar under the header: **Turn on**, **No thanks** or **What is sent**. You can change the answer at any time under **Settings > Data and privacy**.
- When it is on, PxeVice sends once a day, for each finished day: the version, the Windows build, the theme and layout, which features were used and how often, how many PXE points and saved sites there are as a range, whether a service account is used, and the type of a crash. Never the name of a machine, user, site or server, a MAC address, an SMBIOS GUID, a site code or a line of a log.
- **What is sent** shows the next message exactly as it is sent.
- Only the PxeVice window sends it. The command line never does, and nothing is sent as SYSTEM, in Windows PE, during Windows setup or the Enrollment Status Page, while a task sequence runs, from the demo or from a screenshot run.
- The policy **Turn off usage data** (`DisableUsageData`) stops it for everyone: PxeVice counts and sends nothing and does not ask.
- See [docs/PRIVACY.md](docs/PRIVACY.md).

### Policy template 1.1

- `policy/PxeVice.admx` and `en-US/PxeVice.adml` are now revision 1.1, with two new policies: **Layout of the PxeVice window** (`Layout`, Classic or New) and **Turn off usage data** (`DisableUsageData`). There are eight policies now: `DisableUpdateCheck`, `DisableUpdateInstall`, `ReadOnly`, `DisableDeviceDeletion`, `RequireTicket`, `MaxMachinesPerReset`, `Layout` and `DisableUsageData`.
- The text of `DisableUpdateCheck` says when PxeVice checks (8 seconds after it opens, then every 6 hours).

### Other changes

- PxeVice 3.0.0 is under the **Vice Tools License**: free to use, also at work and for customers, and the source code may not be copied, changed or shared without permission. Versions up to 2.0.0 keep the MIT license they were released with.
- Help > Keyboard shortcuts and Help > Command line are pages of their own, and the shortcuts page shows the keys of the layout you use.
- The command line has `--layout`, `--fold` and `--watch`, and the screenshot pages `palette`, `update`, `updatenotes`, `whatsnew`, `watch`, `usage`, `shortcuts` and `commandline`.
- The Update button of the banner, Settings and the command palette all open the same update question.
- The Release page button of the update question opens the release on GitHub. In 2.0 it opened nothing.
- New: `SECURITY.md`, `docs/PRIVACY.md`, `docs/TROUBLESHOOTING.md` and `docs/RELEASE.md`, and `release-check.sh` and `sums.sh` for releases.
- `bump.sh` and `bump.ps1` also set the version and the product code in the README.

## PxeVice 2.0.0

24 November 2026.

| | |
|---|---|
| Product code | `{6B98716C-E550-40A0-A97C-595D8E7EEBF2}` |
| Upgrade code | `{BAC16563-96B0-438B-879E-8C73285C0DDC}` |
| Files | `PxeVice.msi`, `PxeVice.exe`, `SHA256SUMS.txt` |

PxeVice, LogVice and TrackVice now release the same way and share a major version. Everything from 0.6.0 to 0.8.0 is part of this version: the plain-words diagnosis, the high risk device deletion, the Help menu and the narrow window.

**New in 2.0.0**

- **Overview**: a home page with what the last day looked like (PXE boots, served, not serviced), the machines that need a look with the ones that were not serviced first, what is left behind most often, the machines opened lately, and links to the PXE health and Help. Open it with Ctrl+1; the other tabs move to Ctrl+2 to Ctrl+5
- **Back and Forward**: Alt+Left and Alt+Right, and the mouse's back and forward buttons, go between the tabs and machines you looked at
- **Settings by subject**: General, Site, Service account, Watch and PXE boots, Reset, Updates, LogVice, Data and privacy, and What you need (the rights each part needs). A search finds a setting by name or by what it does, a dot marks what you changed, and each page has its own Reset. Every earlier setting is kept
- **PXE health of the site** (Help menu, the Overview, or `/health`): the PXE points, whether the PXE service runs on each, unknown computer support, the deployment to All Unknown Computers, the boot image on every PXE point and whether SMSPXE.log can be read. A check that cannot be read is shown as not known, not as a problem. `/health` exits with 2 when something stops PXE
- **Ticket**: write a ticket number or a reference in the reset. It goes into the activity log with every change (`/ticket` on the command line)
- **A file before a device is deleted**: PxeVice writes what it knows about the machine, its device records and PXE flags to `%LOCALAPPDATA%\PxeVice\resets` first. If the file cannot be written, nothing is deleted. It is a record to read; PxeVice does not restore from it
- **Policies for administrators**: `ReadOnly`, `DisableDeviceDeletion`, `RequireTicket` and `MaxMachinesPerReset` under `HKLM\SOFTWARE\Policies\PxeVice`, enforced in the window and on the command line, with an administrative template in `policy/`
- **Tell the user how to boot**: **Copy for the user** in the reset writes a short message in plain words with the boot key for Dell, HP, Lenovo, Surface, Hyper-V or VMware
- **A machine that comes back**: the reset says when the machine was reset more than once in the last 14 days
- **Reset this machine** on a PXE boot opens the reset for the machine behind it
- **Search finds a MAC address or an SMBIOS GUID however it was copied**: with dashes, colons, dots or none, and a GUID with braces
- **Releases are built by GitHub Actions**, like LogVice: `PxeVice.exe`, `PxeVice.msi` and `SHA256SUMS.txt` come from the source in the repository, with a signed build attestation, and the release notes start with how to verify them. Dependabot keeps the actions up to date

**Not in 2.0.0**: adding a machine to a collection, resetting from a list, checking the signature of updates, and restoring flags from the file. They change the production site or need a certificate, and cannot be tested without a real site. See [ROADMAP.md](ROADMAP.md).

## PxeVice 0.8.0

24 November 2026.

First step of making PxeVice and TrackVice look and work alike.

- **Help menu** in the header, as in TrackVice: **Report a problem**, **Suggest a feature**, **Tell the author you use PxeVice**, PxeVice on GitHub and About (F1). Each page fills in a GitHub issue or an e-mail, shows exactly what goes along, and sends nothing itself. In the errors PxeVice adds, site, server, machine and user names, MAC addresses, IDs and links are replaced with `<name>`, `<mac>`, `<id>` and `<link>`
- **A narrow window works**: the header buttons that do not fit fold into a **More** menu, the window can be made smaller, and dialogs are kept inside the screen at 125 % and 150 % scaling
- GitHub issue forms for a bug and a feature, with the same fields as the pages
- Screenshot run for the README and for checking changes: `--shot <file>`, `--page <name>`, `--size <W>x<H>`, `--select <machine>`, `--tab <n>`

## PxeVice 0.7.0

24 November 2026.

- **In short**: the top of every machine's check now answers in plain words, for someone who does not know ConfigMgr: whether the machine will get an installation, **why it starts from the network**, **what stops it**, **who can fix it** (you with Reset, or a ConfigMgr administrator) and **what to do**. Under it, **How the PXE boot went** lists the steps with OK or STOPPED: the machine asked, what the site knows it as, whether an installation was found, and whether it was offered
- The technical findings, with the log lines, follow under **PXE check, the details**, as before
- The same summary is at the top of **Copy for the ticket** and of the HTML report, so a ticket can be read without knowing ConfigMgr

## PxeVice 0.6.1

23 November 2026.

- **No deletion of devices that share an SMBIOS GUID**: some firmware reports the same SMBIOS GUID on many machines. When several named devices matched a machine only by SMBIOS GUID, a reset with **Delete the device from ConfigMgr** on would have deleted all of them. They are now left alone, as already happened for a shared MAC address, and the reset says which devices it skipped. A device that has its own PXE flag is still matched by its resource ID

## PxeVice 0.6.0

23 November 2026.

- **Delete a device that has no deployment, shown as high risk**: when a device is in the site but no task sequence is deployed to it, the last PXE boot is "Not serviced". Deleting the device makes the next PXE boot an unknown computer, so the deployment to All Unknown Computers applies. The reset dialog now says this for the machine, and the option **Delete the device from ConfigMgr** is red with a **High risk** tag, off by default
- The step in the list of changes is red and says it also removes the collection memberships. Pressing Reset with a device deletion asks one more time, with the device names, and No is the default
- The check says the same: deleting the device is a last resort, and a task sequence must be deployed to All Unknown Computers first

## PxeVice 0.5.3

23 November 2026.

- **Restart as administrator**: when the PXE service cannot be restarted because PxeVice is not running as administrator, a banner says so and has a button that starts PxeVice again with the Windows prompt for administrator rights, with the same options. A service account only applies to other computers, so on the PXE server itself PxeVice needs to run as administrator. The banner goes away after a reset that went well

## PxeVice 0.5.2

23 November 2026.

- **Install no longer needs SHA256SUMS.txt**: when a release has no `SHA256SUMS.txt`, PxeVice checks the download against the SHA-256 that GitHub gives for each file of the release. With neither, there is no Install button, and the update page now says why instead of leaving it out
- The **Update** button (banner and Settings > Updates, called What is new before) opens the page with the release notes and **Install**. Settings > Updates says in the version line why Install is not offered

## PxeVice 0.5.1

23 November 2026.

- **Clear message when the PXE service cannot be restarted**: Windows only says "Cannot open WDSServer service on computer", and the cause is in the inner error. PxeVice now shows it, and when it is missing rights it says that restarting the PXE service needs administrator rights on that server: start PxeVice as administrator when it runs on the server, or use a service account that is a local administrator there. Other failed changes show the inner error too
- **A device the site no longer has** gives "The site no longer has this device, so there is nothing to clear" for Clear Required PXE Deployments, instead of "Not found" as a failure. The reset goes on and deletes the rows that are left

## PxeVice 0.5.0

23 November 2026.

- **The themes of TrackVice**: three new themes, **Terminal** (green on black, like an old phosphor screen), **Amber** (amber on black) and **Synthwave** (dark purple with neon pink and cyan). Terminal and Amber have square corners and show the counts in a monospace font. The colours are the same as in TrackVice
- **Vice is the default** on a new install. A theme you have chosen stays
- Settings shows every theme as a tile with a small colour sample, instead of the four-way switch. The Theme button in the toolbar steps through all of them
- `--theme terminal|amber|synthwave|vice|dark|light|system` starts PxeVice with a theme for that run only
- Light's secondary text is darker and easier to read

## PxeVice 0.4.0

23 November 2026.

- **PxeVice tells when there is a new version**: once a day when it opens, it asks GitHub for the latest release of PxeVice and shows a banner when there is a newer one, with **What is new**: the release notes, a **Release page** button and, when installing is turned on, **Install**. Nothing about you or the site is sent. `/checkupdate` on the command line does the same check
- **Install from PxeVice** is off until it is turned on in Settings > Updates. PxeVice then downloads the MSI (or `PxeVice.exe` when it is not installed with the MSI), checks it against `SHA256SUMS.txt` from the release, closes, installs and opens again. The MSI asks for administrator rights, so a supporter without them uses the release page
- **Settings > Updates**: turn the check on or off, turn Install on or off, Check now and What is new
- **For the organization**: the policy value `DisableUpdateCheck` under `HKLM\SOFTWARE\Policies\PxeVice` turns the check off for everyone, and `DisableUpdateInstall` turns Install off. Each release must have `PxeVice.msi`, `PxeVice.exe` and `SHA256SUMS.txt` for Install to be offered

## PxeVice 0.3.2

23 November 2026.

- **Deleted devices are checked**: after PxeVice deletes a named device it reads the site again, and the Activity tab says `Deleted (decommissioned)`. If the site still lists the device, the change is shown as failed, so it is not taken for done. Deleting only marks a device decommissioned: it is gone from the console at once and removed from the database later by Delete Aged Discovery Data
- **The PXE service is restarted with a deleted device**: turning on **Delete named device records too** turns on **Restart the PXE service afterwards** with it, since the PXE point remembers a device for a while. It can be turned off again. On the command line `/removedevice` restarts the PXE service too, and `/keeppxe` stops that
- **When the PXE point still remembers**: if the next PXE boot is answered for the device that was deleted, PxeVice says that the PXE point still remembers it, and the banner has **Restart PXE service** for that distribution point

## PxeVice 0.3.1

16 November 2026.

- **Fixed: the service account gave "Access is denied"**. PxeVice no longer starts itself again with the account, which needed the Secondary Logon service and was refused with "Access is denied" on some PCs. It now signs in with the account for the network inside PxeVice, like `runas /netonly`: WMI gets the account directly, and the site database, SMSPXE.log and the PXE service are reached as the account
- **Use it now** in Settings asks for the password and connects again with the account, without restarting PxeVice
- SMSPXE.log opens in LogVice as a copy read with the service account, since LogVice runs with your own account
- The command line uses the service account when its password is remembered. `/ownaccount` uses your own account

## PxeVice 0.3.0

15 November 2026.

- **Service account**: set an account in Settings, and PxeVice connects to the SMS Provider, the site database and the PXE distribution points with it, like `runas /netonly`. On the PC the supporter is still themselves. Supporters need no rights of their own in Configuration Manager or the site database
- The password is asked for when PxeVice starts, or remembered for the Windows user, encrypted with DPAPI. **Forget the password** removes it
- The activity log, the Activity tab and reports say both who made a change and the account it was made with, such as `CONTOSO\supporter as CONTOSO\svc-pxevice`
- The subtitle shows the account PxeVice runs with, and a failed sign-in says to check its password
- Run on the site server itself, PxeVice says that it connects with your own account, since the service account is only used over the network
- **Every PXE distribution point**: PxeVice finds all distribution points with PXE turned on from the site, also when you add servers in Settings. **Find the PXE distribution points from the site** can be turned off to use only the servers you give, and Settings lists the ones found
- SMSPXE.log is read on all PXE distribution points at the same time, so a slow or unreachable server does not hold up the rest. With more than four, less of each log is read when PxeVice connects

## PxeVice 0.2.0

15 November 2026.

- **PXE boots**: PxeVice reads SMSPXE.log on every PXE distribution point and shows each PXE boot: when, from which MAC address and SMBIOS GUID, the architecture, whether the site knew the machine, and what it got: a task sequence, or not serviced. The log lines behind it are one click away. A supporter finds the machine that just failed without knowing its MAC address
- Machines whose last PXE boot was not serviced are on the Machines tab too, with the device record they booted as, even when nothing is left in `LastPXEAdvertisement`
- **PXE check**: for every machine, what blocks it and what to do, worst first: a required deployment already offered, a leftover Unknown record, several device records, a duplicate SMBIOS GUID or MAC address, no task sequence deployed to the machine or to Unknown Computers, a deployment only available to Configuration Manager clients, not available yet or expired, a boot image that is not on the PXE distribution point, and unknown computer support turned off. What works shows too: the deployments it can get
- **Watch** (Ctrl+W) reads the site and the new lines of SMSPXE.log every 10 seconds and says when a PXE boot comes in
- **Next boot after a reset**: PxeVice starts watching, waits for the machine to PXE boot again, and says in the status bar and on the Activity tab whether it was offered a task sequence
- **Saved sites**: switch between sites from the toolbar, and use one on the command line with `/use`
- **Reports for the ticket**: an HTML report of the selected machines with the check, the PXE boots and the changes made (Ctrl+E), the check as text on the clipboard, and the PXE boots as CSV
- Command line: `/check` (exit code 2 when something blocks PXE), `/requests` and `/report`
- Settings: how often Watch reads, watching after a reset or at start, how far back PXE boots are shown, and where SMSPXE.log is when PxeVice does not find it
- SMSPXE.log is found in `SMS_DP$\sms\logs`, the site's Logs folder, the Configuration Manager install folder and `SMS_CCM\Logs`
- `bump.sh` and `bump.ps1` set a new version, like in TrackVice

## PxeVice 0.1.0

11 November 2026. First version.

- **Machines**: one line per machine with what is left after a PXE boot: PXE flags in `LastPXEAdvertisement`, device records named `Unknown`, and flags of deleted devices. Matched on the SMBIOS GUID, or on the MAC address when there is no GUID, newest first
- Why each machine does not PXE boot, in words, with the deployment and task sequence name
- **Reset**: clears the PXE flag with Clear Required PXE Deployments, deletes Unknown device records, deletes the machine's rows that are left in `LastPXEAdvertisement` and, when chosen, restarts the PXE service. Every change is shown before it is made
- Safe with shared USB network adapters: with an SMBIOS GUID, other records only match on the MAC address when they have no GUID. Without one, devices that share the MAC address are left alone, and more than 25 rows for one machine are never deleted
- **PXE flags** tab with every row in `LastPXEAdvertisement` and what it belongs to
- **Activity** tab, and an activity log in the CMTrace format in `%LOCALAPPDATA%\PxeVice`
- Opens SMSPXE.log from the PXE distribution point in LogVice
- Finds the site code, site database and PXE distribution points from the SMS Provider
- Command line: `/list` and `/reset` by MAC address, SMBIOS GUID or name, with `/whatif`
- Light, Dark and Vice themes, the same as LogVice and PolicyVice
