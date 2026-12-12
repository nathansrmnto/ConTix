<#
.SYNOPSIS
Shared helpers for the ConTix Windows scripts.
.DESCRIPTION
Provides path, process, LocalDB, configuration, and port helpers.
#>

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Get-ConTixDataDirectory {
    if (-not [string]::IsNullOrWhiteSpace($env:CONTIX_DATA_DIRECTORY)) {
        return [IO.Path]::GetFullPath($env:CONTIX_DATA_DIRECTORY)
    }

    return Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'ConTix'
}

function Get-ConTixLogDirectory {
    return Join-Path (Get-ConTixDataDirectory) 'logs'
}

function Get-ConTixConfigPath {
    return Join-Path (Get-ConTixDataDirectory) 'appsettings.local.json'
}

function Get-ConTixPidPath {
    return Join-Path (Get-ConTixDataDirectory) 'ConTix.pid'
}

function Get-ConTixPackageRoot {
    if ((Split-Path $PSScriptRoot -Leaf) -eq 'windows') {
        $scriptsDirectory = Split-Path $PSScriptRoot -Parent
        if ((Split-Path $scriptsDirectory -Leaf) -eq 'scripts') {
            return Split-Path $scriptsDirectory -Parent
        }
    }

    return $PSScriptRoot
}

function Write-ConTixStep {
    param(
        [Parameter(Mandatory = $true)][int]$Step,
        [Parameter(Mandatory = $true)][int]$Total,
        [Parameter(Mandatory = $true)][string]$Message
    )

    Write-Host "[$Step/$Total] $Message"
}

function Write-ConTixSummary {
    param(
        [Parameter(Mandatory = $true)][bool]$Succeeded,
        [Parameter(Mandatory = $true)][string]$Message
    )

    if ($Succeeded) {
        Write-Host "SUCCESS: $Message"
    }
    else {
        Write-Host "FAILURE: $Message"
    }
}

function ConvertFrom-ConTixSecureString {
    param([Parameter(Mandatory = $true)][Security.SecureString]$SecureString)

    $pointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($SecureString)
    try {
        return [Runtime.InteropServices.Marshal]::PtrToStringBSTR($pointer)
    }
    finally {
        [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($pointer)
    }
}

function Test-ConTixPassword {
    param([Parameter(Mandatory = $true)][string]$Password)

    if ($Password.Length -lt 8) {
        return $false
    }
    if (-not [regex]::IsMatch($Password, '[A-Z]')) {
        return $false
    }
    if (-not [regex]::IsMatch($Password, '[a-z]')) {
        return $false
    }
    if (-not [regex]::IsMatch($Password, '[0-9]')) {
        return $false
    }
    if (-not [regex]::IsMatch($Password, '[^A-Za-z0-9]')) {
        return $false
    }

    return $true
}

function Test-ConTixPortAvailable {
    param([Parameter(Mandatory = $true)][int]$Port)

    $listener = New-Object System.Net.Sockets.TcpListener([Net.IPAddress]::Loopback, $Port)
    try {
        $listener.Start()
        return $true
    }
    catch [System.Net.Sockets.SocketException] {
        return $false
    }
    finally {
        $listener.Stop()
    }
}

function Find-ConTixFreePort {
    param([Parameter(Mandatory = $true)][int]$PreferredPort)

    if (Test-ConTixPortAvailable -Port $PreferredPort) {
        return $PreferredPort
    }

    for ($port = 5001; $port -le 5999; $port++) {
        if (Test-ConTixPortAvailable -Port $port) {
            return $port
        }
    }

    throw "No free port was found between 5001 and 5999."
}

function Get-ConTixSqlLocalDbExecutable {
    $command = Get-Command 'sqllocaldb.exe' -CommandType Application -ErrorAction SilentlyContinue
    if ($null -ne $command) {
        return @($command)[0].Source
    }

    $programFiles = @($env:ProgramFiles)
    if (-not [string]::IsNullOrWhiteSpace(${env:ProgramFiles(x86)})) {
        $programFiles += ${env:ProgramFiles(x86)}
    }

    foreach ($root in $programFiles) {
        foreach ($version in @(130, 140, 150, 160, 170)) {
            $candidate = Join-Path $root "Microsoft SQL Server\$version\Tools\Binn\SqlLocalDB.exe"
            if (Test-Path -LiteralPath $candidate -PathType Leaf) {
                return $candidate
            }
        }
    }

    return $null
}

function Invoke-ConTixSqlLocalDb {
    param(
        [Parameter(Mandatory = $true)][string]$Executable,
        [Parameter(Mandatory = $true)][string[]]$Arguments
    )

    $output = & $Executable @Arguments 2>&1
    $exitCode = $LASTEXITCODE
    if ($exitCode -ne 0) {
        throw "SqlLocalDB.exe $($Arguments -join ' ') failed with exit code $exitCode. $($output -join ' ')"
    }

    return $output
}

function Get-ConTixConfig {
    $configPath = Get-ConTixConfigPath
    if (-not (Test-Path -LiteralPath $configPath -PathType Leaf)) {
        return $null
    }

    return Get-Content -LiteralPath $configPath -Raw | ConvertFrom-Json
}

function Get-ConTixConfigProperty {
    param(
        [Parameter(Mandatory = $true)]$Object,
        [Parameter(Mandatory = $true)][string]$PropertyName
    )

    $property = $Object.PSObject.Properties[$PropertyName]
    if ($null -eq $property) {
        return $null
    }

    return $property.Value
}

function Get-ConTixConnectionString {
    param([Parameter(Mandatory = $true)]$Config)

    $connections = Get-ConTixConfigProperty -Object $Config -PropertyName 'ConnectionStrings'
    if ($null -eq $connections) {
        return $null
    }

    return Get-ConTixConfigProperty -Object $connections -PropertyName 'DefaultConnection'
}

function Get-ConTixConfiguredUrl {
    param([Parameter(Mandatory = $true)]$Config)

    $url = Get-ConTixConfigProperty -Object $Config -PropertyName 'Urls'
    if ([string]::IsNullOrWhiteSpace($url)) {
        return 'http://127.0.0.1:5000'
    }

    return $url
}

function Get-ConTixPortFromUrl {
    param([Parameter(Mandatory = $true)][string]$Url)

    $uri = New-Object System.Uri($Url)
    return $uri.Port
}

function Get-ConTixVersion {
    param([Parameter(Mandatory = $true)][string]$PackageRoot)

    $versionPath = Join-Path $PackageRoot 'VERSION.txt'
    if (Test-Path -LiteralPath $versionPath -PathType Leaf) {
        return (Get-Content -LiteralPath $versionPath -Raw).Trim()
    }

    $executable = Join-Path $PackageRoot 'ConTix.exe'
    if (Test-Path -LiteralPath $executable -PathType Leaf) {
        $fileVersion = [Diagnostics.FileVersionInfo]::GetVersionInfo($executable).FileVersion
        if (-not [string]::IsNullOrWhiteSpace($fileVersion)) {
            return $fileVersion
        }
    }

    throw "Could not determine the ConTix version from '$PackageRoot'."
}

function Compare-ConTixVersions {
    param(
        [Parameter(Mandatory = $true)][string]$Left,
        [Parameter(Mandatory = $true)][string]$Right
    )

    function ConvertTo-ConTixSemanticVersion {
        param([Parameter(Mandatory = $true)][string]$Value)

        $match = [regex]::Match(
            $Value,
            '^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)(?:-([0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*))?(?:\+[0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*)?$')
        if (-not $match.Success) {
            throw "The version '$Value' is not valid semantic versioning."
        }

        return [pscustomobject]@{
            Core = [version]("$($match.Groups[1].Value).$($match.Groups[2].Value).$($match.Groups[3].Value)")
            PreRelease = $match.Groups[4].Value
        }
    }

    $leftVersion = ConvertTo-ConTixSemanticVersion -Value $Left
    $rightVersion = ConvertTo-ConTixSemanticVersion -Value $Right
    $coreComparison = $leftVersion.Core.CompareTo($rightVersion.Core)
    if ($coreComparison -ne 0) {
        return $coreComparison
    }

    if ([string]::IsNullOrWhiteSpace($leftVersion.PreRelease) -and
        [string]::IsNullOrWhiteSpace($rightVersion.PreRelease)) {
        return 0
    }
    if ([string]::IsNullOrWhiteSpace($leftVersion.PreRelease)) {
        return 1
    }
    if ([string]::IsNullOrWhiteSpace($rightVersion.PreRelease)) {
        return -1
    }

    $leftIdentifiers = $leftVersion.PreRelease.Split('.')
    $rightIdentifiers = $rightVersion.PreRelease.Split('.')
    $count = [Math]::Min($leftIdentifiers.Length, $rightIdentifiers.Length)
    for ($index = 0; $index -lt $count; $index++) {
        $leftIdentifier = $leftIdentifiers[$index]
        $rightIdentifier = $rightIdentifiers[$index]
        $leftIsNumeric = $leftIdentifier -match '^[0-9]+$'
        $rightIsNumeric = $rightIdentifier -match '^[0-9]+$'

        if ($leftIsNumeric -and $rightIsNumeric) {
            $comparison = ([long]$leftIdentifier).CompareTo([long]$rightIdentifier)
        }
        elseif ($leftIsNumeric) {
            $comparison = -1
        }
        elseif ($rightIsNumeric) {
            $comparison = 1
        }
        else {
            $comparison = [string]::Compare(
                $leftIdentifier,
                $rightIdentifier,
                [StringComparison]::Ordinal)
        }

        if ($comparison -ne 0) {
            return $comparison
        }
    }

    return $leftIdentifiers.Length.CompareTo($rightIdentifiers.Length)
}

function Get-ConTixLastLogLines {
    param([int]$LineCount = 40)

    $logDirectory = Get-ConTixLogDirectory
    if (-not (Test-Path -LiteralPath $logDirectory -PathType Container)) {
        return @()
    }

    $latest = Get-ChildItem -LiteralPath $logDirectory -Filter 'ConTix-*.log' |
        Sort-Object LastWriteTimeUtc -Descending |
        Select-Object -First 1
    if ($null -eq $latest) {
        return @()
    }

    return Get-Content -LiteralPath $latest.FullName -Tail $LineCount
}
