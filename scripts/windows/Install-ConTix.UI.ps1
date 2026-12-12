<#
.SYNOPSIS
Opens the ConTix Windows installer wizard.
.DESCRIPTION
Collects administrator and installation options in a Windows Forms UI,
then invokes Install-ConTix.ps1 silently. Passwords and connection strings
are passed through process-scoped environment variables and are never
written to the command line or a log.
.EXAMPLE
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Install-ConTix.UI.ps1
#>

[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

. (Join-Path $PSScriptRoot 'ConTix.Common.ps1')

Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing

$installerScript = Join-Path $PSScriptRoot 'Install-ConTix.ps1'
if (-not (Test-Path -LiteralPath $installerScript -PathType Leaf)) {
    throw "Install-ConTix.ps1 was not found in '$PSScriptRoot'."
}

$form = New-Object System.Windows.Forms.Form
$form.Text = 'ConTix Installer'
$form.Size = New-Object System.Drawing.Size(680, 650)
$form.StartPosition = 'CenterScreen'
$form.FormBorderStyle = 'FixedDialog'
$form.MaximizeBox = $false
$form.MinimizeBox = $false
$form.Font = New-Object System.Drawing.Font('Segoe UI', 9)

$title = New-Object System.Windows.Forms.Label
$title.Text = 'Install ConTix'
$title.Font = New-Object System.Drawing.Font('Segoe UI', 16, [Drawing.FontStyle]::Bold)
$title.Location = New-Object System.Drawing.Point(24, 18)
$title.AutoSize = $true
$form.Controls.Add($title)

$description = New-Object System.Windows.Forms.Label
$description.Text = 'The installer creates the database, applies migrations, and adds Start Menu shortcuts.'
$description.Location = New-Object System.Drawing.Point(26, 52)
$description.Size = New-Object System.Drawing.Size(620, 34)
$form.Controls.Add($description)

$databaseGroup = New-Object System.Windows.Forms.GroupBox
$databaseGroup.Text = 'Database'
$databaseGroup.Location = New-Object System.Drawing.Point(24, 92)
$databaseGroup.Size = New-Object System.Drawing.Size(620, 135)
$form.Controls.Add($databaseGroup)

$localDbRadio = New-Object System.Windows.Forms.RadioButton
$localDbRadio.Text = 'Use SQL Server LocalDB (recommended)'
$localDbRadio.Location = New-Object System.Drawing.Point(16, 26)
$localDbRadio.Size = New-Object System.Drawing.Size(580, 24)
$localDbRadio.Checked = $true
$databaseGroup.Controls.Add($localDbRadio)

$externalRadio = New-Object System.Windows.Forms.RadioButton
$externalRadio.Text = 'Use an external SQL Server'
$externalRadio.Location = New-Object System.Drawing.Point(16, 54)
$externalRadio.Size = New-Object System.Drawing.Size(580, 24)
$databaseGroup.Controls.Add($externalRadio)

$connectionLabel = New-Object System.Windows.Forms.Label
$connectionLabel.Text = 'Connection string'
$connectionLabel.Location = New-Object System.Drawing.Point(18, 82)
$connectionLabel.AutoSize = $true
$databaseGroup.Controls.Add($connectionLabel)

$connectionTextBox = New-Object System.Windows.Forms.TextBox
$connectionTextBox.Location = New-Object System.Drawing.Point(130, 78)
$connectionTextBox.Size = New-Object System.Drawing.Size(470, 24)
$connectionTextBox.Enabled = $false
$databaseGroup.Controls.Add($connectionTextBox)

$adminGroup = New-Object System.Windows.Forms.GroupBox
$adminGroup.Text = 'Administrator'
$adminGroup.Location = New-Object System.Drawing.Point(24, 238)
$adminGroup.Size = New-Object System.Drawing.Size(620, 220)
$form.Controls.Add($adminGroup)

$emailLabel = New-Object System.Windows.Forms.Label
$emailLabel.Text = 'Email'
$emailLabel.Location = New-Object System.Drawing.Point(18, 30)
$emailLabel.Size = New-Object System.Drawing.Size(100, 24)
$adminGroup.Controls.Add($emailLabel)

$emailTextBox = New-Object System.Windows.Forms.TextBox
$emailTextBox.Location = New-Object System.Drawing.Point(130, 26)
$emailTextBox.Size = New-Object System.Drawing.Size(470, 24)
$adminGroup.Controls.Add($emailTextBox)

$fullNameLabel = New-Object System.Windows.Forms.Label
$fullNameLabel.Text = 'Full name'
$fullNameLabel.Location = New-Object System.Drawing.Point(18, 64)
$fullNameLabel.Size = New-Object System.Drawing.Size(100, 24)
$adminGroup.Controls.Add($fullNameLabel)

$fullNameTextBox = New-Object System.Windows.Forms.TextBox
$fullNameTextBox.Location = New-Object System.Drawing.Point(130, 60)
$fullNameTextBox.Size = New-Object System.Drawing.Size(470, 24)
$adminGroup.Controls.Add($fullNameTextBox)

$passwordLabel = New-Object System.Windows.Forms.Label
$passwordLabel.Text = 'Password'
$passwordLabel.Location = New-Object System.Drawing.Point(18, 98)
$passwordLabel.Size = New-Object System.Drawing.Size(100, 24)
$adminGroup.Controls.Add($passwordLabel)

$passwordTextBox = New-Object System.Windows.Forms.MaskedTextBox
$passwordTextBox.Location = New-Object System.Drawing.Point(130, 94)
$passwordTextBox.Size = New-Object System.Drawing.Size(470, 24)
$passwordTextBox.PasswordChar = '*'
$adminGroup.Controls.Add($passwordTextBox)

$confirmLabel = New-Object System.Windows.Forms.Label
$confirmLabel.Text = 'Confirm'
$confirmLabel.Location = New-Object System.Drawing.Point(18, 132)
$confirmLabel.Size = New-Object System.Drawing.Size(100, 24)
$adminGroup.Controls.Add($confirmLabel)

$confirmTextBox = New-Object System.Windows.Forms.MaskedTextBox
$confirmTextBox.Location = New-Object System.Drawing.Point(130, 128)
$confirmTextBox.Size = New-Object System.Drawing.Size(470, 24)
$confirmTextBox.PasswordChar = '*'
$adminGroup.Controls.Add($confirmTextBox)

$passwordHint = New-Object System.Windows.Forms.Label
$passwordHint.Text = 'Use 8+ characters with uppercase, lowercase, a digit, and a symbol.'
$passwordHint.Location = New-Object System.Drawing.Point(130, 158)
$passwordHint.Size = New-Object System.Drawing.Size(470, 20)
$passwordHint.ForeColor = [Drawing.Color]::DimGray
$adminGroup.Controls.Add($passwordHint)

$skipAdminCheckBox = New-Object System.Windows.Forms.CheckBox
$skipAdminCheckBox.Text = 'Skip administrator setup'
$skipAdminCheckBox.Location = New-Object System.Drawing.Point(130, 184)
$skipAdminCheckBox.Size = New-Object System.Drawing.Size(470, 24)
$adminGroup.Controls.Add($skipAdminCheckBox)

$optionsGroup = New-Object System.Windows.Forms.GroupBox
$optionsGroup.Text = 'Options'
$optionsGroup.Location = New-Object System.Drawing.Point(24, 470)
$optionsGroup.Size = New-Object System.Drawing.Size(620, 94)
$form.Controls.Add($optionsGroup)

$demoCheckBox = New-Object System.Windows.Forms.CheckBox
$demoCheckBox.Text = 'Install sample concert'
$demoCheckBox.Location = New-Object System.Drawing.Point(18, 24)
$demoCheckBox.Size = New-Object System.Drawing.Size(210, 24)
$optionsGroup.Controls.Add($demoCheckBox)

$desktopCheckBox = New-Object System.Windows.Forms.CheckBox
$desktopCheckBox.Text = 'Create desktop shortcut'
$desktopCheckBox.Location = New-Object System.Drawing.Point(238, 24)
$desktopCheckBox.Size = New-Object System.Drawing.Size(220, 24)
$optionsGroup.Controls.Add($desktopCheckBox)

$launchCheckBox = New-Object System.Windows.Forms.CheckBox
$launchCheckBox.Text = 'Open browser after install'
$launchCheckBox.Location = New-Object System.Drawing.Point(18, 54)
$launchCheckBox.Size = New-Object System.Drawing.Size(240, 24)
$launchCheckBox.Checked = $true
$optionsGroup.Controls.Add($launchCheckBox)

$portLabel = New-Object System.Windows.Forms.Label
$portLabel.Text = 'Port'
$portLabel.Location = New-Object System.Drawing.Point(450, 58)
$portLabel.AutoSize = $true
$optionsGroup.Controls.Add($portLabel)

$portNumeric = New-Object System.Windows.Forms.NumericUpDown
$portNumeric.Location = New-Object System.Drawing.Point(492, 54)
$portNumeric.Size = New-Object System.Drawing.Size(100, 24)
$portNumeric.Minimum = 1
$portNumeric.Maximum = 65535
$portNumeric.Value = 5000
$optionsGroup.Controls.Add($portNumeric)

$statusLabel = New-Object System.Windows.Forms.Label
$statusLabel.Text = 'Ready.'
$statusLabel.Location = New-Object System.Drawing.Point(24, 572)
$statusLabel.Size = New-Object System.Drawing.Size(510, 24)
$form.Controls.Add($statusLabel)

$progressBar = New-Object System.Windows.Forms.ProgressBar
$progressBar.Location = New-Object System.Drawing.Point(24, 596)
$progressBar.Size = New-Object System.Drawing.Size(510, 18)
$progressBar.Style = 'Marquee'
$progressBar.MarqueeAnimationSpeed = 30
$progressBar.Visible = $false
$form.Controls.Add($progressBar)

$installButton = New-Object System.Windows.Forms.Button
$installButton.Text = 'Install'
$installButton.Location = New-Object System.Drawing.Point(544, 570)
$installButton.Size = New-Object System.Drawing.Size(100, 44)
$form.Controls.Add($installButton)

$cancelButton = New-Object System.Windows.Forms.Button
$cancelButton.Text = 'Cancel'
$cancelButton.Location = New-Object System.Drawing.Point(544, 617)
$cancelButton.Size = New-Object System.Drawing.Size(100, 24)
$form.Controls.Add($cancelButton)

$externalRadio.Add_CheckedChanged({
    $connectionTextBox.Enabled = $externalRadio.Checked
})

$skipAdminCheckBox.Add_CheckedChanged({
    $emailTextBox.Enabled = -not $skipAdminCheckBox.Checked
    $fullNameTextBox.Enabled = -not $skipAdminCheckBox.Checked
    $passwordTextBox.Enabled = -not $skipAdminCheckBox.Checked
    $confirmTextBox.Enabled = -not $skipAdminCheckBox.Checked
})

$cancelButton.Add_Click({
    $form.Close()
})

function Set-UiControlsEnabled {
    param([Parameter(Mandatory = $true)][bool]$Enabled)

    $installButton.Enabled = $Enabled
    $cancelButton.Enabled = $Enabled
    $databaseGroup.Enabled = $Enabled
    $adminGroup.Enabled = $Enabled
    $optionsGroup.Enabled = $Enabled
}

function Quote-UiArgument {
    param([Parameter(Mandatory = $true)][string]$Value)

    return '"' + $Value.Replace('"', '\"') + '"'
}

$installButton.Add_Click({
    try {
        $adminEmail = $emailTextBox.Text.Trim()
        $adminFullName = $fullNameTextBox.Text.Trim()
        $adminPassword = $passwordTextBox.Text
        $confirmPassword = $confirmTextBox.Text

        if (-not $skipAdminCheckBox.Checked) {
            if ([string]::IsNullOrWhiteSpace($adminEmail) -or
                [string]::IsNullOrWhiteSpace($adminFullName)) {
                throw 'Enter the administrator email and full name, or choose Skip administrator setup.'
            }
            try {
                $null = [mailaddress]$adminEmail
            }
            catch {
                throw 'Enter a valid administrator email address.'
            }
            if ($adminPassword -cne $confirmPassword) {
                throw 'The administrator passwords do not match.'
            }
            if (-not (Test-ConTixPassword -Password $adminPassword)) {
                throw 'The administrator password must be at least 8 characters and include uppercase, lowercase, a digit, and a non-alphanumeric character.'
            }
        }

        if ($externalRadio.Checked -and
            [string]::IsNullOrWhiteSpace($connectionTextBox.Text)) {
            throw 'Enter the external SQL Server connection string.'
        }

        Set-UiControlsEnabled -Enabled $false
        $statusLabel.Text = 'Installing ConTix...'
        $progressBar.Visible = $true

        $env:CONTIX_UI_CONNECTION_STRING = $connectionTextBox.Text
        $env:CONTIX_UI_ADMIN_EMAIL = $adminEmail
        $env:CONTIX_UI_ADMIN_PASSWORD = $adminPassword
        $env:CONTIX_UI_ADMIN_FULL_NAME = $adminFullName

        $arguments = @(
            '-NoProfile',
            '-ExecutionPolicy',
            'Bypass',
            '-File',
            (Quote-UiArgument -Value $installerScript),
            '-Silent',
            '-ResetConfig',
            '-Port',
            [string][int]$portNumeric.Value
        )
        if ($externalRadio.Checked) {
            $arguments += '-ConnectionStringFromEnvironment'
        }
        if ($skipAdminCheckBox.Checked) {
            $arguments += '-SkipAdmin'
        }
        else {
            $arguments += '-AdminPasswordFromEnvironment'
        }
        if ($demoCheckBox.Checked) {
            $arguments += '-InstallDemoData'
        }
        if ($desktopCheckBox.Checked) {
            $arguments += '-DesktopShortcut'
        }
        if (-not $launchCheckBox.Checked) {
            $arguments += '-NoLaunch'
        }

        $outputPath = Join-Path $env:TEMP "ConTix-ui-$([guid]::NewGuid().ToString('N')).out"
        $errorPath = Join-Path $env:TEMP "ConTix-ui-$([guid]::NewGuid().ToString('N')).err"
        $script:outputPath = $outputPath
        $script:errorPath = $errorPath
        $script:installerProcess = Start-Process `
            -FilePath (Join-Path $env:WINDIR 'System32\WindowsPowerShell\v1.0\powershell.exe') `
            -ArgumentList ($arguments -join ' ') `
            -WindowStyle Hidden `
            -RedirectStandardOutput $outputPath `
            -RedirectStandardError $errorPath `
            -PassThru

        $script:installerTimer = New-Object System.Windows.Forms.Timer
        $script:installerTimer.Interval = 250
        $script:installerTimer.Add_Tick({
            if (-not $script:installerProcess.HasExited) {
                return
            }

            $script:installerTimer.Stop()
            $output = if (Test-Path -LiteralPath $script:outputPath) {
                Get-Content -LiteralPath $script:outputPath -Raw
            }
            else {
                ''
            }
            $errorOutput = if (Test-Path -LiteralPath $script:errorPath) {
                Get-Content -LiteralPath $script:errorPath -Raw
            }
            else {
                ''
            }

            Remove-Item Env:\CONTIX_UI_CONNECTION_STRING -ErrorAction SilentlyContinue
            Remove-Item Env:\CONTIX_UI_ADMIN_EMAIL -ErrorAction SilentlyContinue
            Remove-Item Env:\CONTIX_UI_ADMIN_PASSWORD -ErrorAction SilentlyContinue
            Remove-Item Env:\CONTIX_UI_ADMIN_FULL_NAME -ErrorAction SilentlyContinue
            Remove-Item -LiteralPath $script:outputPath -Force -ErrorAction SilentlyContinue
            Remove-Item -LiteralPath $script:errorPath -Force -ErrorAction SilentlyContinue

            $progressBar.Visible = $false
            if ($script:installerProcess.ExitCode -eq 0) {
                $statusLabel.Text = 'ConTix installed successfully.'
                [Windows.Forms.MessageBox]::Show(
                    'ConTix was installed successfully.',
                    'ConTix Installer',
                    [Windows.Forms.MessageBoxButtons]::OK,
                    [Windows.Forms.MessageBoxIcon]::Information)
                $form.Close()
            }
            else {
                $statusLabel.Text = 'Installation failed.'
                $details = ($errorOutput + "`r`n" + $output).Trim()
                [Windows.Forms.MessageBox]::Show(
                    "Installation failed.`r`n`r`n$details",
                    'ConTix Installer',
                    [Windows.Forms.MessageBoxButtons]::OK,
                    [Windows.Forms.MessageBoxIcon]::Error)
                Set-UiControlsEnabled -Enabled $true
            }
        })
        $script:installerTimer.Start()
    }
    catch {
        Remove-Item Env:\CONTIX_UI_CONNECTION_STRING -ErrorAction SilentlyContinue
        Remove-Item Env:\CONTIX_UI_ADMIN_EMAIL -ErrorAction SilentlyContinue
        Remove-Item Env:\CONTIX_UI_ADMIN_PASSWORD -ErrorAction SilentlyContinue
        Remove-Item Env:\CONTIX_UI_ADMIN_FULL_NAME -ErrorAction SilentlyContinue
        $progressBar.Visible = $false
        $statusLabel.Text = 'Installation failed.'
        [Windows.Forms.MessageBox]::Show(
            $_.Exception.Message,
            'ConTix Installer',
            [Windows.Forms.MessageBoxButtons]::OK,
            [Windows.Forms.MessageBoxIcon]::Error)
        Set-UiControlsEnabled -Enabled $true
    }
})

[Windows.Forms.Application]::EnableVisualStyles()
[Windows.Forms.Application]::Run($form)
