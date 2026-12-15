<#
.SYNOPSIS
    Sets a new PxeVice version.

.DESCRIPTION
    Writes the version to PxeVice.wxs with a new product code (the upgrade code stays the same),
    and src/AssemblyInfo.cs, sets the version and product code in README.md, and adds an empty dated section
    for it at the top of CHANGELOG.md. When CHANGELOG.md already has the section, it is kept, and the text
    {PRODUCT-CODE} in README.md and CHANGELOG.md becomes the new product code.
    It refuses a version that is not higher than the one in PxeVice.wxs.

.PARAMETER Version
    The new version, as major.minor.patch.

.EXAMPLE
    .\bump.ps1 -Version 1.2.0
#>
[CmdletBinding(SupportsShouldProcess = $true)]
param(
    [Parameter(Mandatory = $true, Position = 0)]
    [ValidatePattern('^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$')]
    [string]$Version
)

$ErrorActionPreference = 'Stop'
Set-Location -Path $PSScriptRoot

$utf8 = New-Object System.Text.UTF8Encoding -ArgumentList $false

function Update-TextFile {
    param(
        [string]$Path,
        [string[]]$Pattern,
        [string[]]$Replacement
    )
    $full = Join-Path -Path $PSScriptRoot -ChildPath $Path
    $text = [System.IO.File]::ReadAllText($full)
    for ($i = 0; $i -lt $Pattern.Count; $i++) {
        $regex = New-Object System.Text.RegularExpressions.Regex -ArgumentList $Pattern[$i], 'Multiline'
        if (-not $regex.IsMatch($text)) {
            throw "$Path has no match for $($Pattern[$i]). Check it by hand."
        }
        $text = $regex.Replace($text, $Replacement[$i], 1)
    }
    [System.IO.File]::WriteAllText($full, $text, $script:utf8)
}

$wxsText = [System.IO.File]::ReadAllText((Join-Path -Path $PSScriptRoot -ChildPath 'PxeVice.wxs'))
if ($wxsText -notmatch '(?m)^[ \t]*Version="([^"]+)"') {
    throw 'No Version was found in PxeVice.wxs.'
}
$current = $Matches[1]
if ([version]$Version -le [version]$current) {
    throw "$Version is not higher than the current version $current."
}
$changelog = [System.IO.File]::ReadAllText((Join-Path -Path $PSScriptRoot -ChildPath 'CHANGELOG.md'))
$written = $changelog -match ('(?m)^## PxeVice ' + [regex]::Escape($Version) + '\s*$')

$guid = [guid]::NewGuid().ToString().ToUpperInvariant()
$date = (Get-Date).ToString('d MMMM yyyy', [System.Globalization.CultureInfo]::InvariantCulture)

if ($PSCmdlet.ShouldProcess('PxeVice.wxs, src/AssemblyInfo.cs, README.md, CHANGELOG.md', "Set version $Version")) {
    $oldGuid = [regex]::Match($wxsText, '<Product Id="([^"]*)"').Groups[1].Value
    Update-TextFile -Path 'PxeVice.wxs' `
        -Pattern '<Product Id="[^"]*"', '^([ \t]*)Version="[^"]*"', 'DefaultVersion="[^"]*"' `
        -Replacement "<Product Id=`"$guid`"", "`${1}Version=`"$Version`"", "DefaultVersion=`"$Version.0`""
    Update-TextFile -Path 'src/AssemblyInfo.cs' `
        -Pattern 'AssemblyVersion\("[^"]*"\)', 'AssemblyFileVersion\("[^"]*"\)', 'AssemblyInformationalVersion\("[^"]*"\)' `
        -Replacement "AssemblyVersion(`"$Version.0`")", "AssemblyFileVersion(`"$Version.0`")", "AssemblyInformationalVersion(`"$Version`")"

    # README.md: the version badge, the uninstall command and the detection product code.
    $readmePath = Join-Path -Path $PSScriptRoot -ChildPath 'README.md'
    $readme = [System.IO.File]::ReadAllText($readmePath)
    $readme = $readme.Replace('{PRODUCT-CODE}', "{$guid}").Replace("{$oldGuid}", "{$guid}")
    $readme = [regex]::Replace($readme, 'alt="Version [^"]*"', "alt=`"Version $Version`"")
    $readme = [regex]::Replace($readme, 'badge/version-[0-9.]*-', "badge/version-$Version-")
    $readme = [regex]::Replace($readme, '(MSI product code `\{[^`]*\}` \(version )[0-9.]*\)', ('${1}' + $Version + ')'))
    [System.IO.File]::WriteAllText($readmePath, $readme, $script:utf8)

    $newline = "`n"
    if ($changelog.Contains("`r`n")) {
        $newline = "`r`n"
    }
    if ($written) {
        Update-TextFile -Path 'CHANGELOG.md' -Pattern '\{PRODUCT-CODE\}' -Replacement "{$guid}"
    } else {
        $section = "## PxeVice $Version$newline$newline$date.$newline$newline"
        $section += "| | |$newline|---|---|$newline| Product code | ``{$guid}`` |$newline"
        $section += "| Upgrade code | ``{BAC16563-96B0-438B-879E-8C73285C0DDC}`` (unchanged) |$newline"
        $section += "| Files | ``PxeVice.msi``, ``PxeVice.exe``, ``SHA256SUMS.txt`` |$newline$newline"
        Update-TextFile -Path 'CHANGELOG.md' -Pattern '^## ' -Replacement ($section.Replace('$', '$$') + '## ')
    }

    Write-Output "PxeVice $current -> $Version, product code {$guid}"
    Write-Output 'Changed PxeVice.wxs, src/AssemblyInfo.cs, README.md and CHANGELOG.md.'
    Write-Output 'Write the changes in CHANGELOG.md, then build, test and commit.'
}
