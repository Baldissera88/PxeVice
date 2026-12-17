# Roadmap

What is planned for the next versions of PxeVice.

Released in 3.0.0: an optional new layout, a command palette, one update window with What's new, a Watch window with notifications, a lost connection that keeps what was read, machines as CSV, settings that show what changed and what is locked, keyboard and screen reader support, the policies `Layout` and `DisableUsageData`, and anonymous usage data that is off until you turn it on. Released in 2.0.0: Overview, Back and Forward, Settings by subject, PXE health, tickets, a file before a device is deleted, policies for administrators, boot keys for the user, and releases built by GitHub Actions. Released in 0.5.0 to 0.8.0: the themes and Help of TrackVice, plain-words diagnosis, high risk device deletion and updates. Released in 0.3.x: PXE boots from SMSPXE.log, the PXE check, Watch, saved sites, reports and the service account. See CHANGELOG.md.

Wishes are welcome: [Discussions](https://github.com/Baldissera88/PxeVice/discussions) or an issue on GitHub.

The first four change a production site or need a certificate, so they wait for a lab to test them on.

## 1. Version and update status on the start page

The start page shows which version is installed and whether it is the newest one, in the same place and with the same words in every Vice app: LogVice, TrackVice, PolicyVice, PxeVice, NotifyVice and PackVice.

- **A version card on the start page** (Home, and the Overview in the classic layout): the installed version, whether it is the MSI or the exe, and the update state in one line: *Checking for updates*, *Up to date, checked at 08:41*, *3.1.0 is available* with **Install** and **What's new**, *Could not check* (offline, with **Retry**), or *Update check turned off* (in Settings or by policy).
- **The check starts the moment the app opens**, not after a delay, and the card shows the answer as soon as it comes. While the app is open it still checks every 6 hours. It sends nothing but the request for the latest release.
- **Check now** on the card.
- **One shared card**: the same code and texts in every app, so a fix in one reaches the others.
- It respects `DisableUpdateCheck` and `DisableUpdateInstall`, and stays quiet on the command line, in screenshot and demo runs, as SYSTEM, in Windows PE and during setup, as the update check does today.

## 2. Add a machine to a collection

When the PXE check says that no task sequence is deployed to the machine, the fix is often to put it in a collection that has one.

- From that finding, **Add to collection**: choose a collection that has a task sequence deployed, see what it will add, and add the machine as a direct member. It asks first, shows the change and is in the activity log.
- Only collections the account can change are offered, and only direct membership is used.

## 3. Reset from a list

A lab of 30 PCs that is re-imaged every term: paste the names or MAC addresses, check what PxeVice found for each, and reset them in one go, within the limit of `MaxMachinesPerReset`.

## 4. Signed exe and MSI, and a signature check for updates

Today SmartScreen says "Unknown publisher" on a downloaded PxeVice.msi, and AppLocker or WDAC need your own certificate.

- Sign PxeVice.exe and PxeVice.msi in the GitHub workflow, with a timestamp.
- The updater checks the signature of a downloaded file as well as its checksum and the build attestation.

## 5. Restore flags from the file

The file written before a deletion holds the `LastPXEAdvertisement` rows. Offer to put them back. Device records cannot be made again, so the file stays a record for those.

## 6. Waiting window and active clients

- After a reset, say how long PxeVice waits for the next PXE boot, and when to give up.
- Warn when a deleted device still has an active client, since it registers again.

## 7. The same page in every Vice app

Move the Overview, Settings and Help code that PxeVice and TrackVice share into one place, so a fix in one reaches the others.
