$ErrorActionPreference = 'Stop'
$toolsDir = Split-Path -Parent $MyInvocation.MyCommand.Definition
$destinationPath = 'C:\tools\CMiX.Studio'
$exePath = Join-Path $destinationPath 'CMiX.Studio.Avalonia.exe'

# The build copies the Studio zip into the tools folder.
$zipRelease = Get-ChildItem -Path $toolsDir -Filter *.zip -File | Select-Object -First 1

New-Item -ItemType Directory -Force -Path $destinationPath | Out-Null

# Keeps the settings file of an earlier install. The Studio copies it to the folder of the user at its first start.
$settingsPath = Join-Path $destinationPath 'studio-settings.json'
$keptSettingsPath = "$settingsPath.kept"
if ((Test-Path $settingsPath) -and -not (Test-Path $keptSettingsPath)) {
    Copy-Item $settingsPath $keptSettingsPath
}

Get-ChocolateyUnzip $zipRelease.FullName $destinationPath

if (Test-Path $keptSettingsPath) {
    Move-Item -Force $keptSettingsPath $settingsPath
}

$desktopPath = [Environment]::GetFolderPath('Desktop')
Install-ChocolateyShortcut -ShortcutFilePath (Join-Path $desktopPath 'CMiX Studio.lnk') -TargetPath $exePath
