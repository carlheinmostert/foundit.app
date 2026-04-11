# Operational Procedures

**GitHub Issue**: TBD
**Phase**: 6 — Launch Readiness
**Status**: Planned

## What It's Meant to Do

A single reference document for day-to-day and emergency operational procedures for the Foundly environments running on Hetzner Cloud. The infrastructure is **two independent CX22 VPSes** — one for staging, one for production — each running its own Dokploy, Docker, and Traefik. Every procedure below applies per-box: always confirm which Dokploy UI you're logged into before taking action. See [[Hetzner Setup]] for the bootstrap spec. This runbook is written for a developer who doesn't do ops every day — every procedure is step-by-step with copy-pasteable commands.

**Before running anything destructive, check the browser URL of your Dokploy tab.** Staging uses `http://localhost:3000` via SSH tunnel, prod uses `http://localhost:3001` — a different local port deliberately, so you can't accidentally mistake one for the other.

## Rollback Procedure

**When to use**: App is crashing, broken feature in production, health checks failing after a deploy.

**Primary method**: Dokploy web UI (no SSH required).

**Estimated time**: ~30 seconds from browser to recovered.

### Via Dokploy UI (preferred)

1. Open the Dokploy dashboard at `https://<vps-ip>:3000` (or your configured Dokploy domain).
2. Navigate to the affected service (e.g., foundit-api).
3. Go to the Deployments tab — previous deployments are listed with their image tags.
4. Click Redeploy on the last known working deployment.
5. Verify: `curl https://foundit.app/api/health` — confirm services are responding.
6. Investigate the failed deploy in a feature branch. Do not rush a fix to main.

### Via SSH (fallback)

Use this only if the Dokploy UI is inaccessible.

1. SSH into the VPS: `ssh root@<vps-ip>`
2. Check what's running: `docker ps` and `docker logs --tail=50 <container>` to confirm the issue.
3. Find the previous working image tag: `docker image ls | grep foundit` — look for the previous tag.
4. Update the service via Docker CLI or Dokploy's CLI tools.
5. Verify: `curl https://foundit.app/api/health` — confirm services are responding.
6. Investigate the failed deploy in a feature branch. Do not rush a fix to main.

## Viewing Logs

### Via Dokploy UI (preferred)

1. Open the Dokploy dashboard.
2. Navigate to the service.
3. Go to the Logs tab — live streaming and historical logs are available.

### Via SSH (fallback)

- **Specific container**: `docker logs --tail=100 <container-name>`
- **Follow live**: `docker logs -f <container-name>`
- **Since a time**: `docker logs --since="2025-01-15T10:00:00" <container-name>`

## Restarting a Single Service

### Via Dokploy UI (preferred)

1. Open the Dokploy dashboard.
2. Navigate to the service.
3. Click Redeploy (redeploys the current image tag).
4. Check the Logs tab to confirm the service started cleanly.

### Via SSH (fallback)

1. `docker restart <container-name>` (replace with the container name).
2. Verify with `docker ps` — status should be "Up".
3. Check logs: `docker logs --tail=20 <container-name>`

## Database Backup (Manual)

### Emergency manual backup

1. `docker exec <postgres-container> pg_dump -U foundit foundit_db > backup_$(date +%Y%m%d_%H%M%S).sql`
2. Copy off the VPS: `scp root@<vps-ip>:/path/to/backup_*.sql ./`

### Restore from backup

1. `docker exec -i <postgres-container> psql -U foundit foundit_db < backup_file.sql`

**Warning**: Restore overwrites current data. Only use in an emergency.

## Database Migrations

When a deploy includes EF Core migrations:

1. Migrations run automatically on API startup via `context.Database.Migrate()`.
2. Check API logs after deploy — use the Dokploy Logs tab or: `docker logs --tail=30 <api-container> | grep -i migrat`
3. If migration fails, the API will fail to start. Follow the Rollback Procedure above.
4. **Never** run migrations manually unless the automatic approach has failed.

## Admin User Management

### Promoting a user to Admin

The system uses role-based access control with two roles: **Admin** and **User**. Every registered account gets the User role automatically. Admin promotion is done via environment variable.

**Via Dokploy UI (preferred)**:

1. The user must first register a normal account via the FoundIt dashboard.
2. Open the Dokploy dashboard.
3. Navigate to the **foundit-api** service.
4. Go to the **Environment** tab.
5. Add or update: `FOUNDIT_ADMIN_EMAIL=user@example.com`
6. Save and redeploy the service.
7. Check logs to confirm: look for `Admin bootstrap: promoted user@example.com to Admin role.`
8. The role persists in the database — you can optionally remove the env var after promotion.

**Via SSH (fallback)**:

1. SSH into the VPS: `ssh root@<vps-ip>`
2. Set the env var on the API container and restart it.
3. Verify in logs: `docker logs --tail=10 <api-container> | grep "Admin bootstrap"`

### Promoting additional admins

The env var supports one email at a time. To promote multiple users:

1. Set `FOUNDIT_ADMIN_EMAIL` to the first email, redeploy.
2. Change it to the second email, redeploy.
3. Repeat as needed. Each promotion is permanent — previous admins keep their role.

### What Admin role controls

- Access to the Admin hub (`/admin`) in the dashboard
- Ability to create, update, and delete tag variants via the API
- The Admin nav link visibility in the user dropdown menu
- Future admin-only features will use the same role

### Production environment variables for auth

These should be configured in Dokploy for the **foundit-api** service:

| Variable | Purpose | Example |
|----------|---------|---------|
| `Jwt__Key` | JWT signing key (min 32 chars, must not be the dev default) | Generate with `openssl rand -base64 48` |
| `FOUNDIT_ADMIN_EMAIL` | Email of user to promote to Admin on startup | `carl@example.com` |

**Important**: The API will refuse to start in non-Development environments if the JWT key is the default dev key or shorter than 32 characters.

## Secrets Management

### Adding a new secret (e.g., WhatsApp API key)

**Via Dokploy UI (preferred)**:

1. Open the Dokploy dashboard.
2. Navigate to the affected service.
3. Go to the Environment tab.
4. Add the new variable: `WHATSAPP_API_KEY=<value>`
5. Save and redeploy the service.
6. Verify in logs that the service picked up the new config.

**Via SSH (fallback)**:

1. SSH into the VPS: `ssh root@<vps-ip>`
2. Use `dokploy` CLI or edit the environment directly.
3. Restart the affected container.

### Rotating an existing secret

1. Same steps as above, but update the existing value.
2. **JWT signing key rotation** will log out all users — do this during low-traffic hours.
3. **DB password rotation** requires updating both the service env var AND the PostgreSQL user — coordinate carefully.

## SSL / Reverse Proxy

Dokploy manages Traefik and SSL certificates automatically. No manual certificate renewal or reverse proxy configuration is needed.

If SSL issues arise:

1. Check Traefik logs in Dokploy's Traefik service panel.
2. Verify DNS A records point to the VPS IP.
3. Confirm the domain is configured in the Dokploy service settings.

## SSH Access

Connecting to the VPS (fallback — prefer the Dokploy UI for routine operations):

- `ssh root@<vps-ip>` (using the key stored in GitHub Actions secrets)
- Dokploy dashboard: `https://<vps-ip>:3000`

If locked out:

- Use Hetzner Cloud Console, then Server, then Rescue mode.
- Or reset the root password via Hetzner Cloud Console.

## Monitoring

- **Dokploy built-in**: container status, resource usage, and logs visible in the Dokploy dashboard.
- **External health check**: Uptime Kuma (can run as a Dokploy service) monitoring `https://foundit.app/api/health`.
- **Manual checks via SSH**: `df -h` (disk), `free -m` (memory), `docker ps` (containers).

## How It Relates to Existing Features

- [[Deployment Pipeline]] — the CI/CD pipeline automates the standard deploy flow via Dokploy. Rollback and emergency procedures use the Dokploy UI, with SSH as a fallback.
- [[Security Hardening]] — secrets management procedures must follow security best practices. Dokploy's environment variable UI keeps secrets out of source control.
- [[Branch Strategy]] — all fixes should go through feature branches and PRs, even hotfixes.
- [[Authentication]] — admin promotion and JWT key requirements are documented in the Admin User Management section above.

## Open Questions

- Should database backups be automated via cron, and if so, what retention policy?
- Should there be a runbook for scaling up (upgrading from CX22 to CX32)?
