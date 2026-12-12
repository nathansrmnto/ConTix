# Windows release installation

The downloadable release is a self-contained Windows x64 package. It does not require the .NET runtime to be installed, but it does require a separate SQL Server or SQL Server LocalDB instance. The app binds to `127.0.0.1` and is intended for local use, not direct exposure to the public internet.

## Install

1. Download `ConTix-windows-x64.zip` from the [GitHub Releases](https://github.com/nathansrmnto/ConTix/releases) page and extract it.
2. Open PowerShell in the extracted folder and run:

   ```powershell
   powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Install-ConTix.ps1
   ```

   The installer copies the app under your local programs folder and creates a Start Menu shortcut. It does not require administrator privileges.
3. In SQL Server Management Studio, create an empty `ConTix` database and run `ConTix-Database.sql` against that database. The script applies the app's EF Core migrations. Keep the database connection string for the first launch.
4. Start **ConTix** from the Start Menu. Enter the SQL Server connection string when prompted; it is used only for that running process and is not saved by the installer.
5. To seed an administrator on first startup, provide an administrator email and password when prompted. Leave the email blank to skip this. The app does not ship with a default administrator account.
6. The launcher opens the app at `http://127.0.0.1:5000`. Keep its console window open while using the app; close it to stop the local server.

For a local SQL Server LocalDB database, a typical connection string is:

```text
Server=(localdb)\MSSQLLocalDB;Database=ConTix;Trusted_Connection=True;TrustServerCertificate=True;
```

Use a SQL Server account with appropriate permissions for the database. Do not expose this HTTP-only local package to other machines or the public internet. For a public deployment, configure a production host, HTTPS, and a managed database separately.

## Publish a release

After the release pull request is merged, a maintainer can open **Actions → Release Windows installer**, run it from `main`, and enter a semantic version tag such as `v1.0.0`. The workflow runs the test suite, creates the installer ZIP and SHA-256 checksum, and publishes both as GitHub Release assets. Pull requests also build the package and expose it as a short-lived Actions artifact for validation.
