# Windows release installation

The README is the single entry point for Windows users:

- [README.md](../README.md#quick-start-for-users)

The normal release path uses `Install.cmd`, which opens the ConTix installer
wizard, or `scripts/windows/Install-ConTix.ps1` for console/unattended use.
The installer detects or installs SQL Server LocalDB, creates the database,
applies EF Core migrations, creates the admin, creates shortcuts, and launches
the app. No SSMS step is required.

`ConTix-Database.sql` is included in the release ZIP only as an advanced,
manual alternative for database administrators. It is not needed by the
default installer.
