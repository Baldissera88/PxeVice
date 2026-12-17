<p align="center">
  <img src="docs/images/logo.png" alt="PxeVice logo" width="112">
</p>

<h1 align="center">PxeVice</h1>

<p align="center">
  Get a machine PXE booting again in Configuration Manager, and see in plain words why it did not.
</p>

<p align="center">
  <img alt="Version 3.1.1" src="https://img.shields.io/badge/version-3.1.1-ff4fa3">
  <a href="../../actions/workflows/build.yml"><img alt="Build" src="../../actions/workflows/build.yml/badge.svg"></a>
  <img alt="Windows 10, 11 and Server 2016 or later" src="https://img.shields.io/badge/Windows-10%20%7C%2011%20%7C%20Server%202016%2B-0078d4">
  <img alt=".NET Framework 4.5 or later, included in Windows" src="https://img.shields.io/badge/.NET%20Framework-4.5%2B%20(in%20Windows)-512bd4">
  <img alt="No dependencies" src="https://img.shields.io/badge/dependencies-none-0f7b0f">
  <a href="LICENSE"><img alt="Vice Tools License" src="https://img.shields.io/badge/license-Vice%20Tools%20License-6b4fbb"></a>
</p>

![PxeVice Overview: 8 machines need a look, 4 were not serviced in the last 24 hours](docs/images/pxevice-overview.png)

A machine that should PXE boot starts from its disk instead, and SMSPXE.log says `no advertisements found` and `Not serviced`. PxeVice shows every PXE boot from SMSPXE.log, says **in plain words** why a machine is not offered a task sequence, and clears what the site keeps after a PXE boot: PXE flags in `LastPXEAdvertisement`, leftover **Unknown** device records and flags of deleted devices. After a reset it waits for the next PXE boot and tells whether the machine got its task sequence.

You do not need to know ConfigMgr to read the answer. Supporters get a short diagnosis they can act on, and a ConfigMgr administrator gets the log lines and the evidence behind it.

It is one portable exe with an MSI for deployment, and a companion to [LogVice](https://github.com/Baldissera88/LogVice), [PolicyVice](https://github.com/Baldissera88/PolicyVice) and [TrackVice](https://github.com/Baldissera88/TrackVice): the same themes, the same Help and Settings, and SMSPXE.log opens in LogVice with one click. Free to use.

**[Download the latest release](https://github.com/Baldissera88/PxeVice/releases/latest)**: `PxeVice.msi` or the portable `PxeVice.exe`. It needs .NET Framework 4.5 or later, which Windows 10 and 11 have. The files are not code signed, so SmartScreen warns on the first start. Each release has `SHA256SUMS.txt` with the hash of every file.

**On this page:** [What's new in 3.1](#whats-new-in-31) · [Features](#features) · [The two layouts](#the-two-layouts) · [Download](#download) · [Deploy](#deploy-with-intune-or-configmgr) · [Reset](#reset) · [Watch](#watch) · [Updates](#updates) · [Keyboard](#keyboard) · [Settings](#settings) · [Privacy](#privacy-and-safety) · [More documentation](#more-documentation)

## What's new in 3.1

PxeVice 3.1.1 makes the **version card** at the top of the Overview the same as in every Vice app, in both layouts. The start page shows the installed version, whether it is the MSI or the exe, the build date and the update state, and PxeVice checks for a new version every time it opens.

<img src="docs/images/pxevice-version-card.png" width="760" alt="The version card on the Overview: Installed 3.1.1 (MSI), 17 December 2026, and 3.2.0 is ready with Update, What's new and Check now">

- **One card, five states.** *Up to date, checked at 08:41*, *3.2.0 is ready* with **Update**, **What's new** and **Check now**, *GitHub could not be reached* with **Check again**, *Update check is off* and *Updates are managed by your organization*. With the policy `DisableUpdateInstall` the card shows the news without an Update button.
- **PxeVice checks every time it opens**, also when the last check was a minute ago, and then every 6 hours. Only one check runs at a time. **Update** looks at the release again before it installs, and a newer version found earlier stays on the card when a check fails. As SYSTEM, in Windows PE, during setup or in a task sequence the card says why PxeVice does not check. See [Updates](#updates).
- **Keyboard and screen readers.** The card is one tab stop, Left and Right move between its buttons, and a screen reader reads it as one sentence.
- **Pictures.** `--update uptodate`, `available`, `noinstall`, `checking`, `failed`, `off` or `managed` draws a state of the card with `--shot`.

PxeVice 3.1.0 introduced the card on the Overview. The full list is in [CHANGELOG.md](CHANGELOG.md), and in PxeVice under **Help > What's new**.

## What's new in 3.0

PxeVice 3.0 has a second layout to try, beside the classic one. The classic layout stays the default and works as before. PxeVice, LogVice and TrackVice now share the version 3.0.

<img src="docs/images/pxevice-new-overview.png" width="760" alt="The new layout: a sidebar with the pages, one search box and the Overview">

- **A new layout, if you want it.** A sidebar, a top bar and one search. Select **New layout** on the Overview, or use **Settings > Appearance** or the policy `Layout`. Nothing is read again when you switch. See [The two layouts](#the-two-layouts).
- **A command palette.** Ctrl+K or Ctrl+P, in both layouts, finds a page, a machine, an action, a setting or a Help page by typing.
- **One update window.** It shows each step (downloading, checking, closing PxeVice, installing, starting again) and, when something fails, why, with **Retry**, **Show the log** and **Release page**. **What's new** shows what changed. The update to 3.0.0 itself still shows the 2.0 window. See [Updates](#updates).
- **A Watch window** that stays on top, with Windows notifications for a new PXE boot that was not serviced and for a machine you reset that boots again. See [Watch](#watch).
- **A lost connection does not empty the window.** PxeVice keeps what it read, says **No connection - showing what was read at 10:42**, and reads again when the network is back.
- **Settings** has a **Changed** list, **Reset** for each setting, rows that say **Locked by policy**, a note on when a change applies, and a settings file to export and import.
- **Machines as CSV**, next to the PXE boots, with a guard against formulas in a spreadsheet.
- **For keyboards and screen readers.** Names and roles for toggles, tabs, choices and icon buttons, arrow keys in choices, and a visible focus ring.
- **Eight policies.** `Layout` and `DisableUsageData` are new, in the template revision 1.1. See [Deploy](#deploy-with-intune-or-configmgr).
- **Anonymous usage data**, off until you turn it on, and never a name, an address or a log line. See [docs/PRIVACY.md](docs/PRIVACY.md).
- **Documents.** [SECURITY.md](SECURITY.md), [docs/PRIVACY.md](docs/PRIVACY.md), [docs/TROUBLESHOOTING.md](docs/TROUBLESHOOTING.md) and [docs/RELEASE.md](docs/RELEASE.md).
- **License.** PxeVice 3.0 is under the [Vice Tools License](#license). Versions up to 2.0.0 keep the MIT license.

The full list is in [CHANGELOG.md](CHANGELOG.md), and in PxeVice under **Help > What's new**.

## Features

- **A diagnosis in plain words.** For the selected machine, **In short** says whether it will get an installation, why it starts from the network, what stops it, who can fix it (you with Reset, or a ConfigMgr administrator) and what to do, then how the PXE boot went step by step. The technical findings follow, with the log lines.
- **Overview.** What the last day looked like, which machines need a look (the ones that were not serviced first), what is left behind most often, and the machines you opened lately.
- **Every PXE boot, from every PXE point.** SMSPXE.log is read on all PXE distribution points at the same time, with the MAC address, SMBIOS GUID, architecture, what the site answered and the log lines behind it. **Watch** follows new boots as they come in.
- **A reset that shows its changes first.** Clear the flag the way the console does, delete leftover Unknown records and the machine's remaining rows, and restart the PXE service. Every change is listed before you press Reset, and logged with who made it.
- **Deleting a device is marked high risk.** For a device that exists but has no deployment, deleting it makes the next PXE boot an unknown computer. It is red, off by default, asks twice, and PxeVice writes what it knew about the device to a file first. If that file cannot be written, nothing is deleted.
- **Safe with shared hardware.** A USB network adapter or a firmware SMBIOS GUID that many machines share never makes PxeVice touch other machines.
- **PXE health of the site.** The PXE points, their services, unknown computer support, the deployment to All Unknown Computers and the boot image, in one list. Anything PxeVice cannot read is shown as *not known*, not as a problem.
- **For teams.** A ticket number goes into the activity log with every change. Administrators can make PxeVice read only, forbid device deletion, require a ticket and limit how many machines one reset can touch, with a policy.
- **Tell the user how to boot.** **Copy for the user** writes a short message with the boot key for Dell, HP, Lenovo, Surface, Hyper-V or VMware.
- **Service account.** Connect to the site with a service account over the network, like `runas /netonly`, while you stay yourself on the PC. The log says both.
- **Reports and a command line.** An HTML report for the ticket, **Copy for the ticket**, and `/check`, `/reset`, `/health` and more for scripts.
- **Updates you can verify.** When it opens, and then every 6 hours, PxeVice asks GitHub for the latest release. **Install** checks the download against the release checksums, twice, and shows each step in one window. Turn it off for everyone with a policy.
- **A Watch window.** A small window on top with the newest PXE boots, and a notification when one is not serviced or when a machine you reset boots again.
- **Keeps working without a network.** The last data stays on screen, and PxeVice reads again when the network is back.
- **Two layouts and a command palette.** The classic tabs, or an optional sidebar, and Ctrl+K to find anything by typing.
- **Your look.** Seven themes, from Vice to Terminal, a narrow window that folds the buttons into **More**, and Back and Forward like a browser.
- **Try it without a site.** `PxeVice.exe --demo` opens a site with typical cases.

<table>
  <tr>
    <td><img src="docs/images/pxevice-machine.png" alt="The In short answer for a machine whose required deployment was already offered"></td>
    <td><img src="docs/images/pxevice-reset.png" alt="The reset page with the high risk option to delete a device"></td>
  </tr>
  <tr>
    <td align="center">The answer for one machine, in plain words</td>
    <td align="center">The reset shows every change, and marks the risky one</td>
  </tr>
  <tr>
    <td><img src="docs/images/pxevice-health.png" alt="PXE health of the site"></td>
    <td><img src="docs/images/pxevice-settings.png" alt="Settings with subjects on the left and a search"></td>
  </tr>
  <tr>
    <td align="center">PXE health of the site</td>
    <td align="center">Settings by subject, with search</td>
  </tr>
</table>

## The two layouts

**Classic** is the default: the tabs Overview, Machines, PXE boots, PXE flags and Activity under the header, with the buttons in the header. Health and the Watch window are in the Help menu, and Settings opens with Ctrl+,.

**New** has a sidebar and a top bar:

| Part | Holds |
|---|---|
| Sidebar | **Overview**, **Machines**, **PXE boots**, **PXE flags**, **Activity** and **Health**. Under Tools: **SMSPXE.log**, **Watch window** and **Activity log in LogVice**. At the bottom: **Settings**, **Help** and the fold button |
| Top bar | Back and Forward, the commands button (the palette), the site and its server, one search box for names, MAC addresses and SMBIOS GUIDs, the range **PXE boots from the last**, **Watch**, **Refresh**, **Reset** and the theme button. In a narrow window the labels, and then the range, give way |
| Pages | The lists and the detail pane are the same ones as in the classic layout. **Health** and **Settings** are pages of their own, and a change in Settings applies at once |

<table>
  <tr>
    <td><img src="docs/images/pxevice-new-machines.png" alt="The Machines page of the new layout with the answer for a machine"></td>
    <td><img src="docs/images/pxevice-new-health.png" alt="The Health page of the new layout"></td>
  </tr>
  <tr>
    <td align="center">Machines, in the new layout</td>
    <td align="center">Health, a page of its own</td>
  </tr>
  <tr>
    <td><img src="docs/images/pxevice-new-settings.png" alt="The Settings page of the new layout, with the Appearance subject"></td>
    <td><img src="docs/images/pxevice-fold.png" alt="The new layout with the sidebar folded to icons"></td>
  </tr>
  <tr>
    <td align="center">Settings, with Appearance</td>
    <td align="center">The sidebar folded to icons</td>
  </tr>
</table>

**How to switch.** **New layout** on the Overview and in the Help menu, **Settings > Appearance > Layout**, or the command palette. **Classic layout** in the same places switches back, and PxeVice remembers your choice. `--layout new` or `--layout classic` chooses the layout for one run, and `--fold` starts with the sidebar folded. An administrator can fix the layout for everyone with the policy `Layout`, which also removes the switches.

**The sidebar** folds to icons with Ctrl+B or **Fold the sidebar** in Settings, and folds by itself when the window is narrower than 1000 pixels. **Back and Forward** go between pages and remember the selected machine, the filter and the search of each.

**The command palette** (Ctrl+K or Ctrl+P) is the same in both layouts. Type to find a page, a machine you opened lately or by name, an action such as Reset or Export, a setting, or a Help page. Enter runs it, and the keys of the commands are shown next to them.

<p><img src="docs/images/pxevice-palette.png" width="640" alt="The command palette with a search and a list of pages, machines, actions and settings"></p>

## Download

Get the latest version from [Releases](../../releases). Pick the package that suits you:

| Package | Use it when |
|---|---|
| `PxeVice.msi` | You deploy to many PCs with Intune or ConfigMgr. Installs per machine and adds a Start menu shortcut |
| `PxeVice.exe` | You want a portable tool on a USB stick, a share or a jump server. No install needed |
| `SHA256SUMS.txt` | Checksums of the exe and MSI, to check a download |

Every release is built by [GitHub Actions](../../actions/workflows/build.yml) from the source in this repository, not on a private PC. Check that a file you downloaded is exactly what GitHub built:

```powershell
Get-FileHash .\PxeVice.msi -Algorithm SHA256     # compare with SHA256SUMS.txt
gh attestation verify .\PxeVice.msi -R Baldissera88/PxeVice
```

The files are not code signed, so SmartScreen warns on the first start.

## Requirements

- Windows 10, Windows 11 or Windows Server 2016 or later, with .NET Framework 4.5 or later. Every supported Windows has it, and nothing extra is installed.
- Network access and remote WMI to the SMS Provider of the site. PxeVice finds the site code, the site database and every PXE distribution point from there.

| For | What is needed |
|---|---|
| Reading | A role in Configuration Manager that can read devices, collections, deployments, task sequences, content status and the site's distribution points, such as Read-only Analyst |
| The site database | `SELECT` on `v_R_System`, `v_Advertisement` and `v_Package`, and `SELECT` on `LastPXEAdvertisement`, with Windows authentication |
| PXE boots | Read access to SMSPXE.log on the PXE distribution points, through `SMS_DP$`, the site's share or the administrative share |
| Reset | Rights to delete devices, and `DELETE` on `LastPXEAdvertisement` |
| Restarting the PXE service | Administrator on the distribution point |
| LogVice | Optional. When it is not found, the button asks you to locate LogVice.exe and keeps your choice |

These rights go to the account PxeVice connects with: the supporter's own account, or a [service account](#service-account) set in Settings. **Settings > What you need** lists them too.

## Deploy with Intune or ConfigMgr

The MSI installs per machine, needs no restart and upgrades any earlier version in place. It closes a running PxeVice first.

| Setting | Value |
|---|---|
| Install command | `msiexec /i PxeVice.msi /qn` |
| Uninstall command | `msiexec /x {DE96CD45-4772-4E40-AEAA-29ADBC2B637B} /qn` |
| Detection | MSI product code `{DE96CD45-4772-4E40-AEAA-29ADBC2B637B}` (version 3.1.1) |
| Upgrade code | `{BAC16563-96B0-438B-879E-8C73285C0DDC}` (the same for every version) |
| Install context | System |

Each new version has a new product code, in the release notes. Add it as a new app that supersedes the earlier one.

Use the administrative template in [`policy/`](policy) to set the rules for everyone: import `PxeVice.admx` and `en-US/PxeVice.adml` in Intune under **Devices > Configuration > Import ADMX**, or copy them to the Group Policy central store. The policies set these values under `HKLM\SOFTWARE\Policies\PxeVice`, as DWORDs (`Layout` is a string):

| Value | Data | Effect | Since |
|---|---|---|---|
| `DisableUpdateCheck` | `1` | No update check, no Update button, and no install | 0.5.0 |
| `DisableUpdateInstall` | `1` | The check still runs, but there is no Install button | 0.5.0 |
| `ReadOnly` | `1` | A reset is not started, in the window or on the command line | 2.0.0 |
| `DisableDeviceDeletion` | `1` | A reset that deletes a device is not started. Clearing flags still works | 2.0.0 |
| `RequireTicket` | `1` | A reset needs a ticket or reference | 2.0.0 |
| `MaxMachinesPerReset` | a number from 1 to 1000 | A reset of more machines than this is not started | 2.0.0 |
| `Layout` | the text `Classic` or `New` | The layout for everyone. The switches are hidden and `--layout` is ignored | 3.0.0 |
| `DisableUsageData` | `1` | No usage data is counted or sent, and PxeVice does not ask | 3.0.0 |

The template is revision 1.1 from 3.0.0. A setting that a policy fixes shows in Settings as **Locked by policy**, with the policy name, and its control is off.

## What it shows

| Part | Contents |
|---|---|
| Counts | Machines, not serviced, PXE boots, PXE flags, unknown computers, Unknown device records and deleted devices. Click one to filter |
| Overview | The last day, the machines that need a look, what is left behind most often, and the machines opened lately |
| Machines | One line per machine with something left behind, or a PXE boot that was not serviced, newest first. Matched on the SMBIOS GUID, or on the MAC address when there is no GUID. Search finds a MAC address with dashes, colons, dots or none, and a GUID with or without braces |
| In short, PXE check | For the selected machine: first a short answer in plain words (will it get an installation, why it starts from the network, what stops it, who can fix it, what to do, and how the PXE boot went step by step), then the findings, the machine's MAC addresses, SMBIOS GUID, device records and PXE flags, its last PXE boots, and what a reset will do |
| PXE boots | Every PXE boot in SMSPXE.log: the time, the machine, what it got, the MAC address, the SMBIOS GUID, the resource the site answered for, the architecture and the server, with the log lines behind it |
| PXE flags | Every row in `LastPXEAdvertisement`, with the device or Unknown Computer object it belongs to and the task sequence name |
| Activity | The changes made in this session, and the next PXE boot after each reset |

![The PXE boots tab with the log lines behind a boot](docs/images/pxevice-boots.png)

## Overview

The first tab. At the top is the version card: the installed version, MSI or exe, the build date and the update state ("Up to date, checked at 08:41", "3.2.0 is ready", "GitHub could not be reached", "Update check is off" or "Updates are managed by your organization"), with **Update**, **What's new** and **Check now**. Then it says what the last day looked like (how many PXE boots came in, how many were served and how many were not), how many machines need a look, with the ones that were not serviced first and **Open** next to each, what is left behind most often, the machines you opened lately, and links to the PXE health and Help. The time it looks back follows **PXE boots from the last** in Settings.

**Alt+Left** and **Alt+Right**, and the mouse's back and forward buttons, go between the tabs and machines you looked at, like a browser.

## PXE health of the site

**Help > PXE health of the site**, the Overview, or `PxeVice.exe /health`. The PXE check looks at one machine; this looks at what every machine depends on: that a PXE point exists and its PXE service runs, that it answers unknown computers, that a task sequence is deployed to All Unknown Computers and available to media and PXE, that the boot image is on every PXE point, and that SMSPXE.log can be read. Each line is OK, a PROBLEM with what to do, or *not known* when this account could not read it. `/health` exits with 0, or 2 when something stops PXE.

![PXE health of the site](docs/images/pxevice-health.png)

## Why a machine does not PXE boot

SMSPXE.log says `no advertisements found` and `Not serviced`, and the machine boots from its disk. PxeVice puts together what decides it:

| Finding | What it means |
|---|---|
| **Required deployment already offered** | A required deployment was offered through PXE and is recorded in `LastPXEAdvertisement`. It is not offered again until the flag is cleared. When the machine booted as unknown, the flag belongs to the Unknown Computer object, and the console can only clear it for every unknown machine at once |
| **Leftover Unknown device record** | A task sequence on an unknown computer created a device record and failed before the computer got a name, so the record is named `Unknown`. While it exists the machine is known, so deployments to Unknown Computers do not apply to it |
| **Last PXE boot was not serviced** | What SMSPXE.log says about the last boot, with the log lines |
| **No task sequence is deployed to it** | No task sequence deployment targets a collection the device, or the Unknown Computer objects, are in |
| **Deployment not available to PXE** | The deployment is made available to Configuration Manager clients only, not to media and PXE |
| **Deployment not available yet** or **expired** | The deployment's schedule keeps it from being offered now |
| **Boot image not on the PXE distribution point** | The PXE point only offers a task sequence whose boot image it has |
| **Unknown computer support is off** | The machine boots as unknown, and the distribution point does not answer unknown computers |
| **Duplicate SMBIOS GUID** or **MAC address** | More than one record has it, such as a firmware that reports the same GUID on many machines, or a shared USB network adapter |
| **Several device records** | The PXE point answers for one of them, which may not be the one the deployment is for |
| **PXE flag for a deleted device** | The device was deleted, but its PXE flag stayed |
| **Can get** | A deployment the machine is offered when it PXE boots, with its collection and boot image |

Each finding says what happened, what to do, and the evidence: the log lines, the table row or the device record.

## Reset

Select one or more machines and press **Reset** (Ctrl+R), or press **Reset this machine** on a PXE boot. PxeVice reads the site again and shows every change before it makes them:

1. Clear the PXE flag with **Clear Required PXE Deployments**, the method the console uses
2. Delete the device records named `Unknown` for the machine. Named devices are only deleted when you turn on **Delete the device from ConfigMgr**, which is marked high risk, and PxeVice asks again before it does. Use it for a device that exists but has no deployment: it then boots as an unknown computer and gets the deployment for All Unknown Computers. The device loses its collection memberships, deployments and variables
3. Delete the machine's rows that are still in `LastPXEAdvertisement`, such as flags of unknown computers and deleted devices
4. Restart the PXE service (WDSServer or SccmPxe) on the PXE distribution points, when you turn that on. On another computer this is done as the service account, which must be a local administrator there. On the PXE server itself PxeVice must run as administrator, and offers to start again as administrator when it does not. It turns on by itself when you delete named devices

![The reset page, with the high risk option and the list of changes](docs/images/pxevice-reset.png)

**Ticket.** Write a ticket number or a few words on why. It is written to the activity log with every change, and `/ticket` does the same on the command line. An administrator can require it.

**A file before a device is deleted.** Before a device is deleted, PxeVice writes what it knows about the machine (its device records, MAC addresses, SMBIOS GUID and PXE flags, and the list of changes) to `%LOCALAPPDATA%\PxeVice\resets`. If the file cannot be written, nothing is deleted. It is a record to read, since a deleted device cannot be made again from PxeVice.

**Tell the user how to boot.** **Copy for the user** puts a message on the clipboard in plain words: plug in the cable, press the boot key (F12 on Dell and Lenovo, F9 on HP, volume down on a Surface) and choose the network option.

**A machine that comes back.** When a machine was reset more than once in the last 14 days, the reset says so: a reset that keeps being needed points at the cause, such as a task sequence that fails.

Deleting a named device only marks it decommissioned: it is gone from the console at once, and the site database removes it later with Delete Aged Discovery Data. PxeVice reads the site again after the deletion and says if the device is still listed. The PXE point remembers a device for a while, so a machine can be answered as the deleted device until the PXE service is restarted. If the next PXE boot is, PxeVice says so and offers to restart the service.

Then PxeVice starts watching and waits for the machine's next PXE boot. Boot it from the network: the status bar and the Activity tab say whether it was offered a task sequence, or why not.

Microsoft does not support direct changes to the site database. PxeVice uses the supported method first, and only deletes rows of the machines you selected.

### Shared network adapters

Many machines can PXE boot with the same USB network adapter, so a MAC address is not always one machine. When a machine has an SMBIOS GUID, PxeVice matches other records on its MAC address only when they have no GUID, so the flags of other machines with the same adapter stay. Without a GUID, named devices that have used the same MAC address are left alone when there is more than one, and the reset page says so. The same goes for firmware that reports one SMBIOS GUID on many machines. When more than 25 rows match one machine, PxeVice deletes none of them.

## Watch

**Watch** (Ctrl+W) reads the site and the new lines of SMSPXE.log every 10 seconds (Settings > Watch and PXE boots), and says in the status bar when a PXE boot comes in. The taskbar button flashes when PxeVice is in the background. When it connects, PxeVice reads up to 8 MB of SMSPXE.log and the rolled-over SMSPXE.lo_; after that only new lines.

### The Watch window

**Watch window** (Ctrl+Shift+W, **Tools** in the sidebar, Help > Watch window, the command palette, or `PxeVice.exe --watch` at start) is a small window that stays on top of other windows, for when you work in another one. Opening it turns Watch on.

<p><img src="docs/images/pxevice-watch.png" width="360" alt="The Watch window with the count of PXE boots, the last hour as bars and the newest PXE boots"></p>

- It shows how many PXE boots came in and how many were not serviced since it opened, the last hour as bars, and the newest PXE boots, 3 to 20 rows (you choose).
- **Open in PxeVice** goes to the selected boot, and **Stop watching** stops. The pin keeps it on top, and it remembers where you put it.
- **Notifications.** A Windows notification comes for a new PXE boot that was not serviced, and for a machine you reset that PXE boots again. **Tell me about PXE boots that were served too** adds the served ones, and **Play a sound with a notification** adds a sound. There is at most one notification every 10 seconds, and the rest are counted as "and N more". The first read is the starting point: boots that were already in the log do not notify.
- **The tray icon.** Notifications come from the icon in the notification area. It is there while the window is open, and always while PxeVice watches with **Keep watching from the tray**. With that on, closing the window keeps PxeVice watching, and the icon's menu has **Show PxeVice**, **Show the Watch window**, **Pause alerts** and **Stop watching**. Without it, closing the window stops watching.

All of these are under **Settings > Watch and PXE boots**.

## PXE distribution points

PxeVice finds every distribution point with PXE turned on from the site, and reads SMSPXE.log on all of them at the same time, so a slow or unreachable server does not hold up the rest: its lines come with a later read. With more than four, less of each log is read when PxeVice connects, 32 MB in all and at least 1 MB each. Settings lists the ones found. **More PXE distribution points** adds servers the site does not list; turn off **Find the PXE distribution points from the site** to use only the servers you give.

## Service account

When supporters do their work through a service account, PxeVice can use it too. Write the account in **Settings > Service account**, as `DOMAIN\name` or `name@domain`, and press **Use it now**. PxeVice asks for the password and connects again with the account for the network, like `runas /netonly`. It does not restart, and needs neither the Secondary Logon service nor administrator rights:

- On the PC the supporter is still themselves: their settings, their files and their name in the activity log
- Over the network PxeVice is the service account: the SMS Provider, the site database, SMSPXE.log and the PXE service. The supporter needs no rights of their own there
- The activity log, the Activity tab and reports say both, such as `CONTOSO\supporter as CONTOSO\svc-pxevice`

The password can be remembered for the supporter's Windows user, encrypted with DPAPI, so PxeVice uses the account when it opens, without asking. **Forget the password** removes it. Windows checks the password the first time PxeVice connects: a wrong one shows as a failed connection.

The service account is only used over the network. On the site server itself the connections are local and use the supporter's own account, so run PxeVice from another PC. The command line uses the account when its password is remembered; `/ownaccount` uses your own account. SMSPXE.log opens in LogVice as a copy read with the account, since LogVice runs with your own account.

## Updates

PxeVice checks when it opens, and then every 6 hours, by asking GitHub for the latest release. The version card at the top of the Overview shows the answer, and a banner says so when there is a newer one. **Update** on the card looks at the release again before it asks, so a release whose files were attached after it was published still installs. When the policy `DisableUpdateInstall` is set, the card has no Update button and says "Updates are managed by your organization." Nothing about you or the site is sent: it is one request for the latest release of `Baldissera88/PxeVice`, like a browser would make. It does not check as SYSTEM, in Windows PE, during Windows setup or the Enrollment Status Page, or while a task sequence runs. `PxeVice.exe /checkupdate` asks from the command line, and is stopped in the same cases.

<p><img src="docs/images/pxevice-update.png" width="560" alt="The update window with the five steps and a bar"></p>

**Update** (in the banner, in Settings > Updates, and in the command palette) shows the release notes and the release page, and **Install** when it can. **Help > Check for updates now** asks at once. Pre-releases and drafts are not offered. A release whose files are not attached yet is not offered either, and PxeVice asks again at the next check.

Installing from PxeVice is **off** until you turn on *Install updates from PxeVice* in Settings > Updates, since the MSI needs administrator rights and a supporter may not have them. When it is on, **Install**:

1. downloads the MSI (or `PxeVice.exe` when this copy was not installed with the MSI) from GitHub's own hosts into `%LOCALAPPDATA%\PxeVice\Updates`,
2. checks it against `SHA256SUMS.txt` from the same release, or the SHA-256 that GitHub gives for the file,
3. closes PxeVice,
4. installs it, with one Windows prompt for administrator rights, and
5. opens PxeVice again with the machine you had selected.

One window shows these steps. The checksum is checked again, with the file locked, just before the installer runs. A file that does not match is deleted and not installed. An update waits while a reset runs, also in another PxeVice window: the helper asks the other windows to close, waits for them, never ends one, and stops with a message when one is running a reset. A PxeVice window that runs a reset does not close until the reset has finished.

**When it fails**, the window says which step failed and why, and has **Retry**, **Show the log** (`install.log` in the update folder) and **Release page**. When an install was started but PxeVice is still the old version at the next start, it says so, and names the likely cause.

**The update to 3.0.0 itself still shows the 2.0 update window**, because the version you have runs it. From the next update you see the new window.

**What's new** (Help menu, Settings > Updates) shows what changed in the six newest versions, from the changelog inside PxeVice, with a link to the older ones.

<p><img src="docs/images/pxevice-whatsnew.png" width="560" alt="What's new in PxeVice, with the newest version first"></p>

To turn it off for everyone, set these values on the PC, for example with a policy:

| Value in `HKLM\SOFTWARE\Policies\PxeVice` | Type | Effect |
|---|---|---|
| `DisableUpdateCheck` | DWORD, 1 | No update check, and no install |
| `DisableUpdateInstall` | DWORD, 1 | The check still runs, but there is no Install button |

Install is offered when the release has `PxeVice.msi` (or `PxeVice.exe`) and a checksum for it. [docs/TROUBLESHOOTING.md](docs/TROUBLESHOOTING.md) lists what to do when it is not.

## When the connection is lost

When the site, its database or SMSPXE.log cannot be reached after PxeVice has read them, it keeps the last data on screen and shows **No connection - showing what was read at 10:42** with **Retry**. When only one PXE distribution point is out, the line names it. PxeVice reads again by itself when the network is back, at most every 10 seconds, and the line goes away after a good read. **Reset** is off until then, because it needs the site. A lost connection before the first read shows the error with the Settings button, as before.

<p><img src="docs/images/pxevice-offline.png" width="640" alt="The window with the line No connection - showing what was read at 10:42 and a Retry button"></p>

## Sites

**Site** in the toolbar switches between saved sites, such as one per customer. **Save this site as** keeps the site server, the site database, the PXE distribution points and where SMSPXE.log is under a name. On the command line, `/use <name>` uses a saved site.

## Reports

**Export** (Ctrl+E) saves an HTML report of the selected machines for the ticket: the PXE check with its evidence, the PXE boots and the changes made in this session. It follows the light or dark mode of the browser and has a print layout. **Copy for the ticket** puts the check on the clipboard as text. **Machines on the list as CSV** and **PXE boots as CSV** in the Export menu save the machines and the PXE boots, as UTF-8 with a byte order mark, so Excel opens them right. A cell that starts with `=`, `+`, `-` or `@` gets a leading apostrophe, so a spreadsheet does not run it as a formula.

## Activity log

Every change, and every next PXE boot after a reset, is written to `%LOCALAPPDATA%\PxeVice\PxeVice.log` in the CMTrace format, with who made it. **Open the activity log in LogVice** on the Activity tab opens it.

## Help

The **Help** button has **PXE health of the site**, **Watch window**, **What's new in PxeVice**, **Check for updates now**, **What is sent (usage data)**, **Report a problem**, **Suggest a feature**, **Tell the author you use PxeVice**, **Keyboard shortcuts**, **Command line**, **New layout** (or **Classic layout**), PxeVice on GitHub and About (F1). The first three of those, Report a problem, Suggest a feature and Tell the author, open a GitHub issue, a GitHub discussion or an e-mail, filled in with what is on the page. You look it through and send it: PxeVice sends nothing by itself. What PxeVice adds is the version, Windows, what was open and the last errors, with site, server, machine and user names, MAC addresses, IDs and links replaced by `<name>`, `<mac>`, `<id>` and `<link>`.

## Themes

Settings shows seven choices as tiles: **System** (follows the Windows app mode), **Light**, **Dark**, **Vice** (the default), and **Terminal**, **Amber** and **Synthwave**. Terminal and Amber have square corners and show counts in a monospace font. They are the same themes as in TrackVice. The Theme button in the toolbar steps through them, and `--theme <name>` starts PxeVice with one for that run only.

<table>
  <tr>
    <td><img src="docs/images/pxevice-light.png" alt="PxeVice in the Light theme"></td>
    <td><img src="docs/images/pxevice-dark.png" alt="PxeVice in the Dark theme"></td>
  </tr>
  <tr>
    <td><img src="docs/images/pxevice-terminal.png" alt="PxeVice in the Terminal theme"></td>
    <td><img src="docs/images/pxevice-synthwave.png" alt="PxeVice in the Synthwave theme"></td>
  </tr>
</table>

In a narrow window the buttons that do not fit fold into **More**:

<p><img src="docs/images/pxevice-narrow.png" width="480" alt="PxeVice in a narrow window"></p>

## Command line

```text
PxeVice.exe                            Open the window
PxeVice.exe --demo                     Open the demo
PxeVice.exe --theme <name>             Use that theme for this run only (system, light, dark, vice, terminal, amber, synthwave)

PxeVice.exe /list                      List machines with leftover PXE data or a PXE boot that was not serviced
PxeVice.exe /requests [/hours <n>]     List the PXE boots in SMSPXE.log (default the last 24 hours, 0 for all)
PxeVice.exe /check /mac <mac>          Check why a machine does not PXE boot. Also with /guid <guid> or /name <name>
PxeVice.exe /health                    Check the PXE setup of the whole site
PxeVice.exe /report <file.html>        Save a report of a machine (with /mac, /guid or /name) or of every listed machine
PxeVice.exe /reset /mac <mac>          Reset a machine. Also with /guid <guid> or /name <name>
  /whatif                              Show what /reset would change, and change nothing
  /ticket <text>                       A ticket or reference, written to the activity log with every change
  /removedevice                        Also delete named device records that match
  /keepunknown                         Do not delete device records named Unknown
  /restartpxe                          Restart the PXE service afterwards (on by default with /removedevice)
  /keeppxe                             Do not restart the PXE service, also with /removedevice
  /checkupdate                         Ask GitHub if there is a newer PxeVice

  /use <name>                          Use a site saved in PxeVice
  /site <server>                       The site server with the SMS Provider (default: this computer or Settings)
  /sql <server> /db <name>             The site database, when it is not found from the SMS Provider
  /pxe <servers>                       PXE distribution points, separated by commas
```

A MAC address can be written with colons, dashes or nothing in between. The exit code is 0 when done, 1 on an error, and 2 when nothing was found for the machine, or for `/check` and `/health` when something blocks PXE. In PowerShell, use `Start-Process -Wait -PassThru` to get it. The policies in [Deploy](#deploy-with-intune-or-configmgr) apply to the command line too.

```powershell
.\PxeVice.exe /check /mac 00-15-5D-23-21-3B
.\PxeVice.exe /reset /mac 00-15-5D-23-21-3B /whatif
.\PxeVice.exe /reset /mac 00-15-5D-23-21-3B /ticket INC0012345
```

## Keyboard

Help > Keyboard shortcuts shows the keys of the layout you use.

| Key | Classic layout | New layout |
|---|---|---|
| F5 | Read the site and SMSPXE.log again | Same |
| Ctrl+W | Start or stop watching | Same |
| Ctrl+Shift+W | Open or close the Watch window | Same |
| Ctrl+R | Reset the selected machines | Same |
| Ctrl+E | Report of the selected machines | Same |
| Ctrl+L | Open SMSPXE.log in LogVice | Same |
| Ctrl+F | Search machines and PXE boots | Same |
| Ctrl+K, Ctrl+P | The command palette | Same |
| Ctrl+1 to Ctrl+5 | Overview, Machines, PXE boots, PXE flags, Activity | Same five pages |
| Ctrl+6 | | Health |
| Alt+Home | | Overview |
| Ctrl+B | | Fold or unfold the sidebar |
| Ctrl+Tab, Ctrl+Shift+Tab | The next and the previous tab | The next and the previous page |
| Ctrl+PgDn, Ctrl+PgUp | Same as Ctrl+Tab | Same as Ctrl+Tab |
| Alt+Left, Alt+Right | Back and forward, also with the mouse's side buttons | Same |
| Ctrl+C | Copy the selected row | Same |
| Ctrl+, | Settings, in a window | Settings, as a page |
| F1 | About and the command line | Same |
| Esc | Clear the search, or close a page | Same |

Left, Right, Home and End move within choices, tabs and the theme tiles.

## Settings

**Settings** (Ctrl+,) has a subject on the left and a search on top. A dot marks a setting you changed, and **Reset** on a page puts its defaults back (your account and saved sites are not touched). In the new layout it is a page, and a change applies at once.

| Subject | Holds |
|---|---|
| General | The theme, and watching when PxeVice opens |
| Appearance | The layout (classic or new) and folding the sidebar |
| Site | The site server, SQL Server, site database, the PXE distribution points, where SMSPXE.log is, and the saved sites |
| Service account | The account PxeVice connects with, and **Use it now** |
| Watch and PXE boots | How often Watch reads, watching after a reset, how far back PXE boots are shown (1 hour to 3 days), and the Watch window: notifications, sound, the tray and the number of rows |
| Reset | Whether Unknown records are deleted and the PXE service restarted when the reset page opens, and the policies that limit a reset, when they are set |
| Updates | The update check and installing from PxeVice, **What's new**, and **Check now** and **Update** |
| LogVice | Where LogVice is |
| Data and privacy | Usage data and **What is sent**, the settings file, where settings are stored, and the activity log |
| What you need | The rights each part needs |

What is new in 3.0:

- **Changed** beside the search lists every setting that differs from its default, with **Show** and **Reset** for each.
- **Reset** beside a changed setting puts back its default. A setting that a policy fixes is skipped.
- **Locked by policy.** A setting that an administrator has fixed is faded, and says which policy fixed it and to what.
- **When it applies.** Under each setting: at once, when Settings closes, at the next read of the site, or at the next start.
- **Settings file** (Data and privacy). **Export** saves your settings to a file. **Import** first shows every change, flags a change of site, skips locked settings, and asks before it applies anything. The file never holds the service account, passwords, saved sites or usage data.

They are kept in `HKCU\Software\PxeVice`.

![Settings with the Site subject](docs/images/pxevice-settings.png)

## Try it without a site

`PxeVice.exe --demo` opens a site with typical cases: a machine with a leftover Unknown record after a failed task sequence, a device whose required deployment was already offered, a kiosk PC whose deployment is for clients only, a spare PC with a firmware SMBIOS GUID that many machines share, a deleted device with its flag, and a USB network adapter. Its SMSPXE.log lines are read through the same code as a real log, and a machine that is reset PXE boots again after a few seconds. The screenshots in this README come from it. `--shot <file> --page <name> --size <W>x<H> --select <machine> --tab <n>` saves a picture of the window or of a page and closes. `--page` is one of `overview`, `machines`, `boots`, `flags` and `activity` (with `--layout new`; in the classic layout `--tab <n>` picks the tab), `health`, `settings` (with `--select <subject>`), `palette`, `update` (with `--select downloading`, `installing`, `failed` and others), `updatenotes`, `whatsnew`, `watch`, `usage`, `usage-ask`, `shortcuts`, `commandline`, `about`, `reset`, `help`, `help-problem`, `help-feature` or `help-author`. Add `--layout new` for the new layout, `--fold` for the folded sidebar and `--offline` for the lost connection line; `--tab` is 0 for Overview to 4 for Activity. A demo or screenshot run sends nothing, asks GitHub for nothing, keeps what it changes in the settings only until it closes, writes no activity log (the files it writes before a reset go to the temporary folder) and shows made-up Windows paths.

## Privacy and safety

Reading, watching, the PXE check and reports change nothing. PxeVice talks to the SMS Provider, the site database and the PXE distribution points you name, to GitHub to ask for the latest release (when it opens and then every 6 hours; turn it off in Settings > Updates or with a policy value), and, only if you turn it on, to the author's Azure Application Insights with [anonymous usage data](docs/PRIVACY.md#anonymous-usage-data). It talks to nothing else.

**Usage data is off until you turn it on.** PxeVice asks once. When it is on, it sends once a day the version, the Windows build, the theme and layout, which features you used and how often, how many PXE points and saved sites you have as a range, and the type of a crash. It never sends the name of a machine, user, site or server, a MAC address, an SMBIOS GUID, a site code or a line of a log. **Settings > Data and privacy > What is sent** shows the next message exactly as it is sent, and the policy `DisableUsageData` turns it off for everyone. Details, and what PxeVice keeps on the PC, are in [docs/PRIVACY.md](docs/PRIVACY.md).

How PxeVice protects the site, what a release is checked against and how to report a vulnerability are in [SECURITY.md](SECURITY.md).

A service account's password is only kept when you choose to, encrypted with DPAPI for your Windows user in `HKCU\Software\PxeVice`. A supporter who can start PxeVice with the account can do everything the account can do, so give it only the rights in [Requirements](#requirements).

A reset changes the site only after you confirm the list of changes: it clears PXE flags, deletes device records and rows in `LastPXEAdvertisement`, and restarts the PXE service when you choose it. Every change is written to the activity log with the Windows account that made it, and the ticket if there is one. The one change that cannot be undone, deleting a device, is marked high risk, asks twice, and can be forbidden with a policy.

## Limitations

- Microsoft does not document the lines of SMSPXE.log. PxeVice reads the MAC address and SMBIOS GUID at the start of a line, the architecture, the boot action reply and the words `no advertisements found` and `Not serviced`. Lines it does not recognise are left out.
- Whether a deployment is available to PXE is read from the deployment's flags in `SMS_Advertisement`, and its schedule from its available and expiry times.
- The PXE check reads collection membership as the site has it now. A collection that has not been evaluated since a device was added shows the old membership.
- The check looks at deployments, boot images and the distribution point. Network causes, such as DHCP options, IP helpers or a firewall, are not visible to it: when the machine's PXE boots are missing from SMSPXE.log, the request did not reach the PXE point.
- Direct changes to the site database are not supported by Microsoft. PxeVice only deletes rows the supported method did not clear.
- The service account works over the network only, like `runas /netonly`. On the site server PxeVice connects locally with the supporter's own account.
- The exe and MSI are unsigned. SmartScreen warns on downloaded copies, and AppLocker or WDAC need them signed with your own certificate.
- After a lost connection PxeVice shows what it read before. The times in it are those of the last good read, and nothing is changed from stale data: a reset needs a connection and reads the site again first.

## Build from source

On Windows, with the C# compiler that ships with .NET Framework:

```powershell
.\build.ps1          # PxeVice.exe
.\build.ps1 -Msi     # and PxeVice.msi, with WiX Toolset 3
.\bump.ps1 3.1.0     # set a new version
```

On Linux, with Mono and msitools: `./build.sh` builds the exe, `./package.sh` the exe and the MSI, `./tests/run.sh` runs the tests, `./release-check.sh` checks a release before it is published, and `./bump.sh 3.1.0` sets a new version. The [GitHub workflow](.github/workflows/build.yml) does the same on every push, and on a published release it attaches `PxeVice.exe`, `PxeVice.msi` and `SHA256SUMS.txt`, with a build attestation, and starts the release notes with how to verify them. [docs/TESTING.md](docs/TESTING.md) is the checklist for checking PxeVice on a site, and [docs/RELEASE.md](docs/RELEASE.md) describes how a release is made.

## More documentation

| Page | Holds |
|---|---|
| [docs/TROUBLESHOOTING.md](docs/TROUBLESHOOTING.md) | One line per problem: what you see, the usual cause and the fix |
| [docs/PRIVACY.md](docs/PRIVACY.md) | What PxeVice reads, keeps and sends, where, and how to delete or turn it off |
| [SECURITY.md](SECURITY.md) | Supported versions, reporting a vulnerability, what PxeVice does to a site, checking a download |
| [docs/TESTING.md](docs/TESTING.md) | The checklist for checking PxeVice on a site |
| [docs/RELEASE.md](docs/RELEASE.md) | How a release is made |
| [CHANGELOG.md](CHANGELOG.md) | Every version |
| [ROADMAP.md](ROADMAP.md) | What is planned |

## Roadmap

What is planned next is in [ROADMAP.md](ROADMAP.md).

## Contributing

Bugs and ideas are welcome: **Help > Report a problem** and **Suggest a feature** fill in a GitHub issue or discussion for you, and show exactly what goes along. Code changes are not taken as pull requests; describe the change in an issue instead.

## License

PxeVice is under the [Vice Tools License](LICENSE) 1.0. You may download, install and use it free of charge, for yourself, inside your organization and when you work for your customers, and deploy the official releases to the devices you manage with Intune, Configuration Manager or Group Policy. Without written permission you may not copy, change, translate or build on the source code, share, publish, sell or host PxeVice or its source code for others, or remove the copyright notices. The source code is public so you can see what PxeVice does, and that does not give you more rights than the license. The names PxeVice, LogVice, TrackVice and the others may only be used to refer to the software. Versions released before the license was added, up to 2.0.0, keep the MIT license they were released with.

For other uses or questions, write to [dbal.itx@gmail.com](mailto:dbal.itx@gmail.com).

## Author

Daniel L. Baldissera
