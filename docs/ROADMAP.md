# ConTix roadmap

This roadmap is ordered by customer impact and operational risk.

| Phase | Impact | Effort | Status |
| --- | --- | --- | --- |
| A — checkout flow, holds, simulated payment, progress | Critical | High | In progress |
| B — ticket wallet, QR, gate check-in | High | High | Implemented |
| C — discovery, waitlist, wishlist, uploads | High | High | Deferred |
| D — customer self-service and notifications | Medium | Medium | Deferred |
| E — admin insights, refunds, settings, audit | High | High | Deferred |
| F — accessibility, performance, security hardening | Critical | High | Deferred |
| G — reserved seating, bundles, localization | Optional | Very high | Deferred |

## Phase A scope

The current Phase A implementation adds:

- A details → payment → confirmation checkout flow with a visual stepper.
- A 10-minute inventory hold with a hosted expiry worker and lazy expiry.
- A replaceable simulated payment gateway and explicit payment state machine.
- Test-card outcomes, 3-D Secure challenge, decline/retry, and idempotency.
- Persisted buyer, breakdown, hold, payment, and holder fields.
- A safe additive migration with defaults for existing orders.

The first Phase A slice deliberately defers promo-code management and
admin-configurable settings to the next focused follow-up. The existing
one-click `OrderService` remains available for compatibility and tests.

## Design system

The Razor UI uses reusable CSS variables and partials:

- `--ink`, `--muted`, `--paper`, `--green`, `--lime`, `--line`.
- `_Stepper`, `_PriceBreakdown`, `_StatusBadge`, `_Timeline`, `_Toast`,
  `_EmptyState`.
- Visible focus, responsive mobile layouts, reduced-motion support, and
  `aria-current` on checkout progress.
