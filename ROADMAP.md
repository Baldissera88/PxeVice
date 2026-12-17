# Roadmap

What is planned for the next versions of PxeVice.

Released in 3.0.0: an optional new layout, a command palette, one update window with What's new, a Watch window with notifications, a lost connection that keeps what was read, machines as CSV, settings that show what changed and what is locked, keyboard and screen reader support, the policies `Layout` and `DisableUsageData`, and anonymous usage data that is off until you turn it on. Released in 2.0.0: Overview, Back and Forward, Settings by subject, PXE health, tickets, a file before a device is deleted, policies for administrators, boot keys for the user, and releases built by GitHub Actions. Released in 0.5.0 to 0.8.0: the themes and Help of TrackVice, plain-words diagnosis, high risk device deletion and updates. Released in 0.3.x: PXE boots from SMSPXE.log, the PXE check, Watch, saved sites, reports and the service account. See CHANGELOG.md.

Wishes are welcome: [Discussions](https://github.com/Baldissera88/PxeVice/discussions) or an issue on GitHub.

The first four change a production site or need a certificate, so they wait for a lab to test them on.

## In the next release: version and updates on the Start page

The same in every Vice tool: LogVice, TrackVice, PolicyVice, PxeVice, NotifyVice and PackVice.

- **The installed version on the Start page.** A small card on the Start page, in both layouts, shows the version that is installed and its build date, for example "Installed: 3.1.0, 16 December 2026".
- **A check when PxeVice opens.** PxeVice asks GitHub for the latest release as soon as it opens, and the card shows the answer: "Checking for updates…", "Up to date", "3.2.0 is ready" with **Update** and **What's new**, "GitHub could not be reached" with **Check again**, or "The update check is turned off by your organization".
- **The same rules as today.** Only published releases, no pre-releases. The setting and the policy `DisableUpdateCheck` still turn the check off, and the check every 6 hours while PxeVice is open stays. Nothing about you or the PC is sent.
- **One shared part.** The card is made once and used in all the Vice tools, so it looks and works the same everywhere.

## Next release: version on the start page, and a check for updates at every start

The same in every Vice app (TrackVice, LogVice, PolicyVice, PxeVice, NotifyVice, DiagVice, and PackVice and PatchVice when they ship):

- **The start page shows the version.** At the top of the start page (Overview or Home), beside the app's name: the installed version, and the update state in plain words: "Up to date", "Checking for updates…", "PxeVice X.Y.Z is out" with **Install**, or "Could not check: no connection" with **Try again**. The same place, words and look in every app.
- **A check at every start.** Each time the app opens it asks GitHub for the latest release in the background, a few seconds after the window is shown, without slowing the start. No skip because an earlier check was recent; while it stays open it checks again every 6 hours, as today.
- **Install looks again on click**, so a release whose files were attached after it was published still installs (as TrackVice 3.0.2 does).
- **Policy and settings stay in charge.** The existing "Check for updates" setting and its ADMX policy turn the check off; then the start page shows the version and "Updates are managed by your organization".
- **One shared piece of code** for the check, the words and the start-page line, so a fix in one app reaches the others.

## 1. Add a machine to a collection

When the PXE check says that no task sequence is deployed to the machine, the fix is often to put it in a collection that has one.

- From that finding, **Add to collection**: choose a collection that has a task sequence deployed, see what it will add, and add the machine as a direct member. It asks first, shows the change and is in the activity log.
- Only collections the account can change are offered, and only direct membership is used.

## 2. Reset from a list

A lab of 30 PCs that is re-imaged every term: paste the names or MAC addresses, check what PxeVice found for each, and reset them in one go, within the limit of `MaxMachinesPerReset`.

## 3. Signed exe and MSI, and a signature check for updates

Today SmartScreen says "Unknown publisher" on a downloaded PxeVice.msi, and AppLocker or WDAC need your own certificate.

- Sign PxeVice.exe and PxeVice.msi in the GitHub workflow, with a timestamp.
- The updater checks the signature of a downloaded file as well as its checksum and the build attestation.

## 4. Restore flags from the file

The file written before a deletion holds the `LastPXEAdvertisement` rows. Offer to put them back. Device records cannot be made again, so the file stays a record for those.

## 5. Waiting window and active clients

- After a reset, say how long PxeVice waits for the next PXE boot, and when to give up.
- Warn when a deleted device still has an active client, since it registers again.

## 6. The same page in every Vice app

Move the Overview, Settings and Help code that PxeVice and TrackVice share into one place, so a fix in one reaches the others.
