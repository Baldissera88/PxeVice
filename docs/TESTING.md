# Testing PxeVice on a site

A checklist for checking PxeVice against a real Configuration Manager site. Use a lab site or a test collection, and a virtual machine that can PXE boot.

## Before you start

- [ ] A virtual machine with a network adapter that can PXE boot, and its MAC address noted
- [ ] A task sequence deployed to a collection with All Unknown Computers, available to Configuration Manager clients, media and PXE
- [ ] A second task sequence deployment that is **required**, to a test collection
- [ ] LogVice installed, to compare with SMSPXE.log

## Connecting

- [ ] PxeVice on the site server connects without Settings, and the subtitle shows the site code, the site database and the PXE distribution points
- [ ] On another PC, with the site server in Settings, it connects the same way
- [ ] The PXE boots tab shows boots from SMSPXE.log. When it does not, the status bar says why, and SMSPXE.log in Settings fixes it
- [ ] Settings lists every PXE distribution point of the site, and the PXE boots tab has boots from all of them
- [ ] A server in **More PXE distribution points** is added to the ones found. With **Find the PXE distribution points from the site** off, only the servers given are used
- [ ] With one PXE distribution point turned off, the others are still read, and the status bar says the slow one comes later
- [ ] **SMSPXE.log** opens the log in LogVice

## PXE boots

- [ ] Turn on **Watch** and PXE boot the virtual machine as an unknown computer. Within the watch time the status bar says a PXE boot came in, and the PXE boots tab shows it with its MAC address, SMBIOS GUID, architecture and result
- [ ] The log lines of the boot match SMSPXE.log in LogVice
- [ ] A boot that was offered a task sequence shows the deployment ID and name
- [ ] A boot that was not serviced is red, and the machine is on the Machines tab

## PXE check

- [ ] **Unknown record**: start the task sequence on the unknown machine and stop it before the computer gets a name (turn the machine off during Apply Operating System). Reboot it from the network. The check shows the leftover Unknown record and the last boot not serviced
- [ ] **Required deployment**: add the device to the collection with the required deployment, let it run, and PXE boot it again. The check shows the required deployment already offered
- [ ] **Clients only**: set a deployment to Only Configuration Manager clients. The check shows it is not available to PXE
- [ ] **Expired**: set an expiry time in the past. The check shows the deployment expired
- [ ] **Boot image**: remove the boot image from the PXE distribution point. The check shows the boot image is not there
- [ ] **Unknown computer support**: turn it off on the distribution point. An unknown machine shows it
- [ ] **Can get**: with everything in place, the check lists the deployment the machine can get
- [ ] **Copy for the ticket** gives the same text as the check
- [ ] **Export** saves an HTML report that opens in the browser, in light and dark mode

## Reset

- [ ] Reset the machine with the Unknown record. The reset page lists the changes: clear the flag, delete the Unknown record, delete the row
- [ ] After the reset Watch starts, and the banner says PxeVice waits for the next PXE boot
- [ ] PXE boot the machine. The status bar and the Activity tab say it was offered the task sequence
- [ ] The device is gone from the console, and `LastPXEAdvertisement` has no row for its MAC address and SMBIOS GUID
- [ ] `%LOCALAPPDATA%\PxeVice\PxeVice.log` has a line for every change and for the next boot, and opens in LogVice
- [ ] A reset with **Restart the PXE service afterwards** restarts WDSServer or SccmPxe on the distribution point
- [ ] Turning on **Delete the device from ConfigMgr** turns on the restart with it. After the reset the Activity tab says `Deleted (decommissioned)` for the device, and it is gone from the console
- [ ] Reset a named device without the restart and PXE boot it at once. If SMSPXE.log answers for the deleted device, the banner says the PXE point still remembers it, and **Restart PXE service** restarts WDSServer or SccmPxe on that distribution point

## Shared adapters

- [ ] PXE boot two virtual machines with the same MAC address and different SMBIOS GUIDs. Resetting one of them leaves the other's PXE flag

## Service account

- [ ] With an account in Settings, **Use it now** asks for the password and connects again. The subtitle says `as <account>`
- [ ] It works with PxeVice started as administrator, and with the Secondary Logon service stopped
- [ ] With a supporter account that has no rights in Configuration Manager, PxeVice reads the site and SMSPXE.log through the service account
- [ ] A reset with the service account writes `<supporter> as <account>` in the activity log
- [ ] A wrong password shows as a failed connection with a hint to check it
- [ ] With **Remember the password**, PxeVice uses the account when it opens, without asking. **Forget the password** makes it ask again
- [ ] **SMSPXE.log** opens a copy in LogVice, read with the account
- [ ] `PxeVice.exe /list` uses the account when the password is remembered, and `/ownaccount` does not
- [ ] On the site server, PxeVice says it connects with your own account

## Sites

- [ ] **Site > Save this site as** saves the site, and **Site** switches between two saved sites
- [ ] `PxeVice.exe /use <name> /list` uses the saved site

## Command line

- [ ] `/list` lists the same machines as the window
- [ ] `/requests` lists the PXE boots, and `/hours 1` only the last hour
- [ ] `/check /mac <mac>` prints the check, with exit code 2 when something blocks PXE and 0 when not
- [ ] `/report <file.html> /mac <mac>` saves the report
- [ ] `/reset /mac <mac> /whatif` lists the changes and changes nothing
- [ ] `/reset /mac <mac>` resets the machine

## Updates

- [ ] On a PC with internet and an older PxeVice, a banner says a newer version is available, and **Update** shows the release notes
- [ ] `PxeVice.exe /checkupdate` says the same and prints the release link; on the newest version it says it is up to date
- [ ] With **Check for updates** off in Settings, or `DisableUpdateCheck` set to 1 under `HKLM\SOFTWARE\Policies\PxeVice`, nothing is asked and Check now says why
- [ ] With **Install updates from PxeVice** off, there is no Install button. After turning it on, Install downloads, closes PxeVice, installs the MSI after the Windows administrator prompt and opens the new version
- [ ] A copy run from a folder (not installed with the MSI) replaces its own PxeVice.exe and opens again
- [ ] A release with the MSI and exe but no SHA256SUMS.txt still offers Install (GitHub's checksum is used). A release without the MSI or exe shows the release page, and the Update page says why Install is missing. `DisableUpdateInstall` set to 1 removes the Install button

## Themes

- [ ] Settings > General shows seven theme tiles. Choosing Terminal, Amber or Synthwave changes the whole window and every dialog at once, and the choice is kept the next time PxeVice opens
- [ ] On a new install (no `Theme` value in `HKCU\Software\PxeVice`) PxeVice opens in Vice
- [ ] Terminal and Amber have square corners and show the counts in a monospace font. The text is readable on the grid, the detail pane and in the dialogs
- [ ] `PxeVice.exe --theme terminal` opens in Terminal without changing the saved theme

## Administrator

- [ ] PxeVice started normally on the PXE server, a reset with **Restart the PXE service afterwards** fails with "Access is denied", and a banner offers **Restart as administrator**. The button asks for administrator rights and opens PxeVice again. After that a reset restarts WDSServer
- [ ] Declining the Windows prompt leaves PxeVice as it is and says so in the status line
- [ ] A reset that went well takes the banner away

## Deleting a device (high risk)

- Reset a machine that is Not serviced and has a device record: the dialog explains that no deployment reaches it
- "Delete the device from ConfigMgr" is red, tagged High risk, and off
- Turn it on: the step in the list is red, and the PXE service restart turns on
- Press Reset: a question names the device, and No is the default. No keeps the dialog open and changes nothing

## In short

- Select a machine: the top of the detail pane says in one line whether it will get an installation, in the colour of the result
- Why it starts from the network, What stops it, Who can fix it and What to do are written without ConfigMgr words
- How the PXE boot went shows OK and STOPPED lines that end where the boot stopped
- Copy for the ticket and Export start with the same text

## Help and narrow windows

- Help > Report a problem: type text, the page lists version, Windows, what was open and the last errors, with names, MAC addresses and links replaced; Open a GitHub issue opens the browser with the form filled in; Open an e-mail opens the mail program, or copies the text when there is none
- Suggest a feature and Tell the author open their pages and links the same way
- Make the window narrow (about 700 px wide): Watch, Site and others fold into More, and More opens a menu with them
- At 125 % and 150 % scaling every dialog fits on the screen
- `PxeVice.exe --demo --shot out.png --page help-problem --size 1100x700` saves a picture of the page and closes

## 2.0.0

- [ ] **Overview** opens first, says how many PXE boots came in the last day and how many machines need a look, and **Open** goes to the machine. A machine opened lately is listed
- [ ] **Alt+Left**, **Alt+Right** and the mouse's back and forward buttons move between the tabs and machines
- [ ] **Settings** has nine subjects, the search finds *password* and *CM_*, a changed setting gets a dot, and **Reset** on a page puts the defaults back without touching the account or the saved sites
- [ ] **Help > PXE health of the site** shows OK, PROBLEM or not known for each point and for the deployment to All Unknown Computers. Turn off unknown computer support on a PXE point: it becomes a problem. `PxeVice.exe /health` exits with 2
- [ ] **Ticket**: write one in a reset. Every line the reset adds to the activity log ends with `ticket <text>`
- [ ] **Delete the device** writes a file in `%LOCALAPPDATA%\PxeVice\resets` before the device is deleted. Make the folder read-only: the reset stops and deletes nothing
- [ ] **Policies**: import `policy/PxeVice.admx`. With *Read only* on, Reset says it is not allowed in the window and with `/reset`. With *Require a ticket* on, Reset stays off until a ticket is written. With *Most machines in one reset* set to 1, two machines are refused
- [ ] **Copy for the user** puts a message with the right boot key on the clipboard
- [ ] Reset the same machine twice within a day: the second reset says it was reset before
- [ ] Search finds a machine by its MAC address written with dashes, with dots and without separators, and by its SMBIOS GUID with braces
- [ ] **Reset this machine** on a PXE boot opens the reset for the machine
- [ ] A release made from a tag has `PxeVice.exe`, `PxeVice.msi` and `SHA256SUMS.txt`, and `gh attestation verify .\PxeVice.msi -R Baldissera88/PxeVice` says the build is from the repository

## 3.0.0

The logic is covered by `./tests/run.sh`. These are the checks that need real Windows and a real site. Run them on Windows 10 and 11, at 100 %, 125 % and 150 % scaling where it says so.

### The new layout

- [ ] **New layout** on the Overview opens the new layout, **Classic layout** goes back, and nothing is read again (the status bar shows no new read). The same from the Help menu, Settings > Appearance and the command palette. The choice is kept the next time PxeVice opens
- [ ] The Machines, PXE boots, PXE flags and Activity pages keep their selection and scroll position when you move away and back. The grids and the search box are not lost when you switch layouts several times
- [ ] Ctrl+1 to Ctrl+6, Alt+Home, Ctrl+Tab, Ctrl+Shift+Tab, Ctrl+PgDn and Ctrl+PgUp go to the right pages. Ctrl+B folds the sidebar. Alt+Left, Alt+Right and the mouse's back and forward buttons restore the selected machine, the filter and the search of the page
- [ ] A window narrower than 1000 pixels folds the sidebar by itself. At 900 and 700 pixels the top bar drops its labels and then the range, and nothing overlaps (also at 125 % and 150 %). The icons of the compact top bar show with the real icon font
- [ ] The Health page reads on the first visit and on **Refresh**, and shows the same lines as Help > PXE health of the site
- [ ] The Settings page applies a change at once. Leaving it applies the site fields (PxeVice connects again). **Changed**, **Reset** and the chips fit at 900 and 700 pixels
- [ ] Export menu: it opens under the Export button in both layouts
- [ ] With the policy `Layout` set to `New` or `Classic`: PxeVice opens in that layout, `--layout` is ignored, no switch is shown, and Settings > Appearance says it is locked by the policy
- [ ] `--layout new`, `--layout classic` and `--fold` work for one run, and do not change the saved choice

### The command palette

- [ ] Ctrl+K and Ctrl+P open it in both layouts. Typing finds a page, a machine (also by MAC address with dashes, colons, dots or none), an action, a setting and a Help page. Enter runs it, Esc closes it, and the keys are shown next to the commands
- [ ] The entries of Update PxeVice, Check for updates now, What's new, Export settings, Import settings, Changed settings and the Watch window work

### Updates

- [ ] With a newer release on GitHub: the version card at the top of the Overview says Checking for updates and then "x.y.z is ready" the moment PxeVice opens (not after a delay, and also when the last check was a minute ago), the banner says so, and the card checks again within 6 hours if you leave it open. The window opens as fast as before
- [ ] The version card, in the classic layout and in the new one: the first line is the state, the second has "Installed:", the version, MSI or exe, and the build date. Up to date shows the time (HH:mm). **Check now** asks again. With GitHub blocked it says "GitHub could not be reached" with **Check again**, and a newer version found earlier stays on the card. With *Check for updates* off in Settings it says "Update check is off" and **Check now** still asks; with the policy `DisableUpdateCheck` it says "Updates are managed by your organization" and Check now is off. With the policy `DisableUpdateInstall` the card has no Update button. As SYSTEM, in Windows PE, during setup or in a task sequence it says why there is no check, and Check now is off. Tab reaches the card once; Left and Right move between its buttons; a narrow window puts the buttons under the text
- [ ] **Update** on the card says "Looking at x.y.z again…", asks GitHub again, then shows the question and the update window as the banner does. A release whose files were attached after it was published installs. **What's new** shows the notes of the newer release. The Version row in Settings > Updates says the same as the card, and **Check now** there shows its answer on the card
- [ ] **Update** shows the notes. **Install** opens the update window with the steps downloading, checking, closing, installing and starting, and the bar fills with the download and then moves. PxeVice opens again in the new version with the machine you had selected
- [ ] The MSI install with `msiexec /qn` and the UAC prompt: the prompt appears over or behind the update window, and declining it shows the 1223 message with **Retry**
- [ ] A copy run from a folder (not installed with the MSI) replaces its own `PxeVice.exe` while the checked copy is held, and opens again. The helper window appears at the same place as PxeVice's window
- [ ] A wrong checksum (change a byte of the downloaded file while the window shows Checking, or use a release whose `SHA256SUMS.txt` is for other files): the file is deleted and the window says the checksum does not match, with **Retry**, **Show the log** and **Release page**
- [ ] A release that is a pre-release or a draft is not offered. A release without files attached is not offered, and the Settings > Updates version line says it is being published
- [ ] Behind a proxy that needs credentials the download and the redirects work. The check says "GitHub could not be reached" when GitHub is blocked
- [ ] An install that leaves the old version (point it at a release with the files of an older version) shows "was installed, but this is still PxeVice ..." at the next start
- [ ] Start a reset and press Update: it waits and says so. After the reset it installs
- [ ] As SYSTEM, in Windows PE, during OOBE or the ESP and in a task sequence PxeVice shows "Not ..." instead of checking. A `--shot` run does not check
- [ ] With `DisableUpdateCheck` or `DisableUpdateInstall` set to 1, the rows are locked and say the policy
- [ ] The update window and the notes cards at 100 %, 125 % and 150 %, in the Light, Vice and Terminal themes. Release page, links in the notes and **Show the log** open
- [ ] **The update from 2.0.0 to 3.0.0 shows the 2.0 update window.** The next update shows the new one
- [ ] **What's new** in the Help menu and in Settings > Updates shows six versions and a link to the older ones, with long words broken to fit

### Settings

- [ ] **Changed** lists what you changed, with **Show** and **Reset**. A setting that a policy fixes is skipped by Reset on a page and per setting
- [ ] Set `ReadOnly`, `DisableDeviceDeletion`, `RequireTicket`, `MaxMachinesPerReset`, `Layout`, `DisableUsageData`, `DisableUpdateCheck` and `DisableUpdateInstall` with `policy/PxeVice.admx` 1.1 in gpedit or Intune: the locked rows are faded and say "Locked: your organization has set it to ... with the policy ...". Settings > Reset shows the four reset policies that are set
- [ ] **Settings file**: Export, then change a few settings and Import. The preview lists every change. A file that changes the site fields asks to connect again when Settings closes, and says so in the preview. A file with a locked setting skips it. UNC and drive paths for SMSPXE.log, and the path of LogVice, import. The file has no service account, password, saved sites or usage data
- [ ] Each setting says when it applies: at once, when Settings closes, at the next read or at the next start. Changing **Read every** (Watch) takes effect at once
- [ ] Scroll bars are dark in the dark themes in Settings, the lists, the detail pane, the combo boxes and the notes, and the wheel, drag and click beside the thumb work (also at 125 % and 150 %)

### Lost connection

- [ ] Pull the network cable or turn off the VPN with data on screen: the line "No connection - showing what was read at HH:mm" appears with **Retry**, the data stays, and **Reset** is off with "No connection to the site."
- [ ] Turn it back on: PxeVice reads again by itself within 10 seconds, and the line goes away. **Retry** while the first read is still going does not start two reads
- [ ] A VPN that drops (SQL error 53, 10060 or -2), a WMI "RPC server is unavailable" and an SMB error for SMSPXE.log are each taken as a lost connection. A wrong password or a missing right is **not**: it shows the error banner
- [ ] One PXE point off: the line names it, and the other points and Reset keep working
- [ ] Sleep and resume, RDP disconnect and reconnect, and a switch between Wi-Fi and wired
- [ ] A lost connection before the first read shows the error banner with the **Settings** button

### The Watch window

- [ ] Ctrl+Shift+W, the sidebar row, Help > Watch window and `--watch` open it. It stays on top of other windows and on a second monitor, and remembers its place. The pin switches staying on top
- [ ] PXE boot a virtual machine that is not serviced: a Windows notification comes, with Focus Assist off, with PxeVice run normally and as administrator. A machine you reset and that boots again notifies too, also when it was served
- [ ] Boots that are in SMSPXE.log when PxeVice starts do not notify. Several boots in 10 seconds give one notification with "and N more"
- [ ] **Tell me about PXE boots that were served too**, **Play a sound** and **Rows in the Watch window** (3 to 20) take effect
- [ ] **Keep watching from the tray** on: closing the window keeps watching, the icon has Show PxeVice, Show the Watch window, Pause alerts and Stop watching. Off: closing the window stops watching, and there is no icon without the window. The icon is gone after PxeVice ends or crashes
- [ ] **Open in PxeVice** and a click on a notification go to the PXE boot

### CSV

- [ ] **Machines on the list as CSV** and **PXE boots as CSV** open in Excel with the right letters (the byte order mark). A machine named `=cmd` or `@x` shows with a leading apostrophe and is not run

### Usage data

- [ ] On a fresh profile (no `UsageData` value) the question bar shows once. **No thanks** stores a no and nothing is counted. **Turn on** stores a yes
- [ ] **What is sent** shows the message with no machine, site, server, user or account name, no MAC address or SMBIOS GUID. Run a reset on a demo and on a real site and compare
- [ ] Nothing is sent from `--demo`, with `--shot`, on the command line, as SYSTEM, in Windows PE, during OOBE or the ESP, or in a task sequence. The question is not asked there either
- [ ] With the policy `DisableUsageData` = 1: no question, the row says your organization has turned it off, and nothing is counted or sent
- [ ] Through a proxy the message arrives (check the workbook filter on `cloud_RoleInstance` = PxeVice). Turning it off removes the install ID. The day roll-over at midnight sends the finished day once

### Accessibility

- [ ] Narrator and NVDA read toggles as check boxes with On or Off, the segmented choices and the theme tiles as radio buttons in a list ("Vice, 4 of 7, selected"), the tabs, the settings subjects list, the Locked by policy chip, and the icon buttons by name
- [ ] Left, Right, Home and End move in choices, tabs and tiles. Ctrl+Tab goes between views. A focus ring is visible on tabs and tiles
- [ ] The update steps are painted text and are not read by Narrator: note it, it is a known gap
- [ ] A selected and a hovered row is readable in every theme

### Look and files

- [ ] The classic layout looks as in 2.0.0 apart from the **New layout** button and Settings > Appearance: compare `--shot` pictures of both with the pictures of 2.0.0
- [ ] Re-parenting the grids between layouts, the backdrop of the palette, the Export menu, and DPI 125 % and 150 % in both layouts
- [ ] `PxeVice.exe` builds with `csc` and `-warnaserror` (`build.ps1`, with the reference to `Accessibility.dll`) and with Mono (`./build.sh`)
- [ ] `release-check.sh` passes, and the release has `PxeVice.exe`, `PxeVice.msi` and `SHA256SUMS.txt`. `gh attestation verify .\PxeVice.msi -R Baldissera88/PxeVice` says the build is from the repository
- [ ] The MSI installs clean, upgrades 2.0.0 with PxeVice open, and uninstalls
- [ ] The pictures in `docs/images` show this version (see Screenshots in [RELEASE.md](RELEASE.md))
