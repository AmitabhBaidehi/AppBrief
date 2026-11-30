param(
    [string]$InstallRoot = "$env:LOCALAPPDATA\Programs\AppBrief"
)

$ErrorActionPreference = "Stop"

$startMenu = [Environment]::GetFolderPath("Programs")
$shortcutPath = Join-Path $startMenu "AppBrief.lnk"
if (Test-Path $shortcutPath) {
    Remove-Item $shortcutPath -Force
    Write-Host "Removed Start Menu shortcut: $shortcutPath"
}

if (Test-Path $InstallRoot) {
    Remove-Item $InstallRoot -Recurse -Force
    Write-Host "Removed installation folder: $InstallRoot (user workspaces preserved)."
}
else {
    Write-Host "Nothing to remove at: $InstallRoot"
}
