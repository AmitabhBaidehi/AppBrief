[CmdletBinding()]
param (
    [string]$SolutionPath = "AppBrief.slnx",
    [string]$OutputPath = "docs\licence-report.md",
    [string]$AllowListPath = "tools\licence-allowlist.json"
)

$ErrorActionPreference = "Stop"

Write-Host "Running package inspection..."

# Run dotnet list package --include-transitive --format json
$jsonOutput = dotnet list $SolutionPath package --include-transitive --format json
$parsedJson = $jsonOutput | ConvertFrom-Json

# Read allow-list
$allowedDict = @{}
if (Test-Path $AllowListPath) {
    $allowContent = Get-Content $AllowListPath -Raw | ConvertFrom-Json
    foreach ($entry in $allowContent.allowList) {
        $allowedDict[$entry.package] = $entry.reason
    }
}

$userProfile = [System.Environment]::GetFolderPath([System.Environment+SpecialFolder]::UserProfile)
$nugetPackagesDir = Join-Path $userProfile ".nuget\packages"

$packageResults = @{}

# Run font verification gate
Write-Host "Running font licence verification..."
& (Join-Path $PSScriptRoot "check-no-proprietary-fonts.ps1")

# Traverse projects and packages
foreach ($project in $parsedJson.projects) {
    foreach ($framework in $project.frameworks) {
        $packages = @()
        if ($framework.topLevelPackages) { $packages += $framework.topLevelPackages }
        if ($framework.transitivePackages) { $packages += $framework.transitivePackages }

        foreach ($pkg in $packages) {
            $id = $pkg.id
            $ver = $pkg.resolvedVersion
            if (-not $ver) { $ver = $pkg.requestedVersion }
            $key = "$id/$ver"

            if (-not $packageResults.ContainsKey($key)) {
                # Locate nuspec
                $pkgFolder = Join-Path (Join-Path $nugetPackagesDir $id.ToLowerInvariant()) $ver.ToLowerInvariant()
                $nuspecFiles = @()
                if (Test-Path $pkgFolder) {
                    $nuspecFiles = Get-ChildItem -Path $pkgFolder -Filter "*.nuspec"
                }

                $licenseText = "UNKNOWN"
                if ($nuspecFiles.Count -gt 0) {
                    [xml]$nuspecXml = Get-Content $nuspecFiles[0].FullName
                    $metadata = $nuspecXml.package.metadata
                    if ($metadata.license) {
                        if ($metadata.license.'#text') {
                            $licenseText = $metadata.license.'#text'
                        } else {
                            $licenseText = $metadata.license.ToString()
                        }
                    } elseif ($metadata.licenseUrl) {
                        $licenseText = $metadata.licenseUrl
                    }
                }

                # Evaluate compliance
                $status = "REVIEW"
                if ($licenseText -match "^(MIT|BSD-2-Clause|BSD-3-Clause|Apache-2\.0)$") {
                    $status = "OK"
                } elseif ($allowedDict.ContainsKey($id)) {
                    $status = "OK (Allow-listed: " + $allowedDict[$id] + ")"
                }

                $packageResults[$key] = [PSCustomObject]@{
                    Id = $id
                    Version = $ver
                    License = $licenseText
                    Status = $status
                }
            }
        }
    }
}

# Run vulnerability check
Write-Host "Running vulnerability check..."
$vulnOutput = dotnet list $SolutionPath package --vulnerable --include-transitive

# Build Markdown
$sb = [System.Text.StringBuilder]::new()
$null = $sb.AppendLine("# AppBrief Dependency & Licence Compliance Report")
$null = $sb.AppendLine("")
$null = $sb.AppendLine("Generated on: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss zzz')")
$null = $sb.AppendLine("")
$null = $sb.AppendLine("## Package Licences")
$null = $sb.AppendLine("")
$null = $sb.AppendLine("| Package | Version | Licence | Status |")
$null = $sb.AppendLine("| :--- | :--- | :--- | :--- |")

$hasReviewItems = $false
foreach ($item in ($packageResults.Values | Sort-Object Id)) {
    $null = $sb.AppendLine("| $($item.Id) | $($item.Version) | $($item.License) | $($item.Status) |")
    if ($item.Status -eq "REVIEW") {
        $hasReviewItems = $true
    }
}

$null = $sb.AppendLine("")
$null = $sb.AppendLine("## Vulnerability Check Results")
$null = $sb.AppendLine("")
$null = $sb.AppendLine('```')
$null = $sb.AppendLine($vulnOutput -join "`n")
$null = $sb.AppendLine('```')

Set-Content -Path $OutputPath -Value $sb.ToString() -Encoding utf8
Write-Host "Licence report written to $OutputPath"

if ($hasReviewItems) {
    Write-Warning "One or more packages require licence review!"
    exit 1
}

Write-Host "All packages comply with licensing rules."
exit 0
