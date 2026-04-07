# Branch Strategy

**GitHub Issue**: TBD
**Phase**: 6 — Launch Readiness
**Status**: Planned

## What It's Meant to Do

Define the Git branching model for FoundIt so that developers can push freely without triggering production deployments, while keeping the path to production simple and predictable.

## Branch Model

**Two-tier model**: `main` + short-lived feature branches.

```
feature/add-payments   ──PR──►  main  ──auto──►  deploy to production
bugfix/finder-crash    ──PR──►  main  ──auto──►  deploy to production
```

### Rules

1. **`main` is always deployable.** Every commit on main represents a production-ready state. Merges to main trigger the full CI/CD pipeline including deployment.
2. **All work happens on feature branches.** Create a branch from main for every task, bug fix, or experiment. Name it descriptively: `feature/`, `bugfix/`, `chore/`, `docs/`.
3. **Push to feature branches freely.** Pushes to any branch other than main run CI only (checkout, build, test) — no Docker build, no deploy.
4. **Merge via Pull Request.** Open a PR to main when the feature is ready. The PR must pass CI (build + test) before merging.
5. **No direct pushes to main.** Configure GitHub branch protection to enforce this.

### Branch Naming Convention

| Prefix | Use |
|---|---|
| `feature/` | New functionality |
| `bugfix/` | Bug fixes |
| `chore/` | Config, dependency updates, refactoring |
| `docs/` | Documentation changes |
| `hotfix/` | Urgent production fixes (still goes through PR, but expedited) |

### What We Don't Need (Yet)

- **`develop` branch** — only useful for teams with release trains and parallel streams
- **`release/*` branches** — overkill until there are staged rollouts or multiple environments
- **Git tag-based deploys** — adds ceremony without benefit at this team size; merge-to-main is the deploy trigger

## CI/CD Integration

The pipeline responds to two triggers:

| Trigger | Pipeline Stages |
|---|---|
| **Push to feature branch / PR opened** | Checkout → Build → Test |
| **Merge to main** | Checkout → Build → Test → Docker Build → Push to GHCR → Dokploy auto-deploys from GHCR → Verify |

This means:
- Feature branch pushes validate code quality without deploying
- Only code that passes CI and is merged to main reaches production
- The deploy stage is handled by Dokploy: it detects new images in GHCR and deploys them automatically — no SSH or manual `docker compose` commands in the pipeline
- The deploy pipeline runs exactly once per merge, not on every push

## How It Relates to Existing Features

- [[Deployment Pipeline]] — the branch strategy determines when the deployment pipeline runs. The pipeline spec must be updated to reflect the dual-trigger model (PR = CI only, merge = full deploy). Dokploy handles the deploy stage after images are pushed to GHCR.
- [[Security Hardening]] — branch protection on main prevents accidental direct pushes. GitHub branch protection rules should require: passing CI status checks, at least one approval (optional for solo dev), and no force pushes.

## GitHub Branch Protection Setup

When ready to enforce, configure these settings on the `main` branch:

1. **Require status checks to pass before merging** — select the CI workflow
2. **Require branches to be up to date before merging** — prevents merge conflicts in production
3. **Do not allow force pushes** — protects deployment history
4. **Do not allow deletions** — main must always exist

For a solo developer, requiring PR reviews is optional — the CI gate is the primary quality check.

## Open Questions

- Should hotfixes bypass the PR process? Even for urgent fixes, a quick PR with CI validation is safer than a direct push. The overhead is minimal.
- Should stale feature branches be auto-deleted after merge? GitHub has a setting for this — recommended to keep the branch list clean.
- Should the CI workflow run on draft PRs? Running on draft PRs gives early feedback but uses GitHub Actions minutes. Recommend yes for a small project.
