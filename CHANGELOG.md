# Changelog

All notable changes to this project are documented in this file.

The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [1.1.0] - 2026-12-12

### Added

- One-command Windows installer with LocalDB detection/install, migration,
  optional admin setup, shortcuts, repair, and uninstall.
- Windows Forms installer wizard launched by `Install.cmd`.
- `--migrate-only` CLI mode, `/healthz`, per-user local configuration,
  rolling file logs, and footer/startup version output.
- Opt-in release demo data with `Seed:DemoData`.
- Refined sample concert time at 7:30 PM UTC and placeholder city/state/country location.
- Windows package smoke test with customer registration, cart, checkout,
  admin login, static assets, and cleanup assertions.
- `scripts/dev-setup.ps1` and a root `Install.cmd` wrapper.

### Changed

- Database migration and role/admin seeding now run in every environment.
- HTTPS redirection only activates when an HTTPS endpoint is configured.
- Windows release workflow stamps the version and gates release publication
  on the Windows package smoke test.

### Fixed

- Production startup no longer crashes with SQL error 4060 because the
  database is not migrated before role/admin seeding.
- The local HTTP release no longer emits an HTTPS port warning.

### Security

- No default administrator password or built-in administrator account.
- Admin passwords are process-scoped and cleared after migration-only setup.
