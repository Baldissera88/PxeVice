# Security

## Supported versions

Security fixes go into a new release of the newest version. Older versions do not get fixes of their own.

| Version | Fixes |
|---|---|
| The newest release | Yes |
| Older releases | No: update PxeVice |

PxeVice updates itself from Settings > Updates or the banner, when you turn on installing. Administrators can turn the check or the install off for everyone with a policy, see [Deploy](README.md#deploy-with-intune-or-configmgr).

## Reporting a vulnerability

Please do not open a public issue, discussion or pull request for a vulnerability.

- Report it privately on GitHub: [Report a vulnerability](https://github.com/Baldissera88/PxeVice/security/advisories/new) (the repository's Security tab, private vulnerability reporting).
- Or send an e-mail to dbal.itx@gmail.com.

Say what is affected, the version, and how to reproduce it. Leave out real site codes, server names, machine names, MAC addresses and account names; made-up ones such as CONTOSO and PC-0417 are enough. When it is fixed, the release notes say so.

## What PxeVice does to a site

- **Reading changes nothing.** The Overview, the lists, the PXE check, Watch, reports and exports only read. PxeVice reads the SMS Provider over WMI, the site database with `SELECT`, and SMSPXE.log on the PXE distribution points.
- **A reset changes the site only after you confirm the list of changes.** It clears PXE flags with Clear Required PXE Deployments, deletes device records and rows in `LastPXEAdvertisement`, and restarts the PXE service when you choose it. Each change is written to the activity log in `%LOCALAPPDATA%\PxeVice` with the Windows account that made it, the service account if one was used, and the ticket.
- **Deleting a device is the one change that cannot be undone.** It is off by default, marked high risk, asks twice, and PxeVice writes what it knew about the device to `%LOCALAPPDATA%\PxeVice\resets` first. If that file cannot be written, nothing is deleted. Devices that share an SMBIOS GUID or MAC address with others are left alone, and more than 25 rows for one machine are never deleted.
- **Policies limit it.** `ReadOnly`, `DisableDeviceDeletion`, `RequireTicket` and `MaxMachinesPerReset` under `HKLM\SOFTWARE\Policies\PxeVice` are enforced in the window and on the command line. A setting that a policy fixes, such as `Layout`, cannot be changed in Settings, and an import of a settings file skips it.
- **PxeVice has no agent and no service.** It runs only when someone starts it, as that person, and it installs nothing on a site or on a PXE point.

## Rights

PxeVice uses the rights of the account it connects with, and no more. What each part needs is in [Requirements](README.md#requirements) and in Settings > What you need. Give a [service account](README.md#service-account) only those rights: someone who can start PxeVice with the account can do everything the account can do.

- The password of a service account is kept only when the user chooses to, encrypted with DPAPI for that Windows user in `HKCU\Software\PxeVice`. **Forget the password** removes it. The account is used only over the network, like `runas /netonly`.
- The settings file (Settings > Data and privacy) never holds the service account, a password, saved sites or usage data, and an import skips settings that a policy fixes.
- PxeVice does not run as administrator by itself. It asks, with the Windows prompt, only when you choose **Restart as administrator** or install an update with the MSI.

## The trust model

What PxeVice keeps and sends is in [docs/PRIVACY.md](docs/PRIVACY.md).

- **Your PC is trusted.** Whoever runs code as you on the PC where PxeVice runs has the same rights over the site as you have through PxeVice. Keep that PC as you would keep an administrator's PC.
- **What is read is data.** SMSPXE.log, the site database, WMI and the release notes from GitHub are read as text and are never run. Names and texts are cleaned and cut before they are shown. A line of a log that PxeVice does not recognise is left out.
- **CSV and HTML are made safe.** A CSV cell that starts with `=`, `+`, `-` or `@` gets a leading apostrophe, so a spreadsheet does not run it as a formula. The HTML report holds no script.
- **The network is not trusted.** PxeVice talks to the SMS Provider, the site database and the PXE points you name, to GitHub, and, only if you turn it on, to Azure Application Insights for usage data. Everything that leaves PxeVice for the internet goes over HTTPS.
- **Updates are checked.** PxeVice downloads only from GitHub's own hosts (`github.com`, `api.github.com` and `*.githubusercontent.com`), over HTTPS on the default port, follows at most 5 redirects by hand and checks each one against the same list. It never takes a file or a link from another repository, and does not offer pre-releases, drafts or a release whose files are not attached yet. The download is limited in size.
- **The checksum is checked twice.** The MSI or exe is compared with the SHA-256 in `SHA256SUMS.txt` of the same release, or with the SHA-256 that GitHub gives for the file, after the download and again, with the file locked so it cannot be swapped, just before it runs. A file that does not match is deleted, by either check.
- **Updates do not run everywhere.** PxeVice does not check, install or send usage data as SYSTEM, in Windows PE, during Windows setup or the Enrollment Status Page, or while a task sequence runs. The window, `/checkupdate` and the demo all go through the same gate; the demo never asks GitHub and never installs.
- **The update helper ends nothing.** It installs only from `msi:<sha-256>` or `exe:<sha-256>` and refuses arguments without the hash. It asks other PxeVice windows to close and waits, and stops with a message when one runs a reset. It never kills a process.
- **GitHub is trusted for PxeVice's own updates.** `SHA256SUMS.txt` comes from the same release as the files, so it shows that a download is complete and unchanged on the way, not who made the release. Releases are built by GitHub Actions from this repository with a signed build attestation, see below.

What remains open, by design: someone who controls the GitHub release can hold back a newer release, or publish a file with a matching `SHA256SUMS.txt`; the exe and MSI are not code signed (see the [Roadmap](ROADMAP.md)), so SmartScreen warns and AppLocker or WDAC need your own certificate; SMSPXE.log is not documented by Microsoft, so PxeVice reads only the lines it knows; and direct changes to the site database are not supported by Microsoft, so PxeVice uses the supported method first and only deletes the rows of the machines you selected that it left.

## Checking a download

Each release has `SHA256SUMS.txt`, with one `<hash>  <file>` line for `PxeVice.exe` and `PxeVice.msi`. Download it from the [release page](https://github.com/Baldissera88/PxeVice/releases/latest) with the file, then compare.

In PowerShell:

```powershell
$want = (Select-String -Path .\SHA256SUMS.txt -Pattern '  PxeVice\.msi$').Line.Split(' ')[0]
$have = (Get-FileHash -Path .\PxeVice.msi -Algorithm SHA256).Hash
if ($have -eq $want) { 'OK' } else { 'The hash does not match. Do not run this file.' }
```

On Linux or macOS, in the folder with the downloads:

```sh
sha256sum --check --ignore-missing SHA256SUMS.txt
```

Every release is built by [GitHub Actions](.github/workflows/build.yml) from the source in this repository, with a build attestation. To check that a file is what GitHub built from this repository:

```powershell
gh attestation verify .\PxeVice.msi -R Baldissera88/PxeVice
```

The hashes are also in the release notes, under **Verify this download**. The files are not code signed, so the file properties show no publisher and SmartScreen warns on the first start.
