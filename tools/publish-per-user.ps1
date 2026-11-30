param(
    [string]$InstallRoot = "$env:LOCALAPPDATA\Programs\AppBrief",
    [switch]$CreateShortcut
)

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path -Parent $PSScriptRoot
$appProject = Join-Path $repoRoot "src\AppBrief.App\AppBrief.App.csproj"

Write-Host "Publishing self-contained AppBrief (win-x64) to $InstallRoot (per-user, no admin required)..."
New-Item -ItemType Directory -Force -Path $InstallRoot | Out-Null

dotnet publish $appProject `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=false `
    -o $InstallRoot

if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE"
}

$exePath = Join-Path $InstallRoot "AppBrief.App.exe"
if (-not (Test-Path $exePath)) {
    throw "Expected executable not found at $exePath"
}

if ($CreateShortcut) {
    $startMenu = [Environment]::GetFolderPath("Programs")
    $shortcutPath = Join-Path $startMenu "AppBrief.lnk"
    $wsh = New-Object -ComObject WScript.Shell
    $shortcut = $wsh.CreateShortcut($shortcutPath)
    $shortcut.TargetPath = $exePath
    $shortcut.WorkingDirectory = $InstallRoot
    $shortcut.Description = "AppBrief - Discover. Understand. Document."
    $shortcut.Save()
    Write-Host "Start Menu shortcut created at $shortcutPath"
}

Write-Host "Per-user installation complete: $exePath"
