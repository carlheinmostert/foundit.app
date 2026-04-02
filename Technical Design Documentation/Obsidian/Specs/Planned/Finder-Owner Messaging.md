# Finder-Owner Messaging

**GitHub Issue**: #44 — Feature: In-app finder-owner messaging
**Phase**: Future
**Status**: Planned (parked)

## What It's Meant to Do

Enable a privacy-preserving message thread between finders and item owners, so they can coordinate item return without exchanging personal contact details.

## Acceptance Criteria (from issue)

- Privacy-preserving message thread
- No personal details exposed
- Notification on new message

## How It Relates to Existing Features

- [[Finder Page]] — currently finders provide their contact details in the report form. Messaging would offer an alternative where neither party shares personal info.
- [[Notifications]] — new message notifications for owners
- [[Scan Events and Activity]] — messaging would be linked to a specific scan/report event
- [[Items]] — messages are contextual to a specific item

## Open Questions

- How does the finder access their message thread? They don't have an account. A unique thread URL sent in the thank-you page?
- Thread expiry: should message threads expire after a period or when the item is marked found?
- Moderation: is there any content moderation needed?
- File sharing: can finders and owners share photos within the thread?
- This is explicitly marked as future/parked — is it a pre-requisite for any other feature?
