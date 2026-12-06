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
