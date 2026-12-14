<#
.SYNOPSIS
Runs an unattended smoke test against an extracted ConTix package.
.DESCRIPTION
Installs into a temporary directory, prepares a throwaway database,
checks health and static assets, registers a customer, completes a
simulated checkout, signs in as the seeded admin, and verifies cleanup.
.PARAMETER PackageRoot
Extracted package directory containing ConTix.exe and scripts.
.PARAMETER InstallDir
Temporary installation directory.
.PARAMETER DataDirectory
Temporary per-user ConTix data directory.
.PARAMETER DatabaseName
Throwaway database name.
.PARAMETER AdminEmail
Administrator email used for the smoke test.
.PARAMETER AdminPassword
Administrator password as a SecureString.
.PARAMETER AdminFullName
Administrator full name.
.EXAMPLE
.\Test-ConTixRelease.ps1
#>

[CmdletBinding()]
param(
    [string]$PackageRoot,
    [string]$InstallDir,
    [string]$DataDirectory,
    [string]$DatabaseName,
    [string]$AdminEmail,
    [Security.SecureString]$AdminPassword,
    [string]$AdminFullName = 'ConTix Smoke Admin'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

. (Join-Path $PSScriptRoot 'ConTix.Common.ps1')

if ([string]::IsNullOrWhiteSpace($PackageRoot)) {
    $PackageRoot = Get-ConTixPackageRoot
}
if ([string]::IsNullOrWhiteSpace($InstallDir)) {
    $InstallDir = Join-Path $env:TEMP "ConTix-Smoke-Install-$([guid]::NewGuid().ToString('N'))"
}
if ([string]::IsNullOrWhiteSpace($DataDirectory)) {
    $DataDirectory = Join-Path $env:TEMP "ConTix-Smoke-Data-$([guid]::NewGuid().ToString('N'))"
}
if ([string]::IsNullOrWhiteSpace($DatabaseName)) {
    $DatabaseName = "ConTixSmoke_$([guid]::NewGuid().ToString('N'))"
}
if ([string]::IsNullOrWhiteSpace($AdminEmail)) {
    $AdminEmail = "smoke-admin-$([guid]::NewGuid().ToString('N'))@example.test"
}
if ($null -eq $AdminPassword) {
    $random = [guid]::NewGuid().ToString('N')
    $securePassword = ConvertTo-SecureString "ConTix!$random" -AsPlainText -Force
}
else {
    $securePassword = $AdminPassword
}

$originalDataDirectory = $env:CONTIX_DATA_DIRECTORY
$env:CONTIX_DATA_DIRECTORY = $DataDirectory
$logDirectory = Get-ConTixLogDirectory
$timestamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$transcriptPath = Join-Path $logDirectory "test-$timestamp.log"
$testResults = New-Object System.Collections.Generic.List[object]
$baseUrl = $null
$process = $null
$adminPasswordPlain = $null
$testSucceeded = $false
$transcriptStarted = $false

New-Item -ItemType Directory -Path $logDirectory -Force | Out-Null
Start-Transcript -LiteralPath $transcriptPath -Force | Out-Null
$transcriptStarted = $true

function Add-ConTixTestResult {
    param(
        [Parameter(Mandatory = $true)][string]$Name,
        [Parameter(Mandatory = $true)][bool]$Passed,
        [string]$Details
    )

    $result = if ($Passed) { 'PASS' } else { 'FAIL' }
    $testResults.Add([pscustomobject]@{
        Test = $Name
        Result = $result
        Details = $Details
    })
}

function Assert-ConTixTest {
    param(
        [Parameter(Mandatory = $true)][string]$Name,
        [Parameter(Mandatory = $true)][bool]$Condition,
        [string]$Details
    )

    if (-not $Condition) {
        Add-ConTixTestResult -Name $Name -Passed $false -Details $Details
        throw $Details
    }

    Add-ConTixTestResult -Name $Name -Passed $true -Details $Details
}

function Get-ConTixAntiForgeryToken {
    param([Parameter(Mandatory = $true)][string]$Html)

    $match = [regex]::Match(
        $Html,
        'name="__RequestVerificationToken"[^>]*value="([^"]+)"')
    if (-not $match.Success) {
        throw 'The anti-forgery token was not found.'
    }

    return $match.Groups[1].Value
}

function Invoke-ConTixRequest {
    param(
        [Parameter(Mandatory = $true)][string]$Uri,
        [Microsoft.PowerShell.Commands.WebRequestSession]$WebSession,
        [string]$SessionVariable,
        [Microsoft.PowerShell.Commands.WebRequestMethod]$Method = 'Get',
        [hashtable]$Body
    )

    $parameters = @{
        Uri = $Uri
        Method = $Method
        UseBasicParsing = $true
        TimeoutSec = 15
    }
    if ($null -ne $WebSession) {
        $parameters.WebSession = $WebSession
    }
    if ($null -ne $Body) {
        $parameters.Body = $Body
        $parameters.ContentType = 'application/x-www-form-urlencoded'
    }

    if (-not [string]::IsNullOrWhiteSpace($SessionVariable)) {
        $parameters.SessionVariable = $SessionVariable
        $response = Invoke-WebRequest @parameters
        $sessionObject = Get-Variable -Name $SessionVariable -ValueOnly
        Set-Variable -Scope 1 -Name $SessionVariable -Value $sessionObject
        return $response
    }

    return Invoke-WebRequest @parameters
}

function Test-ConTixDatabaseExists {
    param([Parameter(Mandatory = $true)][string]$Name)

    $connectionString = 'Server=(localdb)\MSSQLLocalDB;Database=master;Trusted_Connection=True;TrustServerCertificate=True'
    $connection = New-Object System.Data.SqlClient.SqlConnection($connectionString)
    $command = $connection.CreateCommand()
    $command.CommandText = 'SELECT COUNT(*) FROM sys.databases WHERE name = @name'
    $parameter = $command.Parameters.Add('@name', [Data.SqlDbType]::NVarChar, 128)
    $parameter.Value = $Name
    try {
        $connection.Open()
        return ([int]$command.ExecuteScalar()) -gt 0
    }
    finally {
        $connection.Dispose()
    }
}

function Remove-ConTixDatabase {
    param([Parameter(Mandatory = $true)][string]$Name)

    if (-not (Test-ConTixDatabaseExists -Name $Name)) {
        return
    }

    $connectionString = 'Server=(localdb)\MSSQLLocalDB;Database=master;Trusted_Connection=True;TrustServerCertificate=True'
    $connection = New-Object System.Data.SqlClient.SqlConnection($connectionString)
    $command = $connection.CreateCommand()
    $escapedName = $Name.Replace(']', ']]')
    $command.CommandText = "ALTER DATABASE [$escapedName] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$escapedName];"
    try {
        $connection.Open()
        $command.ExecuteNonQuery() | Out-Null
    }
    finally {
        $connection.Dispose()
    }
}

try {
    Write-ConTixStep -Step 1 -Total 8 -Message 'Preparing temporary smoke-test directories...'
    New-Item -ItemType Directory -Path $InstallDir -Force | Out-Null
    New-Item -ItemType Directory -Path $DataDirectory -Force | Out-Null

    Write-ConTixStep -Step 2 -Total 8 -Message 'Installing ConTix with LocalDB...'
    $installer = Join-Path $PackageRoot 'scripts\windows\Install-ConTix.ps1'
    if (-not (Test-Path -LiteralPath $installer -PathType Leaf)) {
        throw "The package is missing '$installer'."
    }
    & $installer -Silent -SkipAdmin -NoLaunch -InstallDir $InstallDir -ResetConfig
    if ($LASTEXITCODE -ne 0) {
        throw 'The first installer pass failed.'
    }

    Write-ConTixStep -Step 3 -Total 8 -Message 'Resetting to the throwaway database...'
    $connectionString = "Server=(localdb)\MSSQLLocalDB;Database=$DatabaseName;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
    $adminPasswordPlain = ConvertFrom-ConTixSecureString -SecureString $securePassword
    & $installer -Silent -ConnectionString $connectionString `
        -InstallDir $InstallDir -AdminEmail $AdminEmail `
        -AdminPassword $securePassword -AdminFullName $AdminFullName `
        -InstallDemoData -NoLaunch -ResetConfig
    if ($LASTEXITCODE -ne 0) {
        throw 'The throwaway database installer pass failed.'
    }

    Write-ConTixStep -Step 4 -Total 8 -Message 'Starting ConTix and checking health...'
    $runScript = Join-Path $InstallDir 'scripts\windows\Run-ConTix.ps1'
    & $runScript -Hidden
    if ($LASTEXITCODE -ne 0) {
        throw 'Run-ConTix.ps1 failed.'
    }
    $config = Get-ConTixConfig
    $port = Get-ConTixPortFromUrl -Url (Get-ConTixConfiguredUrl -Config $config)
    $baseUrl = "http://127.0.0.1:$port"
    $health = Invoke-ConTixRequest -Uri "$baseUrl/healthz"
    Assert-ConTixTest -Name 'healthz' -Condition ($health.StatusCode -eq 200) `
        -Details '/healthz returned 200.'

    Write-ConTixStep -Step 5 -Total 8 -Message 'Checking root and static assets...'
    $root = Invoke-ConTixRequest -Uri "$baseUrl/"
    Assert-ConTixTest -Name 'root' -Condition ($root.StatusCode -eq 200) `
        -Details '/ returned 200.'
    $css = Invoke-ConTixRequest -Uri "$baseUrl/css/site.css"
    Assert-ConTixTest -Name 'static-css' -Condition ($css.StatusCode -eq 200) `
        -Details '/css/site.css returned 200.'
    $register = Invoke-ConTixRequest -Uri "$baseUrl/Account/Register"
    Assert-ConTixTest -Name 'register-page' -Condition ($register.StatusCode -eq 200) `
        -Details '/Account/Register rendered.'
    $adminLogin = Invoke-ConTixRequest -Uri "$baseUrl/Admin/Login"
    Assert-ConTixTest -Name 'admin-login-page' -Condition ($adminLogin.StatusCode -eq 200) `
        -Details '/Admin/Login rendered.'

    Write-ConTixStep -Step 6 -Total 8 -Message 'Registering and checking out as a customer...'
    $customerSession = $null
    $registerPage = Invoke-ConTixRequest -Uri "$baseUrl/Account/Register" `
        -SessionVariable 'customerSession'
    $customerSession = Get-Variable -Name customerSession -ValueOnly
    $customerEmail = "smoke-customer-$([guid]::NewGuid().ToString('N'))@example.test"
    $customerPassword = "ConTix!$([guid]::NewGuid().ToString('N'))"
    $registerToken = Get-ConTixAntiForgeryToken -Html $registerPage.Content
    $registerResponse = Invoke-ConTixRequest -Uri "$baseUrl/Account/Register" `
        -WebSession $customerSession -Method Post -Body @{
            __RequestVerificationToken = $registerToken
            FullName = 'ConTix Smoke Customer'
            Email = $customerEmail
            Password = $customerPassword
            ConfirmPassword = $customerPassword
        }
    Assert-ConTixTest -Name 'customer-register' -Condition ($registerResponse.StatusCode -eq 200) `
        -Details 'Customer registration completed.'

    $details = Invoke-ConTixRequest -Uri "$baseUrl/Concerts/Details/1" `
        -WebSession $customerSession
    $categoryMatch = [regex]::Match(
        $details.Content,
        'name="ticketCategoryId"[^>]*value="([0-9]+)"')
    Assert-ConTixTest -Name 'demo-category' -Condition $categoryMatch.Success `
        -Details 'A demo ticket category was found.'
    $detailsToken = Get-ConTixAntiForgeryToken -Html $details.Content
    $cartResponse = Invoke-ConTixRequest -Uri "$baseUrl/Cart/Add" `
        -WebSession $customerSession -Method Post -Body @{
            __RequestVerificationToken = $detailsToken
            ticketCategoryId = $categoryMatch.Groups[1].Value
            quantity = '1'
        }
    Assert-ConTixTest -Name 'cart-add' -Condition ($cartResponse.StatusCode -eq 200) `
        -Details 'A ticket was added to the cart.'

    $checkoutPage = Invoke-ConTixRequest -Uri "$baseUrl/Cart/Checkout" `
        -WebSession $customerSession
    $checkoutToken = Get-ConTixAntiForgeryToken -Html $checkoutPage.Content
    $checkoutResponse = Invoke-ConTixRequest -Uri "$baseUrl/Cart/Checkout" `
        -WebSession $customerSession -Method Post -Body @{
            __RequestVerificationToken = $checkoutToken
            BuyerName = 'ConTix Smoke Customer'
            BuyerEmail = $customerEmail
        }
    Assert-ConTixTest -Name 'checkout-details' -Condition ($checkoutResponse.StatusCode -eq 200) `
        -Details 'Buyer details created an inventory hold.'

    $paymentIdMatch = [regex]::Match(
        $checkoutResponse.Content,
        'name="id"[^>]*value="([0-9]+)"')
    $paymentKeyMatch = [regex]::Match(
        $checkoutResponse.Content,
        'name="idempotencyKey"[^>]*value="([0-9A-Za-z]+)"')
    Assert-ConTixTest -Name 'payment-page' `
        -Condition ($paymentIdMatch.Success -and $paymentKeyMatch.Success) `
        -Details 'The payment page contains the order id and idempotency key.'
    $paymentToken = Get-ConTixAntiForgeryToken -Html $checkoutResponse.Content
    $paymentResponse = Invoke-ConTixRequest -Uri "$baseUrl/Cart/Pay" `
        -WebSession $customerSession -Method Post -Body @{
            __RequestVerificationToken = $paymentToken
            id = $paymentIdMatch.Groups[1].Value
            method = 'Test card'
            testCardNumber = '4242 4242 4242 4242'
            idempotencyKey = $paymentKeyMatch.Groups[1].Value
        }
    Assert-ConTixTest -Name 'payment-success' -Condition ($paymentResponse.StatusCode -eq 200) `
        -Details 'The documented success test card confirmed the order.'

    $walletPage = Invoke-ConTixRequest -Uri "$baseUrl/Tickets" `
        -WebSession $customerSession
    Assert-ConTixTest -Name 'ticket-wallet' -Condition ($walletPage.StatusCode -eq 200) `
        -Details 'The customer ticket wallet rendered.'
    $ticketDetails = Invoke-ConTixRequest -Uri "$baseUrl/Tickets/Details/1" `
        -WebSession $customerSession
    $ticketCodeMatch = [regex]::Match(
        $ticketDetails.Content,
        '<code>([A-Z0-9]+)</code>')
    Assert-ConTixTest -Name 'ticket-detail' -Condition $ticketCodeMatch.Success `
        -Details 'The ticket detail page contains a ticket code.'
    $qrResponse = Invoke-ConTixRequest -Uri "$baseUrl/Tickets/Qr/1" `
        -WebSession $customerSession
    Assert-ConTixTest -Name 'ticket-qr' -Condition ($qrResponse.StatusCode -eq 200) `
        -Details 'The local QR code endpoint returned 200.'
    $pdfResponse = Invoke-ConTixRequest -Uri "$baseUrl/Tickets/Pdf/1" `
        -WebSession $customerSession
    Assert-ConTixTest -Name 'ticket-pdf' -Condition ($pdfResponse.StatusCode -eq 200) `
        -Details 'The local PDF ticket endpoint returned 200.'
    $calendarResponse = Invoke-ConTixRequest -Uri "$baseUrl/Tickets/Calendar/1" `
        -WebSession $customerSession
    Assert-ConTixTest -Name 'ticket-calendar' -Condition ($calendarResponse.StatusCode -eq 200) `
        -Details 'The calendar endpoint returned 200.'

    Write-ConTixStep -Step 7 -Total 8 -Message 'Signing in as the seeded administrator...'
    $adminSession = $null
    $adminLoginPage = Invoke-ConTixRequest -Uri "$baseUrl/Admin/Login" `
        -SessionVariable 'adminSession'
    $adminSession = Get-Variable -Name adminSession -ValueOnly
    $adminToken = Get-ConTixAntiForgeryToken -Html $adminLoginPage.Content
    $adminResponse = Invoke-ConTixRequest -Uri "$baseUrl/Admin/Login" `
        -WebSession $adminSession -Method Post -Body @{
            __RequestVerificationToken = $adminToken
            Email = $AdminEmail
            Password = $adminPasswordPlain
            RememberMe = 'false'
        }
    Assert-ConTixTest -Name 'admin-login' -Condition ($adminResponse.StatusCode -eq 200) `
        -Details 'The seeded administrator signed in.'
    $adminPage = Invoke-ConTixRequest -Uri "$baseUrl/Admin" -WebSession $adminSession
    Assert-ConTixTest -Name 'admin-page' -Condition ($adminPage.StatusCode -eq 200) `
        -Details 'The Administrator dashboard rendered.'

    $checkInPage = Invoke-ConTixRequest -Uri "$baseUrl/CheckIn" `
        -WebSession $adminSession
    $checkInToken = Get-ConTixAntiForgeryToken -Html $checkInPage.Content
    $checkInResponse = Invoke-ConTixRequest -Uri "$baseUrl/CheckIn" `
        -WebSession $adminSession -Method Post -Body @{
            __RequestVerificationToken = $checkInToken
            Code = $ticketCodeMatch.Groups[1].Value
        }
    Assert-ConTixTest -Name 'gate-check-in' `
        -Condition ($checkInResponse.StatusCode -eq 200 -and
            $checkInResponse.Content.Contains('Valid')) `
        -Details 'The administrator checked in the ticket.'

    $outboxPage = Invoke-ConTixRequest -Uri "$baseUrl/Outbox" `
        -WebSession $adminSession
    Assert-ConTixTest -Name 'admin-outbox' -Condition ($outboxPage.StatusCode -eq 200) `
        -Details 'The simulated email outbox rendered.'

    Write-ConTixStep -Step 8 -Total 8 -Message 'Stopping, uninstalling, and confirming cleanup...'
    $stopScript = Join-Path $InstallDir 'scripts\windows\Stop-ConTix.ps1'
    & $stopScript -InstallDir $InstallDir
    Stop-Transcript -ErrorAction SilentlyContinue | Out-Null
    $transcriptStarted = $false
    $uninstallScript = Join-Path $InstallDir 'scripts\windows\Uninstall-ConTix.ps1'
    & $uninstallScript -RemoveData -ConfirmRemoveData 'DELETE' -InstallDir $InstallDir
    Remove-ConTixDatabase -Name 'ConTix'
    Assert-ConTixTest -Name 'install-directory-cleanup' `
        -Condition (-not (Test-Path -LiteralPath $InstallDir)) `
        -Details 'The temporary install directory was removed.'
    Assert-ConTixTest -Name 'data-directory-cleanup' `
        -Condition (-not (Test-Path -LiteralPath $DataDirectory)) `
        -Details 'The temporary data directory was removed.'
    Assert-ConTixTest -Name 'database-cleanup' `
        -Condition (-not (Test-ConTixDatabaseExists -Name $DatabaseName)) `
        -Details 'The throwaway database was dropped.'
    Assert-ConTixTest -Name 'default-database-cleanup' `
        -Condition (-not (Test-ConTixDatabaseExists -Name 'ConTix')) `
        -Details 'The default database from the LocalDB setup pass was dropped.'

    $testResults | Format-Table -AutoSize
    $failed = @($testResults | Where-Object { $_.Result -eq 'FAIL' }).Count
    if ($failed -gt 0) {
        throw "$failed smoke test assertion(s) failed."
    }
    $testSucceeded = $true
    Write-ConTixSummary -Succeeded $true -Message 'ConTix release smoke test passed.'
}
catch {
    $testResults | Format-Table -AutoSize
    Write-ConTixSummary -Succeeded $false -Message $_.Exception.Message
    Write-Error $_.Exception.Message
    exit 1
}
finally {
    $adminPasswordPlain = $null
    if ($transcriptStarted) {
        Stop-Transcript -ErrorAction SilentlyContinue | Out-Null
    }

    if (-not $testSucceeded -and (Test-Path -LiteralPath $InstallDir)) {
        $stopScript = Join-Path $InstallDir 'scripts\windows\Stop-ConTix.ps1'
        if (Test-Path -LiteralPath $stopScript -PathType Leaf) {
            & $stopScript -InstallDir $InstallDir
        }
    }
    Remove-ConTixDatabase -Name 'ConTix'
    Remove-ConTixDatabase -Name $DatabaseName

    if ($null -ne $originalDataDirectory) {
        $env:CONTIX_DATA_DIRECTORY = $originalDataDirectory
    }
    else {
        Remove-Item Env:\CONTIX_DATA_DIRECTORY -ErrorAction SilentlyContinue
    }
}
