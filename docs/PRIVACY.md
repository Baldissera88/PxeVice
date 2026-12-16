# Privacy and data

What PxeVice reads, keeps and sends, where, for how long, and how to delete it or turn parts off. Written for administrators and consultants who have to answer for it, for example in a record of processing under the GDPR.

PxeVice has no server of its own. The one thing it can send to its author is anonymous usage data, and only after you turn it on (see [Anonymous usage data](#anonymous-usage-data)). Everything else stays on the PC where PxeVice runs, and on the site and the PXE distribution points you point it at. [SECURITY.md](../SECURITY.md) has the trust model.

## In short

| | |
|---|---|
| Why | To find out why a machine does not PXE boot in Configuration Manager, and to clear what the site keeps after a PXE boot. |
| Whose data | The machines that PXE boot (computer name, MAC address, SMBIOS GUID, resource ID, collections and deployments), and the people who use PxeVice (Windows account name, service account name, ticket text). |
| Where | In the site (its database, the SMS Provider and SMSPXE.log), which PxeVice only reads and changes in a reset; and on the PC where PxeVice runs, see [On the PC](#on-the-pc). |
| Sent to anyone | Only a request to GitHub for the latest release, and, if you turn it on, anonymous usage data. Never a machine, a name or a log line. |
| Delete | [Everything on a PC](#everything-on-a-pc). |

## What PxeVice reads

PxeVice reads from the site with the rights of the account it connects with:

- **The SMS Provider** (WMI): devices (name, resource ID, SMBIOS GUID, MAC addresses), collections and their members, deployments, task sequences, boot images, content status and the PXE distribution points.
- **The site database** (`SELECT`): `v_R_System`, `v_Advertisement`, `v_Package` and `LastPXEAdvertisement`, the table that holds the PXE flags.
- **SMSPXE.log** on the PXE distribution points: the time of a PXE boot, the MAC address, the SMBIOS GUID, the architecture, the answer and the log lines behind it.
- **The state of the PXE service** and of the PXE point, for the PXE health.

None of it is sent anywhere by PxeVice. It is shown on screen, kept in memory while PxeVice runs, and written to a file only in the cases below.

## On the PC

| What | Where | Holds | Deleted |
|---|---|---|---|
| Settings | `HKCU\Software\PxeVice` | Theme, layout, the site fields, the PXE points, the Watch settings, the saved sites, the position of the window and of the Watch window, the usage data choice with the install ID, and, while usage data is on, the counts of the day, the day and the days that wait to be sent (`UsageDay`, `UsageCounts`, `UsagePending`, `UsagePendingCrash`), and the eight machines opened last (for the Overview and the palette) | **Reset** in Settings for the settings; delete the key for everything |
| Service account | `HKCU\Software\PxeVice` | The account name. The password only when you choose to remember it, encrypted with DPAPI for your Windows user | **Forget the password** |
| Activity log | `%LOCALAPPDATA%\PxeVice\PxeVice.log` | Every change a reset makes and every next PXE boot after it, in the CMTrace format: time, the Windows account (and the service account), the machine, the change and the ticket | Delete the file. It is not rotated |
| Files before a deletion | `%LOCALAPPDATA%\PxeVice\resets` | What PxeVice knew about a machine before a device was deleted: device records, MAC addresses, SMBIOS GUID, PXE flags and the list of changes | Delete the files |
| Updates | `%LOCALAPPDATA%\PxeVice\Updates` | The downloaded MSI or exe and `install.log` of an update | Delete the folder |
| Reports and exports | Where you save them | The HTML report, **Copy for the ticket**, and the CSV files hold machine names, MAC addresses and SMBIOS GUIDs of the machines you choose | They are yours: handle them as the ticket they go into |

A demo or screenshot run writes none of this: its settings stay in memory, it writes no activity log, and the files before a reset go to the temporary folder. The Watch window keeps its newest PXE boots in memory only. PxeVice has no service and no scheduled task, and keeps nothing when it is closed other than the above.

### Help pages and reports of a problem

**Report a problem**, **Suggest a feature** and **Tell the author you use PxeVice** open a GitHub issue, a GitHub discussion or an e-mail, filled in with what is on the page. You read it and send it: PxeVice sends nothing by itself. What it adds is the version, Windows, what was open and the last errors, with the names of the site, servers, machines and the user, MAC addresses, IDs and links replaced by `<name>`, `<mac>`, `<id>` and `<link>`.

## The update check

8 seconds after PxeVice opens, and then every 6 hours, PxeVice asks GitHub for the latest release of `Baldissera88/PxeVice`. It is one request, like a browser would make, so GitHub sees the address of the PC and the version of PxeVice in the request. PxeVice sends no name, no site and no identifier. It does not ask as SYSTEM, in Windows PE, during Windows setup or the Enrollment Status Page, or while a task sequence runs, and `PxeVice.exe /checkupdate` follows the same rules. The demo does not ask at all.

Turn it off in Settings > Updates, or for everyone with the policy `DisableUpdateCheck = 1` under `HKLM\SOFTWARE\Policies\PxeVice`. Installing is off until a user turns it on, and `DisableUpdateInstall = 1` turns it off for everyone.

## Anonymous usage data

Off until you turn it on. PxeVice asks once, with a bar under the header: **Turn on**, **No thanks** or **What is sent**. You can change the answer at any time under **Settings > Data and privacy**.

- **What is sent**, once a day for each finished day PxeVice was used: the PxeVice version, the Windows build and version, the .NET release, the theme and the layout, the language of Windows, MSI or exe, which features were used and how often (for example reset, check, report, export as CSV, health, Watch, the Watch window, the command palette, Settings, an imported settings file, Open in LogVice, Copy for the user, a ticket, an update that was installed, a retry after a lost connection), how many PXE points and saved sites there are as a range (such as 2-5), whether a service account is used, and, after a crash, the type of the error and the names of the PxeVice functions it went through, not its message. It is sent 20 seconds after PxeVice starts, for each earlier day that was not sent yet, and a crash at the next start. Today is never sent, and a day that could not be sent is kept for at most 7 days.
- **What is never sent:** the name of a machine, a user, a site, a server or an account, a MAC address, an SMBIOS GUID, a site code, a ticket, an address, a path or a line of a log. A message can only hold names from a fixed list, and every value is cut down to letters, digits and a few signs before it is sent.
- **The install ID** is a random number made when you turn usage data on. It is not made from anything on the PC and is deleted when you turn usage data off. Turning it on again makes a new one.
- **Where it goes:** Azure Application Insights of the author, in Europe (North Europe), over HTTPS. Every message sets the address of the PC to `0.0.0.0`, so the service does not keep it. Data is kept for 90 days.
- **Only the PxeVice window** sends. The command line never counts and never sends, and nothing is sent from the demo, from a screenshot run, as SYSTEM, in Windows PE, during Windows setup or the Enrollment Status Page, or while a task sequence runs.
- **See it yourself:** Settings > Data and privacy > **What is sent**, or Help > What is sent (usage data), shows the next message exactly as it is sent.
- **Turn it off for an organization** with the policy **Turn off usage data** (`policy/PxeVice.admx`), which is the DWORD `DisableUsageData = 1` under `HKLM\SOFTWARE\Policies\PxeVice`. PxeVice then counts nothing, sends nothing, does not ask, and the user cannot turn it on. Settings says that your organization has turned it off.
- **Delete what was kept:** turning usage data off deletes the install ID and the counts on the PC. Data that was already sent holds no name, so it cannot be tied to a person or a PC, and it ages out of the service.

## Everything on a PC

To remove what PxeVice keeps on a PC, close PxeVice, uninstall it (or delete `PxeVice.exe`) and delete:

```powershell
Remove-Item -Recurse -Force "$env:LOCALAPPDATA\PxeVice"
Remove-Item -Recurse -Force 'HKCU:\Software\PxeVice'
```

The first removes the activity log, the files before a deletion and the updates. The second removes the settings, the saved sites, the service account and its password and the usage data choice. What a reset changed in the site is not undone by this.

## Who can read what

- **The activity log and the files before a deletion** can be read by whoever can read the folder of the user who runs PxeVice, which is normally that user and the administrators of the PC. Put the activity log where your records require it by collecting it as you collect other logs.
- **The settings and the password of a service account** are in the user's own registry key. The password is encrypted with DPAPI for that Windows user, so another user on the PC cannot read it, but whoever runs code as that user can use it.
- **The site** is read with the account PxeVice connects with. What that account may read is set in Configuration Manager and in SQL Server, see [Requirements](../README.md#requirements).

## Questions

Write to dbal.itx@gmail.com. Please do not send machine names, MAC addresses or log lines in the first mail.
