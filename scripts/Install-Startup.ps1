<#
.SYNOPSIS
    Installs the per-user Startup shortcut for the DualStage post-logon visual gate.

.DESCRIPTION
    Creates one shortcut in the CURRENT USER's Startup folder only:
        %APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup\DualStage Post-Logon Gate.lnk

    It does not write to HKLM, the Run key, Task Scheduler, Winlogon, Shell,
    services, drivers or Credential Providers. It does not enable automatic
    sign-in. It does not start the app now.

    Dry run is the default. Nothing is created unless -Apply is given.

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File scripts\Install-Startup.ps1
    Shows the planned action only.

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File scripts\Install-Startup.ps1 -Apply
    Creates the per-user Startup shortcut.
#>
[CmdletBinding()]
param(
    [string]$ExecutablePath = "",
    [switch]$Apply
)

$ErrorActionPreference = "Stop"
$ShortcutName = "DualStage Post-Logon Gate.lnk"
$RepoRoot = Split-Path -Parent $PSScriptRoot

if ([string]::IsNullOrWhiteSpace($ExecutablePath)) {
    $ExecutablePath = Join-Path $RepoRoot "src\DualStage.Login\bin\Release\net10.0-windows\win-x64\DualStage.Login.exe"
}

$StartupFolder = [Environment]::GetFolderPath("Startup")
if ([string]::IsNullOrWhiteSpace($StartupFolder)) {
    throw "The current user's Startup folder could not be resolved."
}

$ShortcutPath = Join-Path $StartupFolder $ShortcutName

Write-Host "Startup method : per-user Startup folder shortcut (current user only)"
Write-Host "Shortcut path  : $ShortcutPath"
Write-Host "Target         : $ExecutablePath"

if (-not $Apply) {
    Write-Host ""
    Write-Host "DRY RUN. Nothing was changed."
    Write-Host "Run again with -Apply to create this shortcut for later approval."
    exit 0
}

if (-not (Test-Path -LiteralPath $ExecutablePath -PathType Leaf)) {
    throw "Executable not found: $ExecutablePath. Build the Release app first."
}

$TargetDirectory = Split-Path -Parent $ExecutablePath
$Shell = New-Object -ComObject WScript.Shell
$Shortcut = $Shell.CreateShortcut($ShortcutPath)
$Shortcut.TargetPath = $ExecutablePath
$Shortcut.WorkingDirectory = $TargetDirectory
$Shortcut.Description = "DualStage post-logon visual gate (not Windows authentication)"
$Shortcut.WindowStyle = 1
$Shortcut.Save()

Write-Host ""
Write-Host "Shortcut created for the current user only."
Write-Host "Undo with: powershell -NoProfile -ExecutionPolicy Bypass -File scripts\Uninstall-Startup.ps1 -Apply"
