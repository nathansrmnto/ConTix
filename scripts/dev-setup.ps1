<#
.SYNOPSIS
Restores, builds, configures, migrates, and tests the ConTix development app.
.DESCRIPTION
Sets the LocalDB connection string in .NET user secrets, applies migrations,
runs the NUnit suite, and optionally starts the app.
.PARAMETER SkipSecrets
Does not update the project's user secrets.
.PARAMETER SkipTests
Does not run dotnet test.
.PARAMETER Run
Starts the app after setup.
.EXAMPLE
.\scripts\dev-setup.ps1
.EXAMPLE
.\scripts\dev-setup.ps1 -Run
#>

[CmdletBinding()]
param(
    [switch]$SkipSecrets,
    [switch]$SkipTests,
    [switch]$Run
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repositoryRoot = Split-Path $PSScriptRoot -Parent
$project = Join-Path $repositoryRoot 'ConTix\ConTix.csproj'
$localAppData = [Environment]::GetFolderPath('LocalApplicationData')
$logDirectory = Join-Path $localAppData 'ConTix\logs'
$timestamp = Get-Date -Format 'yyyyMMdd-HHmmss'

New-Item -ItemType Directory -Path $logDirectory -Force | Out-Null
Start-Transcript -LiteralPath (Join-Path $logDirectory "dev-setup-$timestamp.log") -Force | Out-Null

try {
    Set-Location $repositoryRoot
    Write-Host '[1/5] Restoring...'
    dotnet restore .\ConTix.sln
    if ($LASTEXITCODE -ne 0) {
        throw 'dotnet restore failed.'
    }

    Write-Host '[2/5] Building...'
    dotnet build .\ConTix.sln --configuration Debug --no-restore
    if ($LASTEXITCODE -ne 0) {
        throw 'dotnet build failed.'
    }

    if (-not $SkipSecrets) {
        Write-Host '[3/5] Setting LocalDB user secret...'
        $connectionString = 'Server=(localdb)\MSSQLLocalDB;Database=ConTix;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true'
        dotnet user-secrets set 'ConnectionStrings:DefaultConnection' $connectionString `
            --project $project
        if ($LASTEXITCODE -ne 0) {
            throw 'dotnet user-secrets failed.'
        }
    }
    else {
        Write-Host '[3/5] Skipping user-secrets update.'
    }

    Write-Host '[4/5] Applying migrations...'
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    dotnet run --project $project --configuration Debug --no-build -- --migrate-only
    if ($LASTEXITCODE -ne 0) {
        throw 'Migration-only startup failed.'
    }

    if (-not $SkipTests) {
        Write-Host '[5/5] Running tests...'
        dotnet test .\ConTix.sln --configuration Debug --no-build
        if ($LASTEXITCODE -ne 0) {
            throw 'dotnet test failed.'
        }
    }
    else {
        Write-Host '[5/5] Skipping tests.'
    }

    Write-Host 'SUCCESS: Development setup completed.'
    if ($Run) {
        dotnet run --project $project --configuration Debug --no-build
    }
}
catch {
    Write-Host "FAILURE: $($_.Exception.Message)"
    Write-Error $_.Exception.Message
    exit 1
}
finally {
    Remove-Item Env:\ASPNETCORE_ENVIRONMENT -ErrorAction SilentlyContinue
    Stop-Transcript -ErrorAction SilentlyContinue | Out-Null
}
