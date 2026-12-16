#!/bin/sh
# Checks a release before it is built and published, and stops at the first problem:
#   1. one version in src/AssemblyInfo.cs and PxeVice.wxs;
#   2. a top section in CHANGELOG.md for that version, with its date and at least one item, with the product code of
#      PxeVice.wxs in its table, and no {PRODUCT-CODE} left in CHANGELOG.md or README.md; the README names the same
#      product code and version;
#   3. no Linux paths (/tmp/, /root/, /home/) in docs/images: in the PNG bytes always, and in the pictures' text when
#      tesseract is installed (PV_NO_OCR=1 skips it);
#   4. no tracked file with a word from the list of words that must not be in the repository (see below).
# Then it builds and runs the tests, unless --no-tests is given.
# Usage: ./release-check.sh [--no-tests]
set -e
cd "$(dirname "$0")"

fail() {
  echo "release-check: $*" >&2
  exit 1
}

# 1. Versions.
asm=$(sed -n 's/.*AssemblyInformationalVersion("\([^"]*\)").*/\1/p' src/AssemblyInfo.cs | head -n 1)
[ -n "$asm" ] || fail "no AssemblyInformationalVersion in src/AssemblyInfo.cs."
wxs=$(sed -n 's/^ *Version="\([^"]*\)".*/\1/p' PxeVice.wxs | head -n 1)
[ "$wxs" = "$asm" ] || fail "PxeVice.wxs has $wxs, src/AssemblyInfo.cs has $asm. Run ./bump.sh."
echo "Version $asm in AssemblyInfo and PxeVice.wxs."

# 2. The changelog and the product code.
top=$(sed -n 's/^## PxeVice \(.*\)$/\1/p' CHANGELOG.md | head -n 1)
[ -n "$top" ] || fail "CHANGELOG.md has no '## PxeVice <version>' section."
[ "$top" = "$asm" ] || fail "the top section of CHANGELOG.md is $top, the version is $asm."
awk '
  /^## / { n++; if (n == 2) exit; next }
  n == 1 && /^[0-9]+ [A-Z][a-z]+ [0-9]{4}\.$/ { dated = 1 }
  n == 1 && /^- / { items++ }
  END { exit (dated && items > 0) ? 0 : 1 }
' CHANGELOG.md || fail "the section PxeVice $top in CHANGELOG.md has no date line (such as '15 December 2026.') or no items. Write it first."
left=$(grep -n -F '{PRODUCT-CODE}' CHANGELOG.md README.md || true)
[ -z "$left" ] || fail "the placeholder {PRODUCT-CODE} is still in:
$left
Run ./bump.sh, which writes the product code of PxeVice.wxs there."
code=$(sed -n 's/.*<Product Id="\([^"]*\)".*/\1/p' PxeVice.wxs | head -n 1)
[ -n "$code" ] || fail "no product code in PxeVice.wxs."
awk '/^## / { n++; if (n == 2) exit } n == 1' CHANGELOG.md | grep -q -F "{$code}" \
  || fail "the section PxeVice $top in CHANGELOG.md does not have the product code {$code} of PxeVice.wxs."
grep -q -F "msiexec /x {$code} /qn" README.md || fail "README.md has another uninstall command than msiexec /x {$code} /qn."
grep -q -F "MSI product code \`{$code}\` (version $asm)" README.md || fail "README.md has another detection product code or version than {$code} (version $asm)."
grep -q "badge/version-$asm-" README.md || fail "the version badge in README.md is not $asm."
echo "CHANGELOG.md starts with PxeVice $top, dated, with items and the product code {$code}; README.md agrees."

# 3. Linux paths in the pictures.
bad=""
for f in docs/images/*.png; do
  if grep -a -q -e '/tmp/' -e '/root/' -e '/home/' "$f"; then bad="$bad $f"; fi
done
[ -z "$bad" ] || fail "Linux paths in the bytes of:$bad"
if [ "${PV_NO_OCR:-0}" != 1 ] && command -v tesseract >/dev/null 2>&1 && command -v convert >/dev/null 2>&1; then
  work=$(mktemp -d)
  trap 'rm -rf "$work"' EXIT
  # Small text reads well only enlarged; one picture per process, four at a time.
  # A picture that convert or tesseract cannot read says so, instead of ending the check without a word.
  ls docs/images/*.png | xargs -P 4 -I {} sh -c 'b=$(basename "{}" .png)
    convert "{}" -resize 300% -colorspace Gray "$1/$b.png" 2>"$1/$b.err" || { echo "release-check: convert could not read {}: $(head -c 400 "$1/$b.err")" >&2; exit 1; }
    tesseract "$1/$b.png" "$1/$b" >/dev/null 2>"$1/$b.err" || { echo "release-check: tesseract could not read {}: $(head -c 400 "$1/$b.err")" >&2; exit 1; }' _ "$work" \
    || fail "the pictures in docs/images could not all be read (see above). Fix them, or set PV_NO_OCR=1 to skip reading their text."
  hits=$(grep -l -e '/tmp/' -e '/root/' -e '/home/' "$work"/*.txt 2>/dev/null | sed 's#.*/##; s#\.txt$#.png#' | tr '\n' ' ')
  [ -z "$hits" ] || fail "the text of these pictures in docs/images shows a Linux path: $hits Retake them, see Screenshots in docs/RELEASE.md."
  echo "No Linux paths in docs/images (read with tesseract)."
else
  echo "No Linux paths in the bytes of docs/images. Their text was not read (PV_NO_OCR=1, or no tesseract or ImageMagick)."
fi

# 4. Words that must not be in any tracked file. The list is kept encoded, so this file does not hold them either:
# names of writing tools and their makers, and words for an assistant or generated text, matched in any case, and one
# short upper-case word as a whole word. The Co-Authored-By trailer is a word of the list too.
words=$(printf '%s' 'Y2xhdWRlfGFudGhyb3BpY3xjaGF0Z3B0fG9wZW5haXxjb3BpbG90fGdlbWluaXxhc3Npc3RhbnR8Y28tYXV0aG9yZWQtYnl8Z2VuZXJhdGVkIHdpdGg=' | base64 -d)
short=$(printf '%s' 'QUk=' | base64 -d)
found=$( (git grep -n -I -i -E "$words" -- . ':!release-check.sh' || true; git grep -n -I -w -e "$short" -- . ':!release-check.sh' || true) )
[ -z "$found" ] || fail "tracked files have words that must not be in the repository:
$found"
echo "No tracked file has a word from the list."

# 5. The messages of the commits since the last release: the same words, and no Linux path or local folder name. Tracked files are
# not the only thing that is pushed.
prev=$(git describe --tags --abbrev=0 2>/dev/null || true)
range=HEAD
[ -z "$prev" ] || range="$prev..HEAD"
msgs=$(git log "$range" --format='%h %B' 2>/dev/null || true)
badmsg=$( (printf '%s\n' "$msgs" | grep -n -i -E -e "$words" -e '/tmp/' -e '/root/' -e '/home/' -e 'ws[0-9]-' || true; printf '%s\n' "$msgs" | grep -n -w -e "$short" || true) )
[ -z "$badmsg" ] || fail "commit messages since ${prev:-the start} have a word from the list or a local path. Reword them before pushing:
$badmsg"
echo "No commit message since ${prev:-the start} has a word from the list or a local path."

if [ "$1" != "--no-tests" ]; then
  ./build.sh
  ./tests/run.sh
fi
echo "release-check: all checks passed for PxeVice $asm."
