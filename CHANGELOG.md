# Changelog

All notable changes to this project are documented in this file.

The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [1.3.0] - 2026-12-14

### Added

- Customer ticket wallet with upcoming/past tickets and ticket detail pages.
- Local QR code generation, printable ticket layout, PDF download, and
  `.ics` calendar download.
- Staff/Admin gate check-in with manual code entry and vendored camera
  scanner fallback.
- Staff role seeding and atomic, idempotent ticket check-in.
- Simulated email outbox with an administrator viewer.
- Ticket status, used timestamp, and check-in staff fields.

### Changed

- Cancelled/refunded orders now invalidate their tickets automatically.
- Ticket wallet and check-in routes are linked from the main navigation.

### Security

- Ticket and QR/PDF/calendar access is ownership checked.
- QR values contain only the unguessable ticket code.

## [1.2.1] - 2026-12-12

### Fixed

- Installer wizard now invokes the console installer with an encoded command,
  avoiding Windows PowerShell parameter-binding errors for the environment-
  supplied administrator password.

## [1.2.0] - 2026-12-12

### Added

- Held checkout flow with Cart -> Your details -> Payment -> Confirmation.
- Configurable 10-minute inventory hold with automatic expiry restoration.
- Replaceable simulated payment gateway with test-card outcomes, retry,
  idempotency, and a simulated 3-D Secure challenge.
- Persisted buyer details, price breakdown, hold expiry, payment attempt,
  and ticket holder fields.
- Accessible checkout stepper, order timeline, status badges, and mobile CSS.

### Changed

- Checkout now creates a held order before payment instead of confirming
  one-click.
- Existing orders receive safe defaults for buyer and currency fields.

### Security

- Test-card numbers are validated with Luhn and only last-4/brand are stored.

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
