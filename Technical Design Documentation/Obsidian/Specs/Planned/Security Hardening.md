# Security Hardening

**GitHub Issue**: #36 — Feature: Security hardening
**Phase**: 6 — Launch Readiness
**Status**: Planned

## What It's Meant to Do

Comprehensive security review and hardening before production deployment. The goal is to ensure no endpoints are accidentally public, all inputs are validated, standard web security headers are configured, and the system meets baseline security expectations for handling children's belongings data.

## Acceptance Criteria (from issue)

- Endpoint authorization audit (no open endpoints that should be protected)
- Input validation on all public endpoints
- CORS restricted to production domains
- CSP (Content Security Policy) headers configured
- Rate limiting on all public endpoints

## How It Relates to Existing Features

- [[Authentication]] — verify all protected endpoints require a valid JWT; confirm token expiry, refresh, and revocation behaviour
- [[Finder Page]] — the most security-sensitive public surface. Verify that finder endpoints do not leak owner personal data (email, phone, surname). The finder should only ever see the display name and item description, never the full account profile.
- [[Tags and QR Codes]] — verify tag ID enumeration resistance. NanoID provides randomness, but the character set and length should be reviewed to ensure the keyspace is large enough that sequential guessing is impractical.
- [[Scan Events and Activity]] — verify that IP address data has a defined retention policy. The design specifies a 90-day purge. Confirm this is implemented and tested.
- Rate limiting already exists for the finder page (30 loads/min, 5 submissions/min) and the general API (30/min fixed window). This needs an audit for completeness across all endpoints.
- CORS is currently configured for localhost development origins. Production domains need to be added and localhost origins removed before deployment.

## Open Questions

- Is a formal penetration test planned before launch, or is this a self-conducted review?
- POPIA (South Africa's Protection of Personal Information Act) compliance: is a privacy impact assessment needed? The system stores children's names and item descriptions, which may qualify as information about identifiable children.
- HTTPS: the .app TLD enforces HTTPS via HSTS preload, so HTTP is not an option. Are SSL certificates configured? [[Deployment Pipeline]] should handle certificate provisioning via Let's Encrypt.
- CSP policy specifics: what sources should be whitelisted? The dashboard uses MudBlazor (which injects inline styles), SignalR (WebSocket connections), and Google Fonts. Each of these needs a specific CSP directive.
- Rate limiting granularity: should authenticated API endpoints have per-user limits in addition to per-IP limits? Per-IP alone does not protect against abuse from a single authenticated user.
- The DESIGN.md specifies that finder contact data (the message a finder sends) should be encrypted at rest. Is this implemented, and what encryption approach is used?
- Dependency scanning: should the pipeline include automated vulnerability scanning of NuGet packages (e.g. dotnet list package --vulnerable)?
- Admin endpoints: the [[Admin Price Catalogue]] and any future admin features need role-based access control. Is the admin role defined and enforced?
