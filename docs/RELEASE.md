# Releasing PxeVice

How a release is made. The author builds and tests on the PC, then publishes a GitHub release with only the release notes. Everything else is done by the [Build workflow](../.github/workflows/build.yml) on GitHub. Nothing is signed: the exe and the MSI are unsigned, and the build is attested instead.

## What you need

- Git and the [GitHub CLI](https://cli.github.com/) (`gh auth login` once), or the GitHub web page for the release.
- To check a build before you push: Mono and msitools for `build.sh`, `package.sh` and `tests/run.sh`, or Windows with .NET Framework 4.5 or later for `build.ps1`. For the picture check of `release-check.sh`: `tesseract` and ImageMagick (`convert`).
- Only to send a release to winget: a repository secret `WINGET_TOKEN`, a classic GitHub token with the `public_repo` scope. Without it the job says so and the manifests are only kept as an artifact.

## Steps

1. **Write the changelog first, or after the bump.** The section for the new version in `CHANGELOG.md` is the release notes. It starts with `## PxeVice <version>`, a date line such as `15 December 2026.`, and a table with the product code (the text `{PRODUCT-CODE}` until the bump writes the real one), the upgrade code and the files. Then one short sentence on the release, and `###` parts: New, Changed and Fixed. Write the highlights in the **At a glance** table at the top too. PxeVice shows the section in What's new and in its update window, so write it for the people who use PxeVice.

2. **Bump the version.** On a clean `main`:

   ```sh
   ./bump.sh 3.1.0
   ```

   or `.\bump.ps1 3.1.0` on Windows. It writes the version to `PxeVice.wxs` with a new product code (the upgrade code stays, so the MSI upgrades the old version) and to `src/AssemblyInfo.cs`. In `README.md` it sets the version badge, the uninstall command and the detection product code. In `CHANGELOG.md` it writes the new product code over `{PRODUCT-CODE}`; when the section for the version is not there yet, `bump.sh` adds it with the table, and a row to At a glance. It refuses a version that is not higher than the current one.

3. **Build.** `./build.sh` must print `EXE_OK`, or `.\build.ps1` on Windows. `./package.sh` builds the exe and the MSI and must print `PACKAGE_OK`. `./sums.sh` writes `SHA256SUMS.txt` next to them, to check the build there.

4. **Test and check.** `./tests/run.sh` must end with `0 failed`. Then run `./release-check.sh`, which stops at the first problem, before it builds and runs the tests again:

   - the version differs between `src/AssemblyInfo.cs` and `PxeVice.wxs`;
   - the top section of `CHANGELOG.md` is not for this version, has no date line or no items, or does not have the product code of `PxeVice.wxs`; `{PRODUCT-CODE}` is still in `CHANGELOG.md` or `README.md`; or the README has another product code, uninstall command, detection version or badge;
   - a picture in `docs/images/` holds a Linux path (`/tmp/`, `/root/`, `/home/`): in its bytes always, and in its text when `tesseract` and ImageMagick are installed (each picture is enlarged three times first; `PV_NO_OCR=1` skips this);
   - a tracked file has one of the words that must not be in the repository: names of writing tools and their makers, and a few words that mark text as machine written. The list is in `release-check.sh`, encoded.

   `./release-check.sh --no-tests` runs only the checks. Go through [TESTING.md](TESTING.md) on a site and on Windows for the parts that changed, and the checklist below. Then commit and push:

   ```sh
   git commit -am "PxeVice 3.1.0"
   git push
   ```

   The workflow runs on the push, builds and tests, and keeps `PxeVice.exe`, `PxeVice.msi` and `SHA256SUMS.txt` as an artifact of the run. Check that it is green before you publish.

5. **Sync the winget fork** (when `WINGET_TOKEN` is set). Before you publish, open your fork of [microsoft/winget-pkgs](https://github.com/microsoft/winget-pkgs) on GitHub and select **Sync fork**. The pull request that `wingetcreate` opens starts from the fork, so an old fork gives a pull request with conflicts or old files.

6. **Publish the GitHub release.** On GitHub, create a release with the tag `v<version>`, for example `v3.1.0`, on the pushed commit, with the title `PxeVice 3.1.0`. In the description put only the release notes: the New, Changed and Fixed parts of the changelog section, without its title, date and table. Do not attach files, and do not write a *Verify this download* block or a *Deployment* table. Do not mark a normal release as a pre-release: PxeVice asks GitHub for the latest release, which leaves pre-releases out, and the winget pull request is skipped for them.

   When the release is published, the workflow:

   1. Builds `PxeVice.exe` and `PxeVice.msi` with `package.sh`, and runs the tests.
   2. Reads the version and product code from the MSI. It stops when the tag and the version in `PxeVice.wxs` differ.
   3. Writes `SHA256SUMS.txt` for the exe and the MSI with `./sums.sh`.
   4. Signs a build provenance attestation for both files, so `gh attestation verify` can show that GitHub built them from this repository.
   5. Uploads `PxeVice.exe`, `PxeVice.msi` and `SHA256SUMS.txt` to the release.
   6. Rewrites the release description: a **Verify this download** block first, with the checksums, the commands `Get-FileHash` and `gh attestation verify`, and the commit; then **What's new** with your notes; then a **Deployment** table with the product code and the install and uninstall commands. PxeVice reads the *What's new* part for its update window, so keep those headings as they are.
   7. Writes the winget manifests with `winget/manifests.sh` and keeps them as the `winget-<version>` artifact.
   8. For a release that is not a pre-release, a second job submits the manifests to [microsoft/winget-pkgs](https://github.com/microsoft/winget-pkgs) with `wingetcreate` when `WINGET_TOKEN` is set.

   A few minutes pass between publishing and the files being attached. In that time PxeVice does not offer the release, and says that it is being published. If it stays like that, the workflow failed.

7. **Check the release.** Open the release page and read the description. Download the files and compare them:

   ```powershell
   Get-FileHash .\PxeVice.msi -Algorithm SHA256     # compare with SHA256SUMS.txt
   gh attestation verify .\PxeVice.msi -R Baldissera88/PxeVice
   ```

   If a winget pull request was made, look at it and answer the questions of its checks. If the workflow failed, fix the cause, push, and run the workflow again from the **Actions** page. A release that has no `SHA256SUMS.txt` is offered to users only through GitHub's own checksums, and not at all until the files are attached.

   The first release with a new update window is installed from the old one. After 3.0.0, check the update from the version before with Settings > Updates > Check now and Install: the 2.0 window shows for the update to 3.0.0 and the new one from the next update.

## winget

`winget/manifests.sh <version> PxeVice.msi <notes file> <output folder>` writes the version, installer and en-US locale manifests (schema 1.12.0) for `DanielBaldissera.PxeVice`, with the MSI's SHA-256, its product code and upgrade code, the release date and the notes. The licence field is `Vice Tools License (free to use)` and must say what `LICENSE` says. The workflow runs it, and you can run it yourself (needs `msitools`):

```sh
./winget/manifests.sh 3.0.0 PxeVice.msi release-notes.md out/winget
```

Install from the manifest on a test device before a pull request is merged: `winget settings --enable LocalManifestFiles`, then `winget install --manifest <folder>`.

## Screenshots

The pictures in `README.md`, `CHANGELOG.md` and `docs/` come from the app itself, in the demo, with made-up machines and servers. Take them again when the look of PxeVice changes, and for every major version, so the version in them is right. Each picture is one command; `--layout new` shows the new layout. Copy `PxeVice.exe` to a short path first, so a path that is missed is easy to see:

```sh
mkdir -p /tmp/pvs && cp PxeVice.exe /tmp/pvs/PxeVice.exe
xvfb-run -a -s "-screen 0 1600x1000x24" mono /tmp/pvs/PxeVice.exe --demo --theme vice --size 1320x860 --shot docs/images/pxevice-overview.png
xvfb-run -a -s "-screen 0 1600x1000x24" mono /tmp/pvs/PxeVice.exe --demo --layout new --page overview --theme vice --size 1320x860 --shot docs/images/pxevice-new-overview.png
xvfb-run -a -s "-screen 0 1600x1000x24" mono /tmp/pvs/PxeVice.exe --demo --layout new --page machines --select PC-ACC-017 --theme vice --size 1320x860 --shot docs/images/pxevice-new-machines.png
xvfb-run -a -s "-screen 0 1600x1000x24" mono /tmp/pvs/PxeVice.exe --demo --layout new --page health --theme vice --size 1320x860 --shot docs/images/pxevice-new-health.png
xvfb-run -a -s "-screen 0 1600x1000x24" mono /tmp/pvs/PxeVice.exe --demo --layout new --page settings --select appearance --theme vice --size 1320x860 --shot docs/images/pxevice-new-settings.png
xvfb-run -a -s "-screen 0 1600x1000x24" mono /tmp/pvs/PxeVice.exe --demo --layout new --fold --page overview --theme vice --size 900x700 --shot docs/images/pxevice-fold.png
xvfb-run -a -s "-screen 0 1600x1000x24" mono /tmp/pvs/PxeVice.exe --demo --tab 0 --update available --theme vice --size 1240x820 --shot /tmp/pvs/card-full.png
convert /tmp/pvs/card-full.png -crop 1090x70+14+194 +repage docs/images/pxevice-version-card.png
xvfb-run -a -s "-screen 0 1600x1000x24" mono /tmp/pvs/PxeVice.exe --demo --page palette --theme vice --shot docs/images/pxevice-palette.png
xvfb-run -a -s "-screen 0 1600x1000x24" mono /tmp/pvs/PxeVice.exe --demo --page update --select downloading --theme vice --shot docs/images/pxevice-update.png
xvfb-run -a -s "-screen 0 1600x1000x24" mono /tmp/pvs/PxeVice.exe --demo --page whatsnew --theme vice --shot docs/images/pxevice-whatsnew.png
xvfb-run -a -s "-screen 0 1600x1000x24" mono /tmp/pvs/PxeVice.exe --demo --page watch --theme vice --shot docs/images/pxevice-watch.png
xvfb-run -a -s "-screen 0 1600x1000x24" mono /tmp/pvs/PxeVice.exe --demo --offline --theme vice --size 1320x860 --shot docs/images/pxevice-offline.png
```

`--page` is one of `overview`, `machines`, `boots`, `flags`, `activity`, `health`, `settings`, `palette`, `update`, `updatenotes`, `whatsnew`, `watch`, `usage`, `usage-ask`, `shortcuts`, `commandline`, `about`, `reset`, `help`, `help-problem`, `help-feature` or `help-author`. `--select` is a machine, a settings subject, an update step (`closing`, `downloading`, `checking`, `installing`, `starting`, `failed`, `failed-exe`). `--update` sets the version card on the Overview in a picture, in both layouts: `uptodate` (the default, "Up to date, checked at 08:41"), `available`, `noinstall` (available, installs managed by the organization), `checking`, `failed`, `off` or `managed`. A picture never asks GitHub. The card is the same in `--tab 0` and in `--layout new --page overview`; the card picture is the top of the first command, cropped. `--theme` is `vice`, `light`, `dark`, `terminal`, `amber`, `synthwave` or `system`. A run with `--shot` saves nothing to the registry, sends nothing and makes no update check, and shows every local path as a made-up Windows path (`src/ShownPath.cs`).

Look at every picture before you keep it. The classic pictures must match 2.0.0 apart from the **New layout** button on the Overview and the Appearance subject in Settings. Remove pictures that no page links to, and check the rest with `release-check.sh`: a picture with a Linux path in its text must be taken again.

## Before a release: checklist

Try these on a Windows PC and on a lab site for the parts the release changes, and at least:

- [ ] A reset of a machine with an Unknown record and a PXE flag, with a ticket, and the next PXE boot after it.
- [ ] The PXE check and the HTML report for a machine that is not serviced.
- [ ] The new layout and the classic layout, the command palette, Back and Forward.
- [ ] Watch and the Watch window with a notification for a PXE boot that is not serviced.
- [ ] The lost connection line: turn the network off with data on screen, and on again.
- [ ] Machines and PXE boots as CSV, opened in Excel.
- [ ] Usage data: the question on a fresh profile, **What is sent**, turning it off, and the policy `DisableUsageData`.
- [ ] The policies `ReadOnly`, `DisableDeviceDeletion`, `RequireTicket`, `MaxMachinesPerReset`, `Layout`, `DisableUpdateCheck` and `DisableUpdateInstall`.
- [ ] The MSI: a clean install, an upgrade over the previous release with PxeVice open, and an uninstall.
- [ ] The update from the previous release, once published: Settings > Updates > Check now, then Install, with the MSI install and with a copy in a folder. PxeVice opens again in the new version.
- [ ] The pictures in `docs/images/` show this version.
- [ ] `./release-check.sh` passes on the commit that is released.
- [ ] Anything that failed is in the changelog or fixed before the release.
