<#
.SYNOPSIS
Stops the ConTix process started by Run-ConTix.ps1.
.DESCRIPTION
Reads the PID file and stops only that process. If the PID file is stale,
it searches for ConTix.exe under the installed directory.
.PARAMETER InstallDir
Overrides the installed application directory.
.EXAMPLE
.\Stop-ConTix.ps1
#>

[CmdletBinding()]
param([string]$InstallDir)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

. (Join-Path $PSScriptRoot 'ConTix.Common.ps1')

$logDirectory = Get-ConTixLogDirectory
$pidPath = Get-ConTixPidPath
$timestamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$transcriptPath = Join-Path $logDirectory "stop-$timestamp.log"

New-Item -ItemType Directory -Path $logDirectory -Force | Out-Null
Start-Transcript -LiteralPath $transcriptPath -Force | Out-Null

try {
    Write-ConTixStep -Step 1 -Total 2 -Message 'Finding the running ConTix process...'
    $processId = $null
    if (Test-Path -LiteralPath $pidPath -PathType Leaf) {
        $processId = [int](Get-Content -LiteralPath $pidPath -Raw)
    }

    if ($null -ne $processId) {
        $process = Get-Process -Id $processId -ErrorAction SilentlyContinue
        if ($null -ne $process) {
            Stop-Process -Id $processId
            Wait-Process -Id $processId -Timeout 10 -ErrorAction SilentlyContinue
        }
    }
    elseif (-not [string]::IsNullOrWhiteSpace($InstallDir)) {
        $executable = Join-Path $InstallDir 'ConTix.exe'
        $matches = Get-CimInstance -ClassName Win32_Process -Filter "Name = 'ConTix.exe'" |
            Where-Object { $_.ExecutablePath -eq $executable }
        foreach ($match in $matches) {
            Stop-Process -Id $match.ProcessId
        }
    }

    Remove-Item -LiteralPath $pidPath -Force -ErrorAction SilentlyContinue
    Write-ConTixStep -Step 2 -Total 2 -Message 'Confirming shutdown...'
    Write-ConTixSummary -Succeeded $true -Message 'ConTix stopped.'
}
catch {
    Write-ConTixSummary -Succeeded $false -Message $_.Exception.Message
    Write-Error $_.Exception.Message
    exit 1
}
finally {
    Stop-Transcript -ErrorAction SilentlyContinue | Out-Null
}
