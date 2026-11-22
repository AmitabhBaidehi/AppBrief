<#
.SYNOPSIS
    Applies the AppBrief 500-table sample database fixture to a local SQL Server or LocalDB instance.

.PARAMETER ServerInstance
    Target SQL Server instance (default: '(localdb)\MSSQLLocalDB').

.PARAMETER DatabaseName
    Target database name (default: 'AppBrief_Db500').

.PARAMETER DropIfExists
    Drop and recreate the database (default: $true).
#>
param(
    [string]$ServerInstance = "(localdb)\MSSQLLocalDB",
    [string]$DatabaseName = "AppBrief_Db500",
    [switch]$DropIfExists = $true
)

$ErrorActionPreference = "Stop"

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Definition
$schemaFile = Join-Path $scriptDir "schema.sql"

if (-not (Test-Path $schemaFile)) {
    throw "schema.sql not found at '$schemaFile'."
}

Write-Host "Connecting to instance '$ServerInstance'..."

$dropCondition = if ($DropIfExists) { "1 = 1" } else { "1 = 0" }

# Create database if requested
$createDbSql = @"
IF DB_ID('$DatabaseName') IS NOT NULL AND $dropCondition
BEGIN
    ALTER DATABASE [$DatabaseName] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE [$DatabaseName];
END;

IF DB_ID('$DatabaseName') IS NULL
BEGIN
    CREATE DATABASE [$DatabaseName];
END;
"@

sqlcmd -S $ServerInstance -E -Q $createDbSql -b
if ($LASTEXITCODE -ne 0) {
    throw "Failed to create database '$DatabaseName' on '$ServerInstance'."
}

Write-Host "Applying schema.sql to '$DatabaseName'..."
sqlcmd -S $ServerInstance -d $DatabaseName -E -i $schemaFile -b
if ($LASTEXITCODE -ne 0) {
    throw "Failed to execute schema.sql on '$DatabaseName'."
}

Write-Host "Successfully applied AppBrief 500-table database fixture to '$DatabaseName' on '$ServerInstance'."
