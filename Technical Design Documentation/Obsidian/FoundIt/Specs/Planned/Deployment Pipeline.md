# Deployment Pipeline

**GitHub Issue**: #37 — Feature: Deployment pipeline
**Phase**: 6 — Launch Readiness
**Status**: Planned

## What It's Meant to Do

Set up the infrastructure and CI/CD pipeline for deploying FoundIt to production. The target environment is a single Hetzner VPS running Dokploy, which manages Docker containers, Traefik reverse proxy, and SSL certificates through a web UI. GitHub Actions builds and pushes images to GHCR; Dokploy pulls and deploys them automatically.

## Acceptance Criteria (from issue)

- CI/CD pipeline using GitHub Actions to build, test, and push Docker images to GHCR
- Hetzner VPS provisioned with Dokploy installed
- Dokploy manages Traefik as the reverse proxy, routing traffic to each application — no manual Nginx/Caddy configuration required
- SSL certificates handled automatically by Dokploy via Traefik's Let's Encrypt integration
- Domain setup for foundit.app with DNS pointing to the VPS
- Database backup strategy with tested restore procedure
- Dokploy web UI provides deployment management, rollback controls, and environment variable configuration

## How It Relates to Existing Features

- Three applications need deployment, each as a separate Dokploy service: the API (port 5100), the Dashboard/Web app (port 5300), and the Finder Page (port 5200). Dokploy manages Traefik to route requests to the correct container based on domain/path rules — no manual reverse proxy configuration needed.
- The Finder service communicates through the API, not directly to the database. Only the API container needs database network access.
- PostgreSQL database needs to be provisioned as a Dokploy database service with production credentials, connection pooling, and automated backups.
- File storage (the uploads directory containing QR code images and item photos) needs to be persisted via Docker volumes so that redeployments do not delete uploaded files.
- SignalR (used by the [[Dashboard]] for real-time updates) requires WebSocket support. Traefik handles WebSocket proxying natively — no special header configuration needed.
- The .app TLD requires HTTPS — no HTTP fallback is possible. Dokploy configures Traefik to provision Let's Encrypt certificates automatically before the first deployment.
- [[Security Hardening]] — production CORS origins, CSP headers, and rate limiting must be configured as part of deployment, not left at development defaults. Environment variables are managed through Dokploy's UI.

## Open Questions

- Deployment strategy: zero-downtime (blue-green or rolling) or a brief maintenance window? For a new product with few users at launch, a maintenance window may be acceptable. Dokploy supports rolling deployments if needed.
- Database migrations: should Entity Framework migrations run automatically on application startup, or be triggered manually as a separate deployment step? Automatic is convenient but risky if a migration fails partway through.
- DNS configuration: is foundit.app registered? GitHub issue #1 discusses the domain choice but does not confirm purchase. DNS records (A record for the VPS IP, plus any subdomains) need to be configured before Dokploy can provision SSL certificates.
- Staging environment: is there a staging/preview environment, or does the pipeline deploy directly to production? Dokploy can host a staging instance on the same VPS using a separate project.
- File storage backup: the uploads directory contains QR codes and item photos. This must be backed up alongside the database. Is a simple cron job with rsync to an offsite location sufficient?

## Resolved Decisions

| Question | Decision |
|---|---|
| Docker or bare metal? | Docker, managed by Dokploy |
| Reverse proxy | Traefik, managed by Dokploy (replaces manual Nginx/Caddy) |
| SSL certificates | Automatic via Dokploy's Traefik + Let's Encrypt integration |
| Secrets management | Dokploy UI environment variables per service |
| Monitoring and alerting | Dokploy built-in monitoring + Uptime Kuma for external health checks |
| Deploy trigger | Merge to main pushes images to GHCR; Dokploy auto-deploys from GHCR |
| Rollback | Dokploy UI — select a previous image tag and redeploy |
