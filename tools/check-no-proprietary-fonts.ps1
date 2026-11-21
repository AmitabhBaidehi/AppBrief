# tools/check-no-proprietary-fonts.ps1
# Gate script: verifies assets/fonts only contains allowed open-source fonts under SIL OFL 1.1

$ErrorActionPreference = "Stop"

$allowedFonts = @(
    "Inter-Regular.ttf",
    "Inter-Bold.ttf",
    "Inter-LICENSE.txt",
    "SourceSerif4-Regular.ttf",
    "SourceSerif4-Bold.ttf",
    "SourceSerif4-LICENSE.md",
    "README.md"
)

$fontDir = Join-Path $PSScriptRoot "..\assets\fonts"
if (-not (Test-Path $fontDir)) {
    Write-Error "assets/fonts directory does not exist!"
    exit 1
}

$files = Get-ChildItem -Path $fontDir -File
$violations = @()

foreach ($file in $files) {
    if ($allowedFonts -notcontains $file.Name) {
        $violations += $file.Name
    }
}

if ($violations.Count -gt 0) {
    Write-Error "PROPRIETARY OR UNEXPECTED FONT DETECTED in assets/fonts: $($violations -join ', ')"
    exit 1
}

Write-Host "Font check passed: all $($files.Count) files in assets/fonts are on the approved SIL OFL 1.1 allow-list." -ForegroundColor Green
exit 0
