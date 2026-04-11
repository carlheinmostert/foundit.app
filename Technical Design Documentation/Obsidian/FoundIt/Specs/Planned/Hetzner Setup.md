# Hetzner Setup (One-Time Bootstrap)

**GitHub Issue**: TBD
**Phase**: 6 — Launch Readiness
**Status**: Planned

## What It's Meant to Do

One-time bootstrap instructions for standing up the Foundly infrastructure on **two independent Hetzner Cloud VPSes** — one for staging, one for production — each running its own Dokploy install. This document covers *provisioning through first successful deploy*. Day-to-day operations live in [[Operational Procedures]].

## Why Two Boxes (Not One, Not Three)

- **Two boxes, not one shared box**: staging exists to absorb risk that prod can't tolerate — bad migrations, runaway processes, load tests, half-finished features. A shared host means staging chaos can starve prod of CPU/RAM/disk. Separation is the whole point.
- **Two boxes, not a central Dokploy controller + workers**: a central controller would re-introduce the isolation leak we paid money to avoid (controller holds SSH credentials to both environments). Single-node Dokploy is also the well-trodden path with more battle-testing than the Remote Servers feature. For a solo operator, two bookmarks is not a hardship.

Each box is fully self-contained: its own Dokploy, its own Traefik, its own Postgres, its own volumes, its own SSL certificates. Losing one does not affect the other in any way.

## 1. Provision the Two VPSes

Create both servers in the Hetzner Cloud console. Use identical settings except name and purpose — matching specs makes staging a meaningful rehearsal for prod.

| Setting | `foundly-staging` | `foundly-production` |
|---|---|---|
| Provider | Hetzner Cloud | Hetzner Cloud |
| Location | Falkenstein (FSN1) | Falkenstein (FSN1) |
| Type | **CX22** (2 vCPU, 4 GB RAM, 40 GB SSD) | **CX22** (same) |
| OS | Ubuntu 24.04 LTS | Ubuntu 24.04 LTS |
| SSH key | Your public key | Your public key |
| Backups | **Enabled** | **Enabled** |
| IPv4 | Enabled | Enabled |

**Sizing rationale.** CX22 fits API + Web + Finder + Postgres + Traefik comfortably (~2–3 GB working set for the .NET containers plus Postgres shared buffers). If prod traffic outgrows it, resize in place to CX32 (8 GB) from the Hetzner console — staging stays on CX22 as the cheap rehearsal box.

**Why Falkenstein.** Closest Hetzner region to South Africa on latency. Nuremberg is equivalent — pick either, be consistent across both boxes.

**Cost.** 2 × CX22 ≈ €9/mo + backups (~€1/mo each) = ~€11/mo total.

Record the IPv4 addresses as they're assigned — we'll need both:
- `STAGING_IP`: ________________
- `PROD_IP`: ________________

## 2. Hetzner Cloud Firewall (per box)

Create **one firewall per box** (or one shared firewall attached to both — either works) in the Hetzner console. Attach on creation.

| Direction | Port | Source | Purpose |
|---|---|---|---|
| Inbound | 22 (TCP) | your home IP/32 | SSH — restrict tightly |
| Inbound | 80 (TCP) | 0.0.0.0/0, ::/0 | HTTP → HTTPS redirect via Traefik |
| Inbound | 443 (TCP) | 0.0.0.0/0, ::/0 | HTTPS via Traefik |
| Outbound | all | — | Image pulls, Let's Encrypt, GHCR |

Dokploy's admin UI on `:3000` must **never** be exposed. Access it via SSH tunnel from your workstation:

```
ssh -L 3000:localhost:3000 root@$STAGING_IP    # for staging Dokploy
ssh -L 3001:localhost:3000 root@$PROD_IP       # for prod Dokploy (use a different local port to avoid clashes)
```

Then open `http://localhost:3000` (staging) or `http://localhost:3001` (prod) in your browser.

## 3. DNS (do this before installing Dokploy)

Let's Encrypt HTTP-01 challenges fail without DNS in place. Configure A records first. Note that `staging.*` records point at `STAGING_IP` and everything else points at `PROD_IP`.

| Host | Type | Target | Purpose |
|---|---|---|---|
| `foundly.app` | A | `PROD_IP` | Web (dashboard) |
| `www.foundly.app` | A | `PROD_IP` | Web (redirects to apex) |
| `api.foundly.app` | A | `PROD_IP` | API |
| `find.foundly.app` | A | `PROD_IP` | Finder page |
| `staging.foundly.app` | A | `STAGING_IP` | Web (staging) |
| `api.staging.foundly.app` | A | `STAGING_IP` | API (staging) |
| `find.staging.foundly.app` | A | `STAGING_IP` | Finder (staging) |

Set TTL to 300 seconds during bootstrap so mistakes propagate fast. Raise to 3600 once the values are stable.

## 4. Install Dokploy (on *both* boxes)

SSH into each box and run the official install script. Do staging first — it's the rehearsal for the prod install.

```
ssh root@$STAGING_IP
curl -sSL https://dokploy.com/install.sh | sh
```

The script installs Docker, Docker Compose, Traefik, and Dokploy itself. Takes about 3 minutes. When it finishes:

1. From your workstation, open the SSH tunnel to that box (see §2).
2. Open the Dokploy UI in your browser.
3. Create the admin account — use a strong password and store it in your password manager. **Use different passwords for staging and prod Dokploy accounts** — if one leaks, the other environment is still safe.
4. Under Settings → Server, confirm the detected public IP matches the box you're on.
5. Under Settings → Registry, add `ghcr.io` with username `carlheinmostert` and a GitHub PAT scoped to `read:packages`.

Repeat the whole sequence on the prod box once staging is working.

**Why a separate PAT per box is worth considering**: if one Dokploy install is compromised, you can rotate just that PAT without touching the other. Not strictly necessary, but consistent with the isolation theme.

## 5. Create the Dokploy services (one project per box)

On each Dokploy instance, create **one project** (not two — there's nothing to share here). Each project contains four services.

### Staging Dokploy → project `foundly`

| Service | Type | Image / Engine | Internal Port | Domain |
|---|---|---|---|---|
| `postgres` | Database → PostgreSQL 16 | Dokploy-managed | 5432 | internal only |
| `foundly-api` | Application (Docker) | `ghcr.io/carlheinmostert/foundit-api:latest` | 5100 | `api.staging.foundly.app` |
| `foundly-web` | Application (Docker) | `ghcr.io/carlheinmostert/foundit-web:latest` | 5022 | `staging.foundly.app` |
| `foundly-finder` | Application (Docker) | `ghcr.io/carlheinmostert/foundit-finder:latest` | 5269 | `find.staging.foundly.app` |

### Production Dokploy → project `foundly`

| Service | Type | Image / Engine | Internal Port | Domain |
|---|---|---|---|---|
| `postgres` | Database → PostgreSQL 16 | Dokploy-managed | 5432 | internal only |
| `foundly-api` | Application (Docker) | `ghcr.io/carlheinmostert/foundit-api:latest` | 5100 | `api.foundly.app` |
| `foundly-web` | Application (Docker) | `ghcr.io/carlheinmostert/foundit-web:latest` | 5022 | `foundly.app` + `www.foundly.app` |
| `foundly-finder` | Application (Docker) | `ghcr.io/carlheinmostert/foundit-finder:latest` | 5269 | `find.foundly.app` |

For each Docker application, enable **Auto Deploy** and tick "Pull latest on deploy" — CI webhooks trigger a fresh pull of the `:latest` tag.

### Volumes (API only, each box)

The API writes QR codes and uploaded photos to `/app/uploads` inside the container. Create a named Docker volume on each box so redeploys don't wipe user uploads:

- Staging box: volume `foundly-uploads` mounted at `/app/uploads` on `foundly-api`
- Prod box: volume `foundly-uploads` mounted at `/app/uploads` on `foundly-api`

(Same name is fine — they live on different hosts and never see each other.)

### Let's Encrypt

Dokploy provisions certificates automatically when you save each service's domain. The `.app` TLD is on the HSTS preload list — there is no HTTP fallback, so certificates must issue successfully before the domain works. If a certificate fails, check the Traefik logs from Dokploy's Traefik panel on that box.

## 6. GitHub Environments and secrets

Under the repo's Settings → Environments, create two environments:

- `staging` — no required reviewers (auto-deploys on merge to main)
- `production` — add yourself as a **required reviewer**, so the prod deploy waits for manual approval

Add these secrets to each environment (values come from the Dokploy instance *on the matching box* → service → Deployments → Webhook URL):

**`staging` environment** (points at `STAGING_IP`'s Dokploy)
- `DOKPLOY_STAGING_API_WEBHOOK`
- `DOKPLOY_STAGING_WEB_WEBHOOK`
- `DOKPLOY_STAGING_FINDER_WEBHOOK`

**`production` environment** (points at `PROD_IP`'s Dokploy)
- `DOKPLOY_PROD_API_WEBHOOK`
- `DOKPLOY_PROD_WEB_WEBHOOK`
- `DOKPLOY_PROD_FINDER_WEBHOOK`

The workflow file `.github/workflows/ci-cd.yml` already references these names. CI never SSHes into either box — the webhook URLs are the only thing GitHub knows about the VPSes.

### Secret-presence gate (current state)

Until the Dokploy instances exist and the six webhook secrets are populated, every `deploy-staging` job would fail on `curl -X POST ""` and make every push to `main` go red. To avoid that, each webhook step is gated on its secret being non-empty:

```yaml
- name: Trigger Dokploy staging — API
  env:
    WEBHOOK: ${{ secrets.DOKPLOY_STAGING_API_WEBHOOK }}
  if: env.WEBHOOK != ''
  run: curl -sS -f -X POST "$WEBHOOK"
```

(GitHub Actions doesn't let you reference `secrets.*` directly in an `if:` expression, hence the `env:` indirection.) When the secrets are empty the steps **skip cleanly** — the job still reports success, so CI stays green.

**When you populate the secrets later, no workflow change is needed.** The same file starts firing the deploys the moment the environment variables are non-empty. Verify by pushing a trivial commit to `main` and watching the `deploy-staging` job run instead of skip.

## 7. Environment variables per service

Set via each service's Environment tab in Dokploy. Any variable marked **secret** should never be committed to source control. The staging and prod values should be **different** — never reuse JWT keys, DB passwords, or PayFast credentials across environments.

### foundly-api

| Variable | Staging value | Prod value | Notes |
|---|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Staging` | `Production` | Gates dev-only seeding (test user is skipped outside Development) |
| `ASPNETCORE_URLS` | `http://+:5100` | `http://+:5100` | Already in Dockerfile, safe to override |
| `ConnectionStrings__DefaultConnection` | Host=postgres; DB=foundly_staging; user/pass from staging Dokploy Postgres service | Same shape, prod Postgres creds | **secret**. Host = Dokploy internal service name |
| `Jwt__Key` | 64+ random chars | **different** 64+ random chars | **secret**. Generate fresh per env |
| `Jwt__Issuer` | `https://api.staging.foundly.app` | `https://api.foundly.app` | |
| `Jwt__Audience` | `https://staging.foundly.app` | `https://foundly.app` | |
| `FileStorage__BasePath` | `/app/uploads` | `/app/uploads` | Must match volume mount |
| `FileStorage__BaseUrl` | `/uploads` | `/uploads` | Public path prefix |
| `Cors__AllowedOrigins__0` | `https://staging.foundly.app` | `https://foundly.app` | Add one entry per origin |
| `Cors__AllowedOrigins__1` | `https://find.staging.foundly.app` | `https://find.foundly.app` | |
| `GooglePlaces__ApiKey` | `AIza…` | `AIza…` | **secret**. Restrict each key to its box IP in GCP console |
| `PayFast__MerchantId` | sandbox ID | live ID | **secret** |
| `PayFast__MerchantKey` | sandbox key | live key | **secret** |
| `PayFast__PassPhrase` | sandbox passphrase | live passphrase | **secret** |
| `PayFast__Sandbox` | `true` | `false` | |

### foundly-web

| Variable | Staging | Prod |
|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Staging` | `Production` |
| `ASPNETCORE_URLS` | `http://+:5022` | `http://+:5022` |
| `ApiBaseUrl` | `https://api.staging.foundly.app` | `https://api.foundly.app` |

### foundly-finder

| Variable | Staging | Prod |
|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Staging` | `Production` |
| `ASPNETCORE_URLS` | `http://+:5269` | `http://+:5269` |
| `ApiBaseUrl` | `https://api.staging.foundly.app` | `https://api.foundly.app` |

### postgres (both boxes)

Dokploy generates the username/password/db name when you create the service. Use **different DB names** per environment (`foundly_staging` vs `foundly_prod`) even though they live on different hosts — makes log diffing easier if you ever copy backups between them.

## 8. First deploy flow

1. Push to `main`. CI runs `build-and-test`, then `docker` builds and pushes `:latest` + `:<sha>` tags to GHCR.
2. `deploy-staging` job fires — three webhook POSTs to the staging Dokploy instance, one per service.
3. Staging Dokploy pulls the new images, runs migrations on API startup, swaps the containers.
4. Smoke test at `https://staging.foundly.app` (dashboard), `https://api.staging.foundly.app/health` (API), `https://find.staging.foundly.app` (finder).
5. When staging looks good, run **Actions → CI/CD → Run workflow** with `deploy_prod: true`. The `production` environment approval gate asks for your approval.
6. Approve → three webhook POSTs fire at the prod Dokploy instance → prod pulls the same image tag staging just validated.

## 9. Backups

Each box backs itself up independently. No cross-box dependencies.

### Database (automated, per box)

Add a root cron on each box (initially via `crontab -e`; promote to a Dokploy scheduled task once the installed version supports it):

**Staging box**:
```
0 3 * * * docker exec foundly-staging-postgres pg_dump -U foundly foundly_staging | gzip > /root/backups/foundly_staging_$(date +\%F).sql.gz
0 4 * * * find /root/backups -name 'foundly_staging_*.sql.gz' -mtime +7 -delete
```

**Prod box**:
```
0 3 * * * docker exec foundly-production-postgres pg_dump -U foundly foundly_prod | gzip > /root/backups/foundly_prod_$(date +\%F).sql.gz
0 4 * * * find /root/backups -name 'foundly_prod_*.sql.gz' -mtime +14 -delete
```

Retention: 7 days on staging (cheap rehearsal, not load-bearing), 14 days on prod.

**Offsite copy (prod only — staging is disposable)**: configure `rclone` on the prod box with a Backblaze B2 bucket and sync nightly:

```
30 3 * * * rclone copy /root/backups b2:foundly-backups/postgres-prod
```

B2 is the cheapest durable option for SA→EU egress, and 90-day retention at Foundly's data volume costs pennies.

### Uploads volume (prod only)

```
0 3 * * * tar -czf /root/backups/uploads_$(date +\%F).tar.gz -C /var/lib/docker/volumes/foundly-uploads/_data .
```

Same rclone job picks it up with `rclone copy /root/backups b2:foundly-backups/uploads-prod`.

### Restore rehearsal — the critical step

Run a restore rehearsal **the same week as go-live**. Restore a prod backup *onto* the staging box (that's exactly what the second box is for) and verify the app comes up against the restored data. An untested backup is a wish, not a backup.

## 10. Acceptance criteria (Done when)

- [ ] Both VPSes provisioned, SSH key-only access, Hetzner firewall attached to each
- [ ] All seven A records resolve correctly — `staging.*` → staging IP, rest → prod IP
- [ ] Dokploy admin UI accessible via SSH tunnel on both boxes (different local ports)
- [ ] GHCR registry configured in both Dokploy instances and test image pull succeeds on each
- [ ] Staging Dokploy: project created with all 4 services, env vars, uploads volume
- [ ] Prod Dokploy: project created with all 4 services, env vars, uploads volume
- [ ] Let's Encrypt certificates issued for all seven domains
- [ ] GitHub Environments + 6 secrets configured (3 staging, 3 prod)
- [ ] First CI run green end-to-end: build → push → staging deploy
- [ ] `https://staging.foundly.app` loads the dashboard, API health check returns 200
- [ ] Manual prod deploy via `workflow_dispatch` completes and `https://foundly.app` loads
- [ ] Database backup cron runs on both boxes and produces gzip files
- [ ] Offsite rclone sync working for prod
- [ ] **Restore rehearsal completed** — prod backup restored onto staging box successfully

## How It Relates to Existing Features

- [[Deployment Pipeline]] — describes the CI/CD side; this spec is the infra side
- [[Operational Procedures]] — day-to-day operations once this setup is complete (note: procedures now apply per-box; keep track of which Dokploy you're in)
- [[Security Hardening]] — production env var values (CORS, JWT, rate limits) must be tightened before exposing prod
