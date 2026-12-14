# ConTix user guide

## Customer ticket wallet

1. Sign in as a Customer.
2. Open **My tickets** from the navigation.
3. Select a ticket to view event details, holder, status, QR code, and order reference.
4. Use **Download PDF** for a printable ticket or **Add to calendar** for an `.ics` file.

Ticket QR codes contain only the ticket code. The ticket page and PDF are
labelled as simulated and have no real-world admission value.

## Gate check-in

1. Sign in as an Administrator or a Staff-role account.
2. Open **Check-in**.
3. Point the camera at a ticket QR code, or enter the ticket code manually.
4. The server validates ownership, event, status, and prior use.

The result is one of:

- `Valid` — ticket marked used.
- `AlreadyUsed` — ticket was already checked in.
- `WrongEvent` — ticket belongs to another concert.
- `Expired` — ticket is too old for check-in.
- `Invalid` — code does not exist or ticket is cancelled/refunded.

## Simulated email outbox

Administrators can open **Outbox** to view messages generated for payment
success/failure and hold expiry. No real SMTP service is used.
