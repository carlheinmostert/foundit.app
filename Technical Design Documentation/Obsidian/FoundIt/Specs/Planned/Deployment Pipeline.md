# Deployment Pipeline

**GitHub Issue**: #37 — Feature: Deployment pipeline
**Phase**: 6 — Launch Readiness
**Status**: In Progress

> One-time infrastructure bootstrap lives in [[Hetzner Setup]]. This spec covers the *pipeline* — what CI does and how code reaches the VPS.

## What It's Meant to Do

CI/CD for Foundly using GitHub Actions → GitHub Container Registry → **two independent Dokploy instances** (one on a staging Hetzner VPS, one on a production VPS). Every push to `main` builds, tests, and auto-deploys to staging. Production is a separate, manually triggered job behind a GitHub Environment approval gate. Each Dokploy install is fully self-contained — there is no shared control plane.

## Pipeline Stages

The workflow lives in `.github/workflows/ci-cd.yml`.

| Stage | Job | Trigger | Notes |
|---|---|---|---|
| 1–3. Build & Test | `build-and-test` | Every PR and push to main | `dotnet restore / build / test` against .NET 10 preview |
| 4. Gate | — | PRs stop here | PR builds never deploy |
| 5–6. Docker build & push | `docker` | Push to `main` only | Builds API, Web, Finder images; tags `latest` + `<sha7>`; pushes to GHCR |
| 7a. Staging deploy | `deploy-staging` | Push to `main` (auto) | Fires three per-service Dokploy webhooks under `staging` GitHub Environment |
| 7b. Production deploy | `deploy-prod` | `workflow_dispatch` with `deploy_prod=true` | Requires approval from the `production` environment's required reviewer |

## Image Layout

| Image | Source | Port | Domain |
|---|---|---|---|
| `ghcr.io/carlheinmostert/foundit-api` | `src/FoundIt.Api/Dockerfile` | 5100 | `api.foundly.app` |
| `ghcr.io/carlheinmostert/foundit-web` | `src/FoundIt.Web/Dockerfile` | 5022 | `foundly.app` + `www.foundly.app` |
| `ghcr.io/carlheinmostert/foundit-finder` | `src/FoundIt.Finder/Dockerfile` | 5269 | `find.foundly.app` |

Tags are `latest` plus the short commit SHA, so rollback via Dokploy UI just means selecting an older SHA tag.

## Secrets Required

Secrets live under GitHub Environments so they're only exposed to the matching deploy job.

**`staging` environment**
- `DOKPLOY_STAGING_API_WEBHOOK`
- `DOKPLOY_STAGING_WEB_WEBHOOK`
- `DOKPLOY_STAGING_FINDER_WEBHOOK`

**`production` environment** (required reviewer: Carl)
- `DOKPLOY_PROD_API_WEBHOOK`
- `DOKPLOY_PROD_WEB_WEBHOOK`
- `DOKPLOY_PROD_FINDER_WEBHOOK`

No SSH key is stored in GitHub. Dokploy webhooks are the only thing CI knows about the VPS — if the webhook secret leaks, rotate it in Dokploy and update the GitHub secret.

### Secret-presence gate (current state, 2026-04-11)

Hetzner isn't provisioned yet, so the six webhook secrets are empty. To keep `main` green until the VPSes are live, each `curl` step in `deploy-staging` / `deploy-prod` is wrapped in an `if: env.WEBHOOK != ''` guard — the step reads the secret into `env.WEBHOOK` first, then skips itself if the value is empty. (GitHub Actions disallows `secrets.*` in `if:` expressions, hence the env indirection.)

Effect:
- Today: `deploy-staging` runs, all three webhook steps **skip**, job reports success, `main` stays green.
- When the secrets are populated: the same file starts firing the webhook POSTs — **no workflow change needed**. Verify by pushing a trivial commit and watching the step run instead of skip.

See [[Hetzner Setup]] §6 for the exact YAML and the resumption checklist.

## Architectural Notes

- **Two boxes, two Dokploys.** Staging and production each run on their own Hetzner CX22 with their own Dokploy install, Traefik, Postgres, and volumes. Nothing is shared. See [[Hetzner Setup]] for the isolation rationale.
- Three applications, three Dokploy services per box. The Finder talks to the API over HTTPS, not directly to the database — only `foundly-api` has the DB connection string.
- PostgreSQL is a Dokploy-managed database service on each box with persistent volume and automated backups — see [[Hetzner Setup]] §9.
- File uploads (QR codes, item photos) live in a Docker named volume mounted at `/app/uploads` on each box so redeploys don't wipe them.
- SignalR requires WebSocket proxying — Traefik handles this natively with no extra config.
- `.app` is on the HSTS preload list; HTTPS is mandatory and SSL must be issued before a domain will load. Dokploy handles Let's Encrypt automatically on each box.
- CI never SSHes into either box. The six webhook URLs (three per environment) are the only thing GitHub knows about the VPSes.
- [[Security Hardening]] — production CORS origins, CSP headers, JWT keys, and rate limit values are set per-service in the Dokploy Environment tab on the prod box, not committed to source. Staging and prod secrets must be different values.

## Resolved Decisions

| Question | Decision |
|---|---|
| Docker or bare metal? | Docker, managed by Dokploy |
| Reverse proxy | Traefik, managed by Dokploy (one per box) |
| SSL certificates | Automatic via Traefik + Let's Encrypt on each box |
| Secrets management | Dokploy UI environment variables per service; different values per environment |
| Monitoring and alerting | Dokploy built-in + Uptime Kuma for external health checks |
| Staging vs production hosting | **Two independent Hetzner CX22 VPSes**, each with its own Dokploy install. No shared control plane — isolation is the whole point of staging. |
| Staging vs production rollout | Staging first — auto-deploy to staging on merge to main; promote to prod via `workflow_dispatch` with required-reviewer gate |
| EF Core migrations | Run automatically on API startup via `db.Database.MigrateAsync()` — already wired at `Program.cs:176` |
| Dev user seeding in prod | Gated to `app.Environment.IsDevelopment()` so `parent@test.com` is never created in staging or prod |
| DNS configuration | foundly.app is registered; A records for apex, `api.`, `find.`, `staging.`, `api.staging.`, `find.staging.` |
| Deployment strategy | Rolling deploy via Dokploy (brief per-container restart is acceptable at current traffic) |
| File storage backup | Docker volume tar'd nightly, synced offsite via rclone — see [[Hetzner Setup]] §9 |
| Rollback | Dokploy UI — redeploy a previous SHA-tagged image |

## Acceptance Criteria

- [x] CI pipeline builds and tests .NET 10 projects
- [x] Docker images pushed to GHCR on every main commit
- [x] Workflow splits staging (auto) vs production (manual) with separate secrets
- [x] Migrations run automatically on API startup
- [x] Dev user seeding gated to Development environment
- [ ] VPS provisioned and Dokploy installed — see [[Hetzner Setup]]
- [ ] DNS records configured and Let's Encrypt certificates issued
- [ ] First staging deploy succeeds end-to-end
- [ ] First production deploy via workflow_dispatch succeeds
- [ ] Database backup cron running and restore rehearsed

## How It Relates to Existing Features

- [[Hetzner Setup]] — infrastructure bootstrap this pipeline targets
- [[Operational Procedures]] — day-to-day runbook once this is live
- [[Branch Strategy]] — PRs stop at the gate; only merges to main deploy
- [[Security Hardening]] — production env var values must be hardened before first prod deploy
