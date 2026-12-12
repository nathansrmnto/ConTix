<#
.SYNOPSIS
Uninstalls ConTix while preserving database and configuration by default.
.DESCRIPTION
Stops the app, removes installed files, shortcuts, and the uninstall registry
entry. Use -RemoveData only after typing DELETE to also drop the database
and delete the per-user ConTix data directory.
.PARAMETER RemoveData
Drops the configured database and deletes local configuration and logs.
.PARAMETER InstallDir
Overrides the installed application directory.
.PARAMETER ConfirmRemoveData
Automation-only exact confirmation string. It must be DELETE.
.EXAMPLE
.\Uninstall-ConTix.ps1
.EXAMPLE
.\Uninstall-ConTix.ps1 -RemoveData
#>

[CmdletBinding()]
param(
    [switch]$RemoveData,
    [string]$InstallDir,
    [string]$ConfirmRemoveData
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

. (Join-Path $PSScriptRoot 'ConTix.Common.ps1')

$dataDirectory = Get-ConTixDataDirectory
$logDirectory = Get-ConTixLogDirectory
$configPath = Get-ConTixConfigPath
$timestamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$transcriptPath = Join-Path $logDirectory "uninstall-$timestamp.log"
$removeDataAfterTranscript = $false

New-Item -ItemType Directory -Path $logDirectory -Force | Out-Null
Start-Transcript -LiteralPath $transcriptPath -Force | Out-Null

try {
    if ($RemoveData) {
        $confirmation = $ConfirmRemoveData
        if (-not $PSBoundParameters.ContainsKey('ConfirmRemoveData')) {
            $confirmation = Read-Host "Type DELETE to drop the database and remove all ConTix data"
        }
        if ($confirmation -cne 'DELETE') {
            throw 'Data removal was cancelled because DELETE was not typed.'
        }
    }

    Write-ConTixStep -Step 1 -Total 5 -Message 'Resolving installation directory...'
    if ([string]::IsNullOrWhiteSpace($InstallDir)) {
        $uninstallKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\ConTix'
        if (Test-Path -LiteralPath $uninstallKey) {
            $InstallDir = Get-ItemProperty -LiteralPath $uninstallKey -Name InstallLocation |
                Select-Object -ExpandProperty InstallLocation
        }
    }
    if ([string]::IsNullOrWhiteSpace($InstallDir)) {
        $InstallDir = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Programs\ConTix'
    }
    $InstallDir = [IO.Path]::GetFullPath($InstallDir)

    Write-ConTixStep -Step 2 -Total 5 -Message 'Stopping ConTix...'
    $stopScript = Join-Path $InstallDir 'scripts\windows\Stop-ConTix.ps1'
    if (Test-Path -LiteralPath $stopScript -PathType Leaf) {
        & $stopScript -InstallDir $InstallDir
    }

    Write-ConTixStep -Step 3 -Total 5 -Message 'Removing shortcuts and registry entry...'
    $startMenuFolder = Join-Path ([Environment]::GetFolderPath('Programs')) 'ConTix'
    foreach ($shortcutName in @('ConTix.lnk', 'Stop ConTix.lnk', 'Uninstall ConTix.lnk')) {
        Remove-Item -LiteralPath (Join-Path $startMenuFolder $shortcutName) `
            -Force -ErrorAction SilentlyContinue
    }
    Remove-Item -LiteralPath $startMenuFolder -Recurse -Force -ErrorAction SilentlyContinue
    Remove-Item -LiteralPath (Join-Path ([Environment]::GetFolderPath('Desktop')) 'ConTix.lnk') `
        -Force -ErrorAction SilentlyContinue
    Remove-Item -LiteralPath 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\ConTix' `
        -Recurse -Force -ErrorAction SilentlyContinue

    Write-ConTixStep -Step 4 -Total 5 -Message 'Removing application files...'
    if (Test-Path -LiteralPath $InstallDir) {
        Remove-Item -LiteralPath $InstallDir -Recurse -Force
    }

    if ($RemoveData) {
        Write-ConTixStep -Step 5 -Total 5 -Message 'Dropping database and removing local data...'
        $config = Get-ConTixConfig
        if ($null -eq $config) {
            throw "No configuration was found at '$configPath'."
        }
        $connectionString = Get-ConTixConnectionString -Config $config
        if ([string]::IsNullOrWhiteSpace($connectionString)) {
            throw "No DefaultConnection was found in '$configPath'."
        }

        $builder = New-Object System.Data.SqlClient.SqlConnectionStringBuilder($connectionString)
        $databaseName = $builder.InitialCatalog
        if ([string]::IsNullOrWhiteSpace($databaseName) -or
            $databaseName -eq 'master' -or
            $databaseName -eq 'msdb') {
            throw 'Refusing to drop a system database.'
        }
        $builder['Initial Catalog'] = 'master'
        $connection = New-Object System.Data.SqlClient.SqlConnection($builder.ConnectionString)
        $command = $connection.CreateCommand()
        $escapedDatabaseName = $databaseName.Replace(']', ']]')
        $command.CommandText = "ALTER DATABASE [$escapedDatabaseName] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$escapedDatabaseName];"
        try {
            $connection.Open()
            $command.ExecuteNonQuery() | Out-Null
        }
        finally {
            $connection.Dispose()
        }

        $removeDataAfterTranscript = $true
    }
    else {
        Write-ConTixStep -Step 5 -Total 5 -Message 'Preserving database and configuration...'
    }

    Write-ConTixSummary -Succeeded $true -Message 'ConTix was uninstalled.'
}
catch {
    Write-ConTixSummary -Succeeded $false -Message $_.Exception.Message
    Write-Error $_.Exception.Message
    exit 1
}
finally {
    Stop-Transcript -ErrorAction SilentlyContinue | Out-Null
    if ($removeDataAfterTranscript -and (Test-Path -LiteralPath $dataDirectory)) {
        Remove-Item -LiteralPath $dataDirectory -Recurse -Force
    }
}
