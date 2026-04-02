# SMS and WhatsApp Notifications

**GitHub Issue**: #43 — Feature: SMS/WhatsApp notifications
**Phase**: Future
**Status**: Planned (parked)

## What It's Meant to Do

Add SMS and WhatsApp as notification channels, particularly relevant for the South African market where WhatsApp is ubiquitous.

## Acceptance Criteria (from issue)

- SMS provider integration
- WhatsApp Business API integration
- Notification channel preferences

## How It Relates to Existing Features

- [[Notifications]] — extends the notification system with two new channels
- [[Email Notifications]] — should share the same preference system and channel abstraction
- Account.NotificationPrefs (JSONB) is designed to store per-channel preferences

## Open Questions

- SMS provider: Twilio, Africa's Talking, or Clickatell (SA-focused)?
- WhatsApp Business API: requires Facebook Business verification. Is the business entity set up?
- Cost: SMS and WhatsApp messages have per-message costs. How does this affect the business model?
- Opt-in: POPIA requires explicit consent for electronic communications. How is consent captured?
- Message templates: WhatsApp Business requires pre-approved message templates. What templates are needed?
