# Troubleshooting index

One line per problem: what you see, the usual cause, and the fix. The link at the end of a line goes to the details.

## Connecting to the site

| What you see | Usual cause | Fix |
|---|---|---|
| A red banner: "Could not connect to SERVER: ..." with a **Settings** button | The server is not the SMS Provider of the site, it is off or not reachable, the name is wrong, or the account has no WMI rights on it | Settings > Site: write the server with the SMS Provider as **Site server**. Check that you can reach it and that the account is in the SMS Admins group of the server or has a role in Configuration Manager. [Requirements](../README.md#requirements) |
| "Could not read CM_P01 on SQLSERVER: Login failed for user ..." | The account has no login on the site database server, or no `SELECT` on the database | Give the account a login and `SELECT` on `v_R_System`, `v_Advertisement`, `v_Package` and `LastPXEAdvertisement` (Windows authentication). With a [service account](../README.md#service-account), give it to that account. Settings > What you need lists the rights |
| "Cannot open database P01 requested by the login" (or `Cannot open database CM_<site>`) | The database name is wrong. The database is called `CM_` and the site code, such as `CM_P01` | Settings > Site > **Site database**: write `CM_P01`, or empty it so PxeVice finds it from the site |
| "The RPC server is unavailable" | The server is off or on another network, the VPN is down, or a firewall blocks remote WMI (DCOM, TCP 135 and the dynamic ports) to the SMS Provider | Check the VPN, then that the PC can open `\\SERVER\c$`. Open the WMI and DCOM ports from this PC to the SMS Provider. If PxeVice already had data, it shows [No connection](#no-connection-showing-what-was-read) and reads again when the network is back |
| The site code, the database or the PXE points are not found | PxeVice finds them from the SMS Provider, and the account cannot read them | Write them in Settings > Site: **SQL Server**, **Site database**, **PXE distribution points** |
| It connects, but as the wrong account, or "Access is denied" | The service account has a wrong password, or PxeVice runs on the site server, where it uses your own account | Settings > Service account > **Use it now** and type the password again. On the site server the service account is not used; run PxeVice from another PC. [Service account](../README.md#service-account) |
| The window is empty, and the status bar says what failed | The read failed after it connected, for example the site database | Read the line in the status bar and the banner. The activity log has every change but not reads; for a read, run `PxeVice.exe /list` in a console to see the same error |

## PXE boots and the PXE check

| What you see | Usual cause | Fix |
|---|---|---|
| "SMSPXE.log was not found on SERVER. Set where it is in Settings." | PxeVice looks in `SMS_DP$\sms\logs`, the site's Logs folder, the Configuration Manager install folder and `SMS_CCM\Logs`, and the account cannot read the share or the path is another | Settings > Site > **SMSPXE.log**: write the path, with `<server>` standing for each PXE distribution point, such as `\\<server>\D$\SMS\Logs\SMSPXE.log`. The account needs read access to it. [Settings > What you need](../README.md#settings) |
| The PXE boots tab is empty, and the status bar says nothing is wrong | No PXE boot in the period, or the PXE point you expect is not read | Raise **PXE boots from the last** (1 hour to 3 days). Settings > Site lists the PXE distribution points found; add one in **PXE distribution points**. SMSPXE.log is read up to 8 MB when PxeVice connects, so older boots may be gone |
| A machine PXE boots, but PxeVice shows nothing for it | The request never reached a PXE point, so SMSPXE.log has no line. PxeVice cannot see DHCP options, IP helpers or a firewall | Look at the network: DHCP options 66 and 67 or IP helpers, and the VLAN. A line appears in SMSPXE.log only when the request reaches the PXE point |
| **Not serviced** | The PXE point got the request, found no task sequence to offer, and wrote `no advertisements found` and `Not serviced`. The machine boots from its disk | Select the machine. **In short** says why and who can fix it: a required deployment that was already offered (**Reset** clears it), a leftover Unknown record, no task sequence deployed, a deployment only for clients, an expired deployment, or a boot image missing on the PXE point. [Why a machine does not PXE boot](../README.md#why-a-machine-does-not-pxe-boot) |
| The PXE check says *not known* | This account could not read that part, such as the PXE service of a server | Give the account the rights in Settings > What you need, or ask a ConfigMgr administrator. It is not shown as a problem |
| Several machines are listed for one SMBIOS GUID or MAC address | Firmware that reports one GUID on many machines, or a shared USB network adapter | PxeVice leaves them alone in a reset and says so on the reset page. [Shared network adapters](../README.md#shared-network-adapters) |

## Reset

| What you see | Usual cause | Fix |
|---|---|---|
| **Reset** is off, and says why | A policy (`ReadOnly`, `RequireTicket` without a ticket, `MaxMachinesPerReset` with too many machines, `DisableDeviceDeletion` when the reset deletes a device), no machine is selected, a reset is running, or there is no connection to the site | Read the reason. For a policy, ask the administrator who set it; Settings > Reset lists the ones that are set. For no connection, see the next section |
| "Restarting the PXE service needs administrator rights on SERVER ..." in the Activity tab, and a banner **Restart as administrator** | Windows only says "Cannot open WDSServer service on computer". The real reason is "Access is denied": the account is not a local administrator on the PXE point | When PxeVice runs on the PXE server, press **Restart as administrator**. For another server, use a service account that is a local administrator there. A service account only applies to other computers |
| The machine PXE boots again and is answered as the deleted device | The PXE point remembers a device for a while after it is deleted | Press **Restart PXE service** in the banner, or restart WDSServer or SccmPxe on that PXE point |
| A deleted device is still in the console | Deleting only marks a device decommissioned. The site database removes it later with Delete Aged Discovery Data | Nothing to do. PxeVice reads the site again after the deletion and says if the device is still listed |
| The reset stops with "the file could not be written" | PxeVice writes what it knows about a device to `%LOCALAPPDATA%\PxeVice\resets` before it deletes it, and cannot | Free the folder or its disk space. Nothing was deleted |

## No connection, showing what was read

| What you see | Usual cause | Fix |
|---|---|---|
| A line **No connection - showing what was read at 10:42** with **Retry** | PxeVice lost the site, its database or a PXE point after it had data (VPN down, network change, sleep, a server restarting). It keeps the last data on screen | Press **Retry**, or wait: PxeVice reads again by itself when the network is back, at most every 10 seconds. The time is that of the last good read |
| The line says "No connection to SERVER" and not "No connection" | Only that PXE point (or the site) is out; the rest still answer | Check that server. The other lists are still current |
| The line says "nothing has been read yet" | The network was lost before the first read finished | Fix the network and press **Retry**. The error banner with the **Settings** button shows the cause |
| **Reset** is off while the line shows | A reset needs the site, so it is off until a read works. It says "No connection to the site." | Press **Retry** first |
| The line does not go away | Retry does not reach the site, so the cause is not the network PxeVice noticed | Read the status bar. Check the site server and account as in [Connecting to the site](#connecting-to-the-site) |

## Updates

| What you see | Usual cause | Fix |
|---|---|---|
| After an update, PxeVice says "PxeVice X was installed, but this is still PxeVice Y" | The release X on GitHub holds the files of an older version (the MSI, the exe and `SHA256SUMS.txt` belong together, so the check finds nothing wrong), the installer was stopped, or this PxeVice is not the installed one | Open the release page from the question and check the files and their version. Look at `install.log` in the folder `PxeVice-update-<version>` under `%LOCALAPPDATA%\PxeVice\Updates`. Install the MSI by hand from the release page. A copy that runs from a folder is not the installed one |
| The update window stops at a step, with **Retry**, **Show the log** and **Release page** | The step that failed is the one that was running: the download (proxy, firewall to GitHub), the check (a file that does not match is deleted), closing PxeVice, or the installer | **Show the log** selects `install.log` in its folder. 1602 or 1223 means the Windows prompt for administrator rights was declined, 1618 means another install was running, 1603 is a failed install: read `install.log` |
| There is no **Install** button | Installing is **off** in Settings > Updates (the default), or an administrator set `DisableUpdateInstall` (or `DisableUpdateCheck`), or PxeVice runs as SYSTEM, in Windows PE, during Windows setup or in a task sequence, or the release has no `PxeVice.msi` or `PxeVice.exe` with a checksum | Settings > Updates says which in the version line. Turn on *Install updates from PxeVice* if it is allowed |
| "PxeVice X is being published. Its files are added a few minutes after the release; check again then." | GitHub Actions attaches `PxeVice.msi`, `PxeVice.exe` and `SHA256SUMS.txt` a few minutes after a release is published. A release without them is not offered | Wait and press **Check now**, or wait for the next check (every 6 hours). If it stays like this, the workflow on GitHub failed: see [docs/RELEASE.md](RELEASE.md) |
| The check says "GitHub could not be reached" | No internet, a proxy that needs a sign-in, or a firewall that blocks `api.github.com`, `github.com` or `*.githubusercontent.com` | Open `https://api.github.com/repos/Baldissera88/PxeVice/releases/latest` in a browser on the same PC. PxeVice uses the proxy settings of Windows. Or turn the check off with `DisableUpdateCheck` |
| Settings says "Your organization has turned this off with the policy value DisableUpdateCheck" | A policy fixes the setting | Ask the administrator, or install the new version by hand |
| The update waits | A reset is running | It starts when the reset is done |
| SmartScreen warns, or WDAC, AppLocker or Smart App Control blocks PxeVice | The files are not code signed | Allow it by hash (`SHA256SUMS.txt`), or sign it with your own certificate. [SECURITY.md](../SECURITY.md#checking-a-download) |

## Watch and notifications

| What you see | Usual cause | Fix |
|---|---|---|
| No Windows notification for a PXE boot that was not serviced | Notifications come from the icon in the notification area, which is there only while the Watch window is open, or while PxeVice watches with **Keep watching from the tray**. Or **Tell me about PXE boots that were not serviced** is off, the first read counts as the starting point (older boots do not notify), or Windows has Focus Assist or Do not disturb on | Open the Watch window (Ctrl+Shift+W), check the toggles in Settings > Watch and PXE boots, and the notification settings of Windows |
| One notification says "and 3 more" | At most one notification comes every 10 seconds, and the rest are counted | Open the Watch window or the PXE boots list for each one |
| Closing the Watch window stops watching | **Keep watching from the tray** is off | Turn it on in Settings > Watch and PXE boots. Without it, closing the window stops Watch |
| The Watch window is off screen | A monitor was removed | Delete the value `WatchWindowBounds` under `HKCU\Software\PxeVice`, and open the Watch window again |

## Settings, layout and usage data

| What you see | Usual cause | Fix |
|---|---|---|
| A setting is faded and says "Locked: your organization has set it to ... with the policy ..." | A policy fixes it | Ask the administrator, or change the policy. [Deploy](../README.md#deploy-with-intune-or-configmgr) |
| There is no **Try the new UI** button, and Appearance does not change the layout | The policy `Layout` fixes it, and `--layout` is ignored | Change or remove the policy |
| PxeVice opens in the new layout on one PC and in the classic one on another | The layout is a setting of each Windows user | Settings > Appearance > Layout, or set the policy `Layout`. `--layout classic` is for one run |
| The sidebar is folded to icons | The window is narrower than 1000 pixels, or you folded it | Ctrl+B, or make the window wider |
| An import of a settings file says it skipped a setting | The setting is locked by a policy, or is not one that a file may hold (the service account, passwords, saved sites and usage data never are) | Read the list in the import. Set those by hand |
| An import says it "changes the site PxeVice connects to" | The file holds another site server or database | Check the names in the preview before you accept |
| PxeVice never asks about usage data | It asks once. It does not ask with the policy `DisableUsageData`, as SYSTEM, in Windows PE, during Windows setup or in a task sequence, from the demo or on the command line | Settings > Data and privacy > **Usage data**. [docs/PRIVACY.md](PRIVACY.md) |
| Excel shows `'=...` in a cell | A cell started with `=`, `+`, `-` or `@`, and PxeVice put an apostrophe in front of it so Excel does not run it as a formula | Nothing to do. It is on purpose |

## Where to look

- **The activity log**: `%LOCALAPPDATA%\PxeVice\PxeVice.log`, in the CMTrace format. **Open the activity log in LogVice** on the Activity tab, or the sidebar in the new layout, opens it.
- **The file before a deletion**: `%LOCALAPPDATA%\PxeVice\resets`.
- **The update log**: `install.log` in `%LOCALAPPDATA%\PxeVice\Updates\PxeVice-update-<version>`.
- **SMSPXE.log** itself, on the PXE distribution point: **SMSPXE.log** opens it in LogVice.
- **Help > Report a problem** fills in a GitHub issue with what is needed and nothing that names a site. [docs/PRIVACY.md](PRIVACY.md) says what it adds.

More: [README](../README.md), [SECURITY.md](../SECURITY.md) and [docs/TESTING.md](TESTING.md).
