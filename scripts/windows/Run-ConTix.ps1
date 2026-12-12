<#
.SYNOPSIS
Starts ConTix without prompts.
.DESCRIPTION
Reads the per-user configuration, starts LocalDB, chooses a free local port,
waits for /healthz, and optionally opens the browser.
.PARAMETER Hidden
Runs the application process hidden and returns after health is ready.
.PARAMETER OpenBrowser
Opens the browser after the health check succeeds.
.PARAMETER Port
Overrides the configured port for this run.
.EXAMPLE
.\Run-ConTix.ps1 -OpenBrowser
#>

[CmdletBinding()]
param(
    [switch]$Hidden,
    [switch]$OpenBrowser,
    [int]$Port = 0
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

. (Join-Path $PSScriptRoot 'ConTix.Common.ps1')

$packageRoot = Get-ConTixPackageRoot
$executable = Join-Path $packageRoot 'ConTix.exe'
$logDirectory = Get-ConTixLogDirectory
$configPath = Get-ConTixConfigPath
$pidPath = Get-ConTixPidPath
$timestamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$transcriptPath = Join-Path $logDirectory "run-$timestamp.log"
$process = $null

New-Item -ItemType Directory -Path $logDirectory -Force | Out-Null
Start-Transcript -LiteralPath $transcriptPath -Force | Out-Null

try {
    Write-ConTixStep -Step 1 -Total 4 -Message 'Reading configuration...'
    if (-not (Test-Path -LiteralPath $executable -PathType Leaf)) {
        throw "ConTix.exe was not found in '$packageRoot'."
    }
    $config = Get-ConTixConfig
    if ($null -eq $config) {
        throw "No per-user configuration was found at '$configPath'. Run Install-ConTix.ps1 -Repair."
    }
    $connectionString = Get-ConTixConnectionString -Config $config
    if ([string]::IsNullOrWhiteSpace($connectionString)) {
        throw "No DefaultConnection was found in '$configPath'. Run Install-ConTix.ps1 -Repair."
    }

    Write-ConTixStep -Step 2 -Total 4 -Message 'Starting LocalDB when configured...'
    $localDbExecutable = Get-ConTixSqlLocalDbExecutable
    if ($connectionString -match '\(localdb\)' -and $null -ne $localDbExecutable) {
        $infoOutput = & $localDbExecutable info MSSQLLocalDB 2>&1
        if ($LASTEXITCODE -ne 0) {
            Invoke-ConTixSqlLocalDb -Executable $localDbExecutable -Arguments @('create', 'MSSQLLocalDB')
        }
        Invoke-ConTixSqlLocalDb -Executable $localDbExecutable -Arguments @('start', 'MSSQLLocalDB')
    }

    Write-ConTixStep -Step 3 -Total 4 -Message 'Starting ConTix and waiting for health...'
    $configuredUrl = Get-ConTixConfiguredUrl -Config $config
    $preferredPort = $Port
    if ($preferredPort -eq 0) {
        $preferredPort = Get-ConTixPortFromUrl -Url $configuredUrl
    }
    $selectedPort = Find-ConTixFreePort -PreferredPort $preferredPort
    $healthUrl = "http://127.0.0.1:$selectedPort"
    $env:ConnectionStrings__DefaultConnection = $connectionString
    $env:ASPNETCORE_URLS = $healthUrl

    if ($Hidden) {
        $process = Start-Process -FilePath $executable `
            -WorkingDirectory $packageRoot `
            -WindowStyle Hidden -PassThru
    }
    else {
        $process = Start-Process -FilePath $executable `
            -WorkingDirectory $packageRoot `
            -NoNewWindow -PassThru
    }
    Set-Content -LiteralPath $pidPath -Value $process.Id -Encoding ascii

    $ready = $false
    for ($attempt = 0; $attempt -lt 60; $attempt++) {
        if ($process.HasExited) {
            throw "ConTix exited during startup with code $($process.ExitCode)."
        }
        try {
            $response = Invoke-WebRequest -Uri "$healthUrl/healthz" `
                -UseBasicParsing -TimeoutSec 5
            if ($response.StatusCode -eq 200) {
                $ready = $true
                break
            }
        }
        catch [System.Threading.Tasks.TaskCanceledException] {
            Start-Sleep -Milliseconds 500
        }
        catch [System.Net.WebException] {
            Start-Sleep -Milliseconds 500
        }
        Start-Sleep -Milliseconds 500
    }
    if (-not $ready) {
        throw "ConTix did not become healthy within 30 seconds."
    }

    Write-ConTixStep -Step 4 -Total 4 -Message 'ConTix is ready...'
    Write-Host "ConTix is available at $healthUrl"
    if ($OpenBrowser) {
        Start-Process $healthUrl
    }

    if (-not $Hidden) {
        Wait-Process -Id $process.Id
    }

    Write-ConTixSummary -Succeeded $true -Message "ConTix is running at '$healthUrl'."
}
catch {
    Write-ConTixSummary -Succeeded $false -Message $_.Exception.Message
    Write-Host 'Recent application log lines:'
    foreach ($line in Get-ConTixLastLogLines -LineCount 40) {
        Write-Host $line
    }
    Write-Host 'Suggested fix: run Install-ConTix.ps1 -Repair.'
    Write-Error $_.Exception.Message
    exit 1
}
finally {
    Remove-Item Env:\ConnectionStrings__DefaultConnection -ErrorAction SilentlyContinue
    Remove-Item Env:\ASPNETCORE_URLS -ErrorAction SilentlyContinue
    if ($null -ne $process -and $process.HasExited) {
        Remove-Item -LiteralPath $pidPath -Force -ErrorAction SilentlyContinue
    }
    Stop-Transcript -ErrorAction SilentlyContinue | Out-Null
}
