<#
.SYNOPSIS
    Removes the per-user Startup shortcut for the DualStage post-logon visual gate.

.DESCRIPTION
    Deletes only this one shortcut from the CURRENT USER's Startup folder:
        %APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup\DualStage Post-Logon Gate.lnk

    It does not touch any other startup entry, the app files, Windows sign-in
    settings or account data.

    Dry run is the default. Nothing is deleted unless -Apply is given.

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File scripts\Uninstall-Startup.ps1

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File scripts\Uninstall-Startup.ps1 -Apply
#>
[CmdletBinding()]
param(
    [switch]$Apply
)

$ErrorActionPreference = "Stop"
$ShortcutName = "DualStage Post-Logon Gate.lnk"
$StartupFolder = [Environment]::GetFolderPath("Startup")
if ([string]::IsNullOrWhiteSpace($StartupFolder)) {
    throw "The current user's Startup folder could not be resolved."
}

$ShortcutPath = Join-Path $StartupFolder $ShortcutName

Write-Host "Shortcut path  : $ShortcutPath"

if (-not (Test-Path -LiteralPath $ShortcutPath -PathType Leaf)) {
    Write-Host "No DualStage Startup shortcut exists. Nothing to remove."
    exit 0
}

if (-not $Apply) {
    Write-Host ""
    Write-Host "DRY RUN. Nothing was changed."
    Write-Host "Run again with -Apply to remove this shortcut."
    exit 0
}

$ResolvedStartup = (Resolve-Path -LiteralPath $StartupFolder).Path
$ResolvedShortcut = (Resolve-Path -LiteralPath $ShortcutPath).Path
if (-not $ResolvedShortcut.StartsWith($ResolvedStartup, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw "Refusing to delete a file outside the current user's Startup folder."
}

Remove-Item -LiteralPath $ResolvedShortcut -Force
Write-Host ""
Write-Host "Shortcut removed. The next sign-in shows the normal desktop only."
