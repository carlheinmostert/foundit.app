# Deployment Pipeline

**GitHub Issue**: #37 — Feature: Deployment pipeline
**Phase**: 6 — Launch Readiness
**Status**: Planned

## What It's Meant to Do

Set up the infrastructure and CI/CD pipeline for deploying FoundIt to production. The target environment is a single Hetzner VPS running all services, as specified in the WORKFLOW.md design document.

## Acceptance Criteria (from issue)

- CI/CD pipeline using GitHub Actions
- Hetzner VPS provisioned and configured
- Nginx reverse proxy configuration routing traffic to each application
- Let's Encrypt SSL certificates with automatic renewal
- Domain setup for foundit.app
- Database backup strategy with tested restore procedure

## How It Relates to Existing Features

- Three applications need deployment, each on its own port: the API (port 5100), the Dashboard/Web app (port 5300), and the Finder Page (port 5200). Nginx must route requests to the correct application based on the URL path or subdomain.
- PostgreSQL database needs to be provisioned on the VPS and configured with production credentials, connection pooling, and automated backups.
- File storage (the uploads directory containing QR code images and item photos) needs to be persisted outside of the deployment directory so that redeployments do not delete uploaded files.
- SignalR (used by the [[Dashboard]] for real-time updates) requires WebSocket support in the Nginx reverse proxy configuration. Without the correct proxy_set_header Upgrade and Connection directives, SignalR will fall back to long polling.
- The .app TLD requires HTTPS — no HTTP fallback is possible. Let's Encrypt certificates must be provisioned before the first deployment.
- [[Security Hardening]] — production CORS origins, CSP headers, and rate limiting must be configured as part of deployment, not left at development defaults.

## Open Questions

- Single VPS with all services, or separate containers? The WORKFLOW.md specifies a single Hetzner VPS with Kestrel processes, PostgreSQL, and Nginx all on the same machine. Is this sufficient for launch traffic, and what is the scaling plan if it is not?
- Docker or bare metal? The project currently runs with the dotnet CLI directly. Docker Compose would simplify deployment and make it reproducible, but adds complexity. Which approach is preferred?
- Deployment strategy: zero-downtime (blue-green or rolling) or a brief maintenance window? For a new product with few users at launch, a maintenance window may be acceptable.
- Database migrations: should Entity Framework migrations run automatically on application startup, or be triggered manually as a separate deployment step? Automatic is convenient but risky if a migration fails partway through.
- GitHub Actions triggers: what starts the pipeline? Push to main? Git tags? Manual dispatch? A tag-based approach (e.g. v1.0.0) gives explicit control over what goes to production.
- Secrets management: how are JWT signing keys, database passwords, and future payment provider credentials stored on the VPS? Environment variables, a .env file, or a secrets manager?
- Monitoring and alerting: the API has a /health endpoint. Should there be external uptime monitoring (e.g. Uptime Kuma, Grafana Cloud free tier)? What happens when the VPS goes down — who gets notified?
- File storage backup: the uploads directory contains QR codes and item photos. This must be backed up alongside the database. Is a simple cron job with rsync to an offsite location sufficient?
- DNS configuration: is foundit.app registered? GitHub issue #1 discusses the domain choice but does not confirm purchase. DNS records (A record for the VPS IP, plus any subdomains) need to be configured before Let's Encrypt can issue certificates.
- Staging environment: is there a staging/preview environment, or does the pipeline deploy directly to production? A staging step would allow smoke testing before going live.
