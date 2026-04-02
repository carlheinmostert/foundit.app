# Email Notifications

**GitHub Issue**: #38 — Feature: Email notifications
**Phase**: Phase 2+
**Status**: Planned

## What It's Meant to Do

Send email notifications to item owners when their items are scanned or reported found, in addition to the existing web notifications. Includes configurable notification preferences and branded email templates.

## Acceptance Criteria (from issue)

- Email sent on scan/report (in addition to web push)
- Configurable notification preferences
- Email template with branding

## How It Relates to Existing Features

- [[Notifications]] — extends the existing notification system with an email channel. The Account entity already has a NotificationPrefs JSONB field designed for per-channel preferences.
- [[Scan Events and Activity]] — triggers for email notifications are the same as web notifications
- [[Finder Page]] — scan and report events that currently create web notifications would also trigger emails

## Open Questions

- Email service provider: SendGrid, Mailgun, Amazon SES, or self-hosted SMTP?
- Email deliverability: are SPF, DKIM, and DMARC records needed for the foundit.app domain?
- Rate limiting: should emails be batched if an item is scanned repeatedly in a short period?
- Unsubscribe mechanism: legal requirement for marketing emails, but transactional emails (scan alerts) may not need it. What's the POPIA requirement?
- Template design: should email templates match the app brand (navy, lime, Fraunces/DM Sans)?
- The notification background service currently processes an in-memory queue. Email sending would need retry logic — is Hangfire needed now?
