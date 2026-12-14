# ConTix

ConTix is a .NET 10 ASP.NET Core MVC concert ticket registration and management
system with SQL Server, ASP.NET Core Identity, EF Core migrations, customer
ticket checkout, and administrator tools. The Windows release is designed so a
non-technical user can install and run it on the first try.

## What you get

- A self-contained Windows x64 application; the .NET runtime is not required.
- A one-command installer that detects or installs SQL Server LocalDB.
- Automatic database creation, EF Core migrations, roles, and optional admin.
- Start Menu shortcuts for start, stop, and uninstall.
- A local-only HTTP server at `http://127.0.0.1:5000` by default.
- A health check at `/healthz`, bounded log retention, and repair support.
- Customer registration, ticket cart, simulated checkout, and admin tools.
- Held checkout with buyer details, test-card payment, retry, and confirmation.
- Accessible checkout stepper and order timeline.
- Customer ticket wallet with local QR, printable/PDF ticket, and calendar download.
- Staff/Admin gate check-in with manual entry and camera scanning.
- Simulated email outbox for payment and order notifications.

## Quick Start (for users)

1. Download `ConTix-windows-x64.zip` from the GitHub Releases page.
2. Optional but recommended: verify the checksum in PowerShell from the
   download folder:

   ```powershell
   $expected = (Get-Content .\ConTix-windows-x64.zip.sha256).Split()[0]
   $actual = (Get-FileHash .\ConTix-windows-x64.zip -Algorithm SHA256).Hash.ToLowerInvariant()
   if ($actual -ne $expected) { throw "Checksum mismatch." }
   ```

3. Right-click the ZIP, select **Extract All...**, and open the extracted folder.
4. Double-click `Install.cmd`. The ConTix installer wizard opens.

   Or run the one-line PowerShell command:

   ```powershell
   powershell.exe -NoProfile -ExecutionPolicy Bypass -File ".\scripts\windows\Install-ConTix.ps1"
   ```

5. Complete the installer wizard. Choose LocalDB or an external SQL Server,
   enter the administrator email, password twice, and full name, and choose
   whether to install the sample concert. The sample concert uses a fixed
   7:30 PM UTC event time and placeholder location format.
6. The installer creates the database, applies migrations, creates the admin,
   creates Start Menu shortcuts, and opens the browser.
7. Sign in at `http://127.0.0.1:5000/Admin/Login`.

The installer automatically checks or installs SQL Server LocalDB, creates
`ConTix`, applies all migrations, creates roles, writes the per-user config,
and creates shortcuts. It does not require SSMS or a manual SQL script.

If Windows SmartScreen shows "Windows protected your PC", select **More info**
and then **Run anyway**. The installer also calls `Unblock-File` on its sibling
PowerShell scripts. If PowerShell says scripts are disabled, see
[Troubleshooting](#troubleshooting).

## System requirements

- Windows 10 or Windows 11 x64.
- At least 1 GB free disk space.
- Internet access only when SQL Server LocalDB must be downloaded.
- No administrator rights for the normal path. The LocalDB installer may
  request UAC elevation; ConTix asks for elevation only for that install step.
- SQL Server LocalDB is the default database. An external SQL Server can be
  selected with `-ConnectionString`.

## Unattended / advanced install

Run the installer from the extracted package folder. All parameters are
case-insensitive and can be combined.

| Parameter | Default | Purpose |
| --- | --- | --- |
| `-Silent` | Off | No prompts; require `-SkipAdmin` or all admin parameters. |
| `-Repair` | Off | Re-run checks, migration, and shortcuts. |
| `-NoLaunch` | Off | Do not open the browser after installation. |
| `-ConnectionString` | None | Use external SQL Server instead of LocalDB. |
| `-Port` | `5000` | Set the local HTTP port. |
| `-InstallDir` | `%LOCALAPPDATA%\Programs\ConTix` | Override the install directory. |
| `-SkipAdmin` | Off | Do not create or update an administrator. |
| `-AdminEmail` | None | Administrator email for unattended setup. |
| `-AdminPassword` | None | Administrator password as a `SecureString`. |
| `-AdminFullName` | None | Administrator full name. |
| `-InstallDemoData` | Off | Seed the sample concert and ticket categories. |
| `-ResetConfig` | Off | Replace existing per-user configuration. |
| `-Force` | Off | Allow a downgrade over an existing version. |
| `-DesktopShortcut` | Off | Add a desktop ConTix shortcut. |
| `-ConnectionStringFromEnvironment` | Off | UI-only: read the external connection string from `CONTIX_UI_CONNECTION_STRING`. |
| `-AdminPasswordFromEnvironment` | Off | UI-only: read administrator values from process-scoped `CONTIX_UI_ADMIN_*` variables. |

Examples:

```powershell
# Repair an existing install without changing configuration.
.\scripts\windows\Install-ConTix.ps1 -Repair

# Install silently without creating an administrator.
.\scripts\windows\Install-ConTix.ps1 -Silent -SkipAdmin -NoLaunch

# Create an admin unattended.
$password = Read-Host "Administrator password" -AsSecureString
.\scripts\windows\Install-ConTix.ps1 -Silent `
  -AdminEmail "admin@example.test" `
  -AdminPassword $password `
  -AdminFullName "ConTix Administrator"

# Use external SQL Server and replace the existing local configuration.
.\scripts\windows\Install-ConTix.ps1 `
  -ConnectionString "Server=SQLSERVER;Database=ConTix;Trusted_Connection=True;TrustServerCertificate=True" `
  -ResetConfig

# Use a custom port.
.\scripts\windows\Install-ConTix.ps1 -Port 5001 -ResetConfig
```

The console command remains available for unattended use. The double-click
`Install.cmd` path uses the Windows Forms installer wizard.

The admin password must have at least 8 characters and include uppercase,
lowercase, a digit, and a non-alphanumeric character. ConTix never ships with
a default administrator password.

## Daily use

- Start: select **ConTix** from the Start Menu, or run
  `.\scripts\windows\Run-ConTix.ps1 -OpenBrowser`.
- Stop: select **Stop ConTix**, or run
  `.\scripts\windows\Stop-ConTix.ps1`.
- Change port: run the installer with `-Port <number> -ResetConfig`, or edit
  `Urls` in the local config. The launcher chooses a free port if the requested
  port is already in use and reports the selected URL.
- Config:
  `%LOCALAPPDATA%\ConTix\appsettings.local.json`
- Logs:
  `%LOCALAPPDATA%\ConTix\logs`
- Installed app:
  `%LOCALAPPDATA%\Programs\ConTix`

Local config schema:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=ConTix;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
  },
  "Urls": "http://127.0.0.1:5000",
  "Database": {
    "AutoMigrate": true
  },
  "Seed": {
    "DemoData": false
  }
}
```

The per-user config may contain the connection string and port, but never the
administrator password. Environment variables override the local config.

## Upgrading

Run the new package's `Install.cmd` or
`.\scripts\windows\Install-ConTix.ps1`. The installer prints
`Upgrading <old> -> <new>`, preserves the database and local config, applies
new migrations, and replaces app files. It refuses a downgrade unless
`-Force` is supplied.

If the app was already installed, `-Repair` re-runs database migration and
shortcut registration without replacing configuration.

## Uninstalling

Select **Uninstall ConTix** from the Start Menu, or run:

```powershell
.\scripts\windows\Uninstall-ConTix.ps1
```

The default uninstall removes app files, shortcuts, and the registry entry,
but keeps the database and `%LOCALAPPDATA%\ConTix` configuration/logs.

To delete all local data:

```powershell
.\scripts\windows\Uninstall-ConTix.ps1 -RemoveData
```

The script asks you to type `DELETE` before dropping the configured database
and deleting `%LOCALAPPDATA%\ConTix`.

## Troubleshooting

| Symptom | Likely cause | Fix |
| --- | --- | --- |
| `Cannot open database "ConTix" requested by the login` / error 4060 | Database or migration is missing, or login lacks access. | Run `.\scripts\windows\Install-ConTix.ps1 -Repair`; verify the server/database in `appsettings.local.json`; confirm SQL permissions. |
| LocalDB not installed | No LocalDB executable was found. | Run the installer; it tries the verified `Microsoft.SQLServer.2022.Express` winget package, then the official installer fallback. If both fail, install SQL Server Express LocalDB from Microsoft's official download and rerun `-Repair`. |
| LocalDB will not start | Instance is stopped or damaged. | Run `sqllocaldb start MSSQLLocalDB`; if it remains stopped, run `sqllocaldb delete MSSQLLocalDB` and `.\scripts\windows\Install-ConTix.ps1 -Repair`. |
| Port already in use | Another process owns the configured port. | The launcher chooses a free port automatically. To force a port, run `.\scripts\windows\Run-ConTix.ps1 -Port 5001`. |
| SmartScreen / "Windows protected your PC" | The downloaded ZIP or scripts have a Mark-of-the-Web. | Select **More info** -> **Run anyway**. The installer calls `Unblock-File` on sibling scripts. |
| "running scripts is disabled" | PowerShell execution policy blocks scripts. | Use `powershell.exe -NoProfile -ExecutionPolicy Bypass -File ".\scripts\windows\Install-ConTix.ps1"` or double-click `Install.cmd`. |
| Antivirus quarantine | A security product removed `ConTix.exe` or a script. | Restore the file from quarantine, verify the SHA-256 checksum, and rerun the installer. |
| Password rejected | Identity requires 8+ characters with uppercase, lowercase, digit, and symbol. | Choose a password that meets all four rules. |
| Blank page or missing CSS | Static assets were not published or the server is on another port. | Run `-Repair`, confirm `/css/site.css` returns 200, and use the URL printed by the launcher. |
| "admin account is already a customer account" | The configured admin email belongs to a Customer account. | Use a separate admin email or remove the customer account before rerunning the installer. |
| App did not become healthy | SQL, port, or startup configuration failed. | Read the latest `%LOCALAPPDATA%\ConTix\logs\ConTix-*.log`, then run `Install-ConTix.ps1 -Repair`. |

The launcher prints the last application log lines on failure. The installer
also writes `install-<timestamp>.log` under `%LOCALAPPDATA%\ConTix\logs`.

Collect diagnostics (connection strings and passwords are redacted):

```powershell
$source = "$env:LOCALAPPDATA\ConTix\logs"
$target = "$env:TEMP\ConTix-diagnostics"
Remove-Item -LiteralPath $target -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Path $target -Force | Out-Null
Get-ChildItem -LiteralPath $source -Filter "*.log" |
  ForEach-Object {
    $text = Get-Content -LiteralPath $_.FullName -Raw
    $text = $text -replace '(?i)(Password\s*=\s*)[^;]+', '$1[REDACTED]'
    $text = $text -replace '(?i)(User ID\s*=\s*)[^;]+', '$1[REDACTED]'
    Set-Content -LiteralPath (Join-Path $target $_.Name) -Value $text
  }
Compress-Archive -Path "$target\*" -DestinationPath "$env:TEMP\ConTix-diagnostics.zip" -Force
```

## Developer setup

Clone the repository, open PowerShell at the repository root, and run:

```powershell
.\scripts\dev-setup.ps1
```

The script restores packages, builds, sets the LocalDB connection string in
project user secrets, applies migrations with `--migrate-only`, and runs tests.
To start the app after setup:

```powershell
.\scripts\dev-setup.ps1 -Run
```

The test project uses in-memory SQLite and does not require SQL Server. The web
project requires LocalDB or an external SQL Server. Existing Development
behavior remains: startup migrates, seeds demo data, and loads User Secrets.

Contribution workflow:

- [mini_guide.md](docs/mini_guide.md)
- [PROJECT_WORKFLOW.md](docs/PROJECT_WORKFLOW.md)
- [USER_GUIDE.md](docs/USER_GUIDE.md)
- [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)

## Building a release (maintainer)

1. Create a feature branch from the latest `main`.
2. Commit logical changes and push the branch.
3. Open a Pull Request into `main`.
4. Review the PR and verify the Windows package smoke test.
5. Merge the PR into `main`.
6. Open **Actions -> Release Windows installer**, choose **Run workflow**, and
   enter a semantic version tag such as `v1.1.0`.

The workflow validates the tag and main branch, stamps `-p:Version`, runs tests,
publishes the single-file app, creates the ZIP/checksum, runs the Windows
package smoke test, and only then creates the GitHub Release.

Do not create tags or GitHub Releases manually for this flow. After merge,
download the actual release asset and run `Test-ConTixRelease.ps1` on a clean
Windows machine or VM.

## Security notes

- The local package binds only to `127.0.0.1`; it is not intended for direct
  public exposure.
- Payments are simulated. No card details or real payment provider are used.
- ConTix does not ship a default admin password or administrator account.
- The per-user config may hold a SQL connection string, but admin passwords
  are passed through process-scoped environment variables and cleared.
- For a public deployment, use a production host, HTTPS/TLS, a managed SQL
  database, secrets storage, and an externally managed reverse proxy.

## Changelog

See [CHANGELOG.md](CHANGELOG.md).
