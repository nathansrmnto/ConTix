<#
.SYNOPSIS
Installs ConTix and prepares its database with no manual SQL setup.
.DESCRIPTION
Validates the release package, detects or installs SQL Server LocalDB,
creates the database, applies migrations, creates shortcuts, and launches
the application. It supports unattended installation and repair.
.PARAMETER Silent
Disables prompts. Required admin input must be supplied or -SkipAdmin used.
.PARAMETER Repair
Re-runs checks, database migration, and shortcut registration.
.PARAMETER NoLaunch
Installs and prepares the database without opening the browser.
.PARAMETER ConnectionString
Uses an external SQL Server connection string instead of LocalDB.
.PARAMETER Port
Sets the local HTTP port. The default is 5000.
.PARAMETER InstallDir
Overrides the per-user installation directory.
.PARAMETER SkipAdmin
Does not create or update an administrator account.
.PARAMETER AdminEmail
Administrator email for unattended setup.
.PARAMETER AdminPassword
Administrator password as a SecureString.
.PARAMETER AdminFullName
Administrator full name.
.PARAMETER InstallDemoData
Seeds the sample concert and ticket categories.
.PARAMETER ResetConfig
Replaces the existing per-user configuration.
.PARAMETER Force
Allows installing a version older than the installed version.
.PARAMETER DesktopShortcut
Creates a desktop shortcut in addition to Start Menu shortcuts.
.PARAMETER ConnectionStringFromEnvironment
Reads the external SQL Server connection string from CONTIX_UI_CONNECTION_STRING.
.PARAMETER AdminPasswordFromEnvironment
Reads administrator values from CONTIX_UI_ADMIN_EMAIL,
CONTIX_UI_ADMIN_PASSWORD, and CONTIX_UI_ADMIN_FULL_NAME.
.EXAMPLE
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Install-ConTix.ps1
.EXAMPLE
.\Install-ConTix.ps1 -Silent -SkipAdmin -NoLaunch
#>

[CmdletBinding()]
param(
    [switch]$Silent,
    [switch]$Repair,
    [switch]$NoLaunch,
    [string]$ConnectionString,
    [int]$Port = 5000,
    [string]$InstallDir,
    [switch]$SkipAdmin,
    [string]$AdminEmail,
    [Security.SecureString]$AdminPassword,
    [string]$AdminFullName,
    [switch]$InstallDemoData,
    [switch]$ResetConfig,
    [switch]$Force,
    [switch]$DesktopShortcut,
    [switch]$ConnectionStringFromEnvironment,
    [switch]$AdminPasswordFromEnvironment
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

. (Join-Path $PSScriptRoot 'ConTix.Common.ps1')

$packageRoot = Get-ConTixPackageRoot
$dataDirectory = Get-ConTixDataDirectory
$logDirectory = Get-ConTixLogDirectory
$configPath = Get-ConTixConfigPath
$timestamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$transcriptPath = Join-Path $logDirectory "install-$timestamp.log"
$adminPasswordPlain = $null
$adminEmailValue = $null
$adminFullNameValue = $null
$connectionStringValue = $null
$portWasSpecified = $PSBoundParameters.ContainsKey('Port')

New-Item -ItemType Directory -Path $logDirectory -Force | Out-Null
Start-Transcript -LiteralPath $transcriptPath -Force | Out-Null

try {
    Write-ConTixStep -Step 1 -Total 7 -Message 'Checking prerequisites...'
    if (Get-Command Unblock-File -ErrorAction SilentlyContinue) {
        Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.ps1' |
            Unblock-File -ErrorAction Stop
    }

    if ([Environment]::OSVersion.Version.Major -lt 10 -or
        [Environment]::Is64BitOperatingSystem -eq $false) {
        throw 'ConTix requires a 64-bit Windows 10 or Windows 11 system.'
    }

    $executable = Join-Path $packageRoot 'ConTix.exe'
    if (-not (Test-Path -LiteralPath $executable -PathType Leaf)) {
        throw "ConTix.exe was not found in '$packageRoot'. Extract the complete release ZIP before installing."
    }

    if ([string]::IsNullOrWhiteSpace($InstallDir)) {
        $InstallDir = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Programs\ConTix'
    }
    $InstallDir = [IO.Path]::GetFullPath($InstallDir)
    $driveLetter = $InstallDir.Substring(0, 1)
    $drive = Get-PSDrive -Name $driveLetter -ErrorAction Stop
    if ($drive.Free -lt 1GB) {
        throw "Less than 1 GB is available on the drive containing '$InstallDir'."
    }

    $packageVersion = Get-ConTixVersion -PackageRoot $packageRoot
    $installedVersionPath = Join-Path $InstallDir 'VERSION.txt'
    $installedVersion = $null
    if (Test-Path -LiteralPath $installedVersionPath -PathType Leaf) {
        $installedVersion = (Get-Content -LiteralPath $installedVersionPath -Raw).Trim()
    }
    if (-not [string]::IsNullOrWhiteSpace($installedVersion)) {
        $comparison = Compare-ConTixVersions -Left $packageVersion -Right $installedVersion
        if ($comparison -lt 0 -and -not $Force) {
            throw "Refusing to downgrade from $installedVersion to $packageVersion. Use -Force to override."
        }
        if ($comparison -gt 0) {
            Write-Host "Upgrading $installedVersion -> $packageVersion"
        }
        elseif ($comparison -eq 0) {
            Write-Host "Repairing $packageVersion"
        }
    }

    Write-ConTixStep -Step 2 -Total 7 -Message 'Resolving SQL Server configuration...'
    $existingConfig = Get-ConTixConfig
    $existingConnectionString = $null
    $existingUrl = $null
    if ($null -ne $existingConfig) {
        $existingConnectionString = Get-ConTixConnectionString -Config $existingConfig
        $existingUrl = Get-ConTixConfiguredUrl -Config $existingConfig
    }

    if ($null -ne $existingConfig -and -not $ResetConfig) {
        if (-not [string]::IsNullOrWhiteSpace($ConnectionString)) {
            throw 'Existing configuration found. Use -ResetConfig to replace it with a new connection string.'
        }
        if ($portWasSpecified) {
            throw 'Existing configuration found. Use -ResetConfig to change its port.'
        }
        if ($InstallDemoData) {
            throw 'Existing configuration found. Use -ResetConfig to enable demo data.'
        }
        if ([string]::IsNullOrWhiteSpace($existingConnectionString)) {
            throw "The existing configuration at '$configPath' has no DefaultConnection."
        }
        $connectionStringValue = $existingConnectionString
        $Port = Get-ConTixPortFromUrl -Url $existingUrl
    }
    elseif ($ConnectionStringFromEnvironment) {
        $connectionStringValue = $env:CONTIX_UI_CONNECTION_STRING
        if ([string]::IsNullOrWhiteSpace($connectionStringValue)) {
            throw 'CONTIX_UI_CONNECTION_STRING is missing.'
        }
    }
    elseif (-not [string]::IsNullOrWhiteSpace($ConnectionString)) {
        $connectionStringValue = $ConnectionString
    }
    else {
        $localDbExecutable = Get-ConTixSqlLocalDbExecutable
        if ($null -eq $localDbExecutable) {
            Write-Host 'SQL Server LocalDB was not found. Attempting the verified Microsoft SQL Server Express package.'
            $winget = Get-Command 'winget.exe' -CommandType Application -ErrorAction SilentlyContinue
            if ($null -ne $winget) {
                $wingetArguments = @(
                    'install',
                    '--id', 'Microsoft.SQLServer.2022.Express',
                    '--exact',
                    '--silent',
                    '--accept-package-agreements',
                    '--accept-source-agreements'
                )
                $wingetProcess = Start-Process -FilePath $winget.Source `
                    -ArgumentList $wingetArguments `
                    -Verb RunAs -Wait -PassThru
                if ($wingetProcess.ExitCode -ne 0) {
                    Write-Host "winget exited with code $($wingetProcess.ExitCode). Trying the official installer fallback."
                }
            }

            $localDbExecutable = Get-ConTixSqlLocalDbExecutable
            if ($null -eq $localDbExecutable) {
                $installerPath = Join-Path $env:TEMP 'SQL2022-SSEI-Expr.exe'
                $installerUrl = 'https://download.microsoft.com/download/29654887-7cde-4397-bba3-d7f087970845/SQL2022-SSEI-Expr.exe'
                Write-Host 'Downloading the verified official SQL Server Express installer.'
                Invoke-WebRequest -Uri $installerUrl -OutFile $installerPath -UseBasicParsing
                $installerProcess = Start-Process -FilePath $installerPath -Verb RunAs -Wait -PassThru
                if ($installerProcess.ExitCode -ne 0) {
                    throw "The SQL Server Express installer exited with code $($installerProcess.ExitCode)."
                }
                $localDbExecutable = Get-ConTixSqlLocalDbExecutable
            }

            if ($null -eq $localDbExecutable) {
                throw 'LocalDB is still unavailable. Install SQL Server Express LocalDB from the official Microsoft download, then rerun Install-ConTix.ps1 -Repair.'
            }
        }

        Write-Host 'Creating or starting the MSSQLLocalDB instance.'
        $infoOutput = & $localDbExecutable info MSSQLLocalDB 2>&1
        if ($LASTEXITCODE -ne 0) {
            Invoke-ConTixSqlLocalDb -Executable $localDbExecutable -Arguments @('create', 'MSSQLLocalDB')
        }
        Invoke-ConTixSqlLocalDb -Executable $localDbExecutable -Arguments @('start', 'MSSQLLocalDB')
        $connectionStringValue = 'Server=(localdb)\MSSQLLocalDB;Database=ConTix;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true'
    }

    Write-ConTixStep -Step 3 -Total 7 -Message 'Preparing administrator configuration...'
    if ($SkipAdmin) {
        $adminEmailValue = $null
        $adminPasswordPlain = $null
        $adminFullNameValue = $null
    }
    elseif ($Silent -and $AdminPasswordFromEnvironment) {
        $adminEmailValue = $env:CONTIX_UI_ADMIN_EMAIL
        $adminPasswordPlain = $env:CONTIX_UI_ADMIN_PASSWORD
        $adminFullNameValue = $env:CONTIX_UI_ADMIN_FULL_NAME
        if ([string]::IsNullOrWhiteSpace($adminEmailValue) -or
            [string]::IsNullOrWhiteSpace($adminPasswordPlain) -or
            [string]::IsNullOrWhiteSpace($adminFullNameValue)) {
            throw 'The UI administrator environment values are incomplete.'
        }
    }
    elseif ($Silent) {
        if ([string]::IsNullOrWhiteSpace($AdminEmail) -or
            $null -eq $AdminPassword -or
            [string]::IsNullOrWhiteSpace($AdminFullName)) {
            throw 'Silent install requires -AdminEmail, -AdminPassword, and -AdminFullName, or -SkipAdmin.'
        }
        $adminEmailValue = $AdminEmail
        $adminPasswordPlain = ConvertFrom-ConTixSecureString -SecureString $AdminPassword
        $adminFullNameValue = $AdminFullName
    }
    else {
        $adminEmailValue = $AdminEmail
        if ([string]::IsNullOrWhiteSpace($adminEmailValue)) {
            $adminEmailValue = Read-Host 'Administrator email (leave blank to skip)'
        }
        if (-not [string]::IsNullOrWhiteSpace($adminEmailValue)) {
            if ($null -ne $AdminPassword) {
                $adminPasswordPlain = ConvertFrom-ConTixSecureString -SecureString $AdminPassword
            }
            else {
                $firstPassword = Read-Host 'Administrator password' -AsSecureString
                $confirmedPassword = Read-Host 'Confirm administrator password' -AsSecureString
                $firstPlain = ConvertFrom-ConTixSecureString -SecureString $firstPassword
                $confirmedPlain = ConvertFrom-ConTixSecureString -SecureString $confirmedPassword
                if ($firstPlain -cne $confirmedPlain) {
                    throw 'The administrator passwords do not match.'
                }
                $adminPasswordPlain = $firstPlain
            }
            $adminFullNameValue = $AdminFullName
            if ([string]::IsNullOrWhiteSpace($adminFullNameValue)) {
                $adminFullNameValue = Read-Host 'Administrator full name'
            }
        }
    }

    if (-not [string]::IsNullOrWhiteSpace($adminEmailValue)) {
        try {
            $null = [mailaddress]$adminEmailValue
        }
        catch {
            throw "The administrator email '$adminEmailValue' is invalid."
        }
        if (-not (Test-ConTixPassword -Password $adminPasswordPlain)) {
            throw 'The administrator password must be at least 8 characters and include uppercase, lowercase, a digit, and a non-alphanumeric character.'
        }
        if ([string]::IsNullOrWhiteSpace($adminFullNameValue)) {
            throw 'An administrator full name is required.'
        }
    }

    if (-not $Silent -and -not $SkipAdmin -and
        -not $PSBoundParameters.ContainsKey('InstallDemoData')) {
        $demoAnswer = Read-Host 'Install the sample concert? [y/N]'
        if ($demoAnswer -match '^(y|yes)$') {
            $InstallDemoData = $true
        }
    }

    Write-ConTixStep -Step 4 -Total 7 -Message 'Writing per-user configuration...'
    if ($null -eq $existingConfig -or $ResetConfig) {
        New-Item -ItemType Directory -Path $dataDirectory -Force | Out-Null
        $configObject = @{
            ConnectionStrings = @{
                DefaultConnection = $connectionStringValue
            }
            Urls = "http://127.0.0.1:$Port"
            Database = @{
                AutoMigrate = $true
            }
            Seed = @{
                DemoData = [bool]$InstallDemoData
            }
        }
        $configObject |
            ConvertTo-Json -Depth 5 |
            Set-Content -LiteralPath $configPath -Encoding UTF8
    }

    Write-ConTixStep -Step 5 -Total 7 -Message 'Copying application files...'
    $stopScript = Join-Path $InstallDir 'scripts\windows\Stop-ConTix.ps1'
    if (Test-Path -LiteralPath $stopScript -PathType Leaf) {
        & $stopScript -InstallDir $InstallDir
    }
    New-Item -ItemType Directory -Path $InstallDir -Force | Out-Null
    $copySucceeded = $false
    for ($copyAttempt = 1; $copyAttempt -le 10; $copyAttempt++) {
        try {
            Copy-Item -Path (Join-Path $packageRoot '*') `
                -Destination $InstallDir -Recurse -Force
            $copySucceeded = $true
            break
        }
        catch [System.IO.IOException] {
            if ($copyAttempt -eq 10) {
                throw
            }
            Start-Sleep -Seconds 1
        }
    }
    if (-not $copySucceeded) {
        throw 'Application files could not be copied.'
    }

    Write-ConTixStep -Step 6 -Total 7 -Message 'Applying database migrations...'
    $executable = Join-Path $InstallDir 'ConTix.exe'
    $env:ConnectionStrings__DefaultConnection = $connectionStringValue
    $env:ASPNETCORE_URLS = "http://127.0.0.1:$Port"
    if ($InstallDemoData) {
        $env:Seed__DemoData = 'true'
    }
    if (-not [string]::IsNullOrWhiteSpace($adminEmailValue)) {
        $env:SeedAdmin__Email = $adminEmailValue
        $env:SeedAdmin__Password = $adminPasswordPlain
        $env:SeedAdmin__FullName = $adminFullNameValue
    }
    try {
        & $executable --migrate-only
        if ($LASTEXITCODE -ne 0) {
            throw "ConTix migration exited with code $LASTEXITCODE."
        }
    }
    finally {
        Remove-Item Env:\ConnectionStrings__DefaultConnection -ErrorAction SilentlyContinue
        Remove-Item Env:\ASPNETCORE_URLS -ErrorAction SilentlyContinue
        Remove-Item Env:\Seed__DemoData -ErrorAction SilentlyContinue
        Remove-Item Env:\SeedAdmin__Email -ErrorAction SilentlyContinue
        Remove-Item Env:\SeedAdmin__Password -ErrorAction SilentlyContinue
        Remove-Item Env:\SeedAdmin__FullName -ErrorAction SilentlyContinue
        Remove-Item Env:\CONTIX_UI_CONNECTION_STRING -ErrorAction SilentlyContinue
        Remove-Item Env:\CONTIX_UI_ADMIN_EMAIL -ErrorAction SilentlyContinue
        Remove-Item Env:\CONTIX_UI_ADMIN_PASSWORD -ErrorAction SilentlyContinue
        Remove-Item Env:\CONTIX_UI_ADMIN_FULL_NAME -ErrorAction SilentlyContinue
        $adminPasswordPlain = $null
    }

    Write-ConTixStep -Step 7 -Total 7 -Message 'Creating shortcuts and registering uninstall...'
    $shell = New-Object -ComObject WScript.Shell
    $startMenuFolder = Join-Path ([Environment]::GetFolderPath('Programs')) 'ConTix'
    New-Item -ItemType Directory -Path $startMenuFolder -Force | Out-Null
    $shortcutTargets = @{
        'ConTix.lnk' = @{
            Script = 'Run-ConTix.ps1'
            Arguments = '-OpenBrowser'
        }
        'Stop ConTix.lnk' = @{
            Script = 'Stop-ConTix.ps1'
            Arguments = ''
        }
        'Uninstall ConTix.lnk' = @{
            Script = 'Uninstall-ConTix.ps1'
            Arguments = ''
        }
    }
    foreach ($shortcutName in $shortcutTargets.Keys) {
        $target = $shortcutTargets[$shortcutName]
        $shortcutPath = Join-Path $startMenuFolder $shortcutName
        $shortcut = $shell.CreateShortcut($shortcutPath)
        $shortcut.TargetPath = Join-Path $env:WINDIR 'System32\WindowsPowerShell\v1.0\powershell.exe'
        $shortcut.Arguments = "-NoProfile -ExecutionPolicy Bypass -File `"$InstallDir\scripts\windows\$($target.Script)`" $($target.Arguments)"
        $shortcut.WorkingDirectory = $InstallDir
        $shortcut.IconLocation = "$InstallDir\ConTix.exe,0"
        $shortcut.Save()
    }
    if ($DesktopShortcut) {
        $desktopShortcut = $shell.CreateShortcut(
            (Join-Path ([Environment]::GetFolderPath('Desktop')) 'ConTix.lnk'))
        $desktopShortcut.TargetPath = Join-Path $env:WINDIR 'System32\WindowsPowerShell\v1.0\powershell.exe'
        $desktopShortcut.Arguments = "-NoProfile -ExecutionPolicy Bypass -File `"$InstallDir\scripts\windows\Run-ConTix.ps1`" -OpenBrowser"
        $desktopShortcut.WorkingDirectory = $InstallDir
        $desktopShortcut.IconLocation = "$InstallDir\ConTix.exe,0"
        $desktopShortcut.Save()
    }

    $uninstallKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\ConTix'
    New-Item -Path $uninstallKey -Force | Out-Null
    Set-ItemProperty -LiteralPath $uninstallKey -Name 'DisplayName' -Value 'ConTix'
    Set-ItemProperty -LiteralPath $uninstallKey -Name 'DisplayVersion' -Value $packageVersion
    Set-ItemProperty -LiteralPath $uninstallKey -Name 'Publisher' -Value 'nathansrmnto'
    Set-ItemProperty -LiteralPath $uninstallKey -Name 'InstallLocation' -Value $InstallDir
    Set-ItemProperty -LiteralPath $uninstallKey -Name 'UninstallString' `
        -Value "powershell.exe -NoProfile -ExecutionPolicy Bypass -File `"$InstallDir\scripts\windows\Uninstall-ConTix.ps1`""
    Set-ItemProperty -LiteralPath $uninstallKey -Name 'NoModify' -Value 1
    Set-ItemProperty -LiteralPath $uninstallKey -Name 'NoRepair' -Value 1

    if (-not $NoLaunch) {
        & (Join-Path $InstallDir 'scripts\windows\Run-ConTix.ps1') -OpenBrowser
        if ($LASTEXITCODE -ne 0) {
            throw 'ConTix launched but the health check failed.'
        }
    }

    Write-ConTixSummary -Succeeded $true `
        -Message "ConTix $packageVersion installed to '$InstallDir'. Logs: '$logDirectory'."
}
catch {
    Write-ConTixSummary -Succeeded $false -Message $_.Exception.Message
    Write-Error $_.Exception.Message
    exit 1
}
finally {
    Remove-Item Env:\ConnectionStrings__DefaultConnection -ErrorAction SilentlyContinue
    Remove-Item Env:\ASPNETCORE_URLS -ErrorAction SilentlyContinue
    Remove-Item Env:\Seed__DemoData -ErrorAction SilentlyContinue
    Remove-Item Env:\SeedAdmin__Email -ErrorAction SilentlyContinue
    Remove-Item Env:\SeedAdmin__Password -ErrorAction SilentlyContinue
    Remove-Item Env:\SeedAdmin__FullName -ErrorAction SilentlyContinue
    $adminPasswordPlain = $null
    Stop-Transcript -ErrorAction SilentlyContinue | Out-Null
}
