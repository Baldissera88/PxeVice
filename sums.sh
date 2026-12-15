#!/bin/sh
# Writes SHA256SUMS.txt next to PxeVice.exe and PxeVice.msi, as sha256sum writes it: "<hash>  <file>" lines.
# PxeVice checks an update against it, and the release notes show it.
set -e
cd "$(dirname "$0")"
for f in PxeVice.exe PxeVice.msi; do
  [ -f "$f" ] || { echo "$f was not found. Run ./package.sh first." >&2; exit 1; }
done
sha256sum PxeVice.exe PxeVice.msi > SHA256SUMS.txt.tmp
mv SHA256SUMS.txt.tmp SHA256SUMS.txt
cat SHA256SUMS.txt
