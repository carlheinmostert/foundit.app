---
name: foundit-sync
description: "Sync the FoundIt project with GitHub. Use this skill whenever the user mentions syncing FoundIt, pushing or pulling the FoundIt repo, running the daily sync, checking sync status, or anything related to the FoundIt GitHub repository sync workflow. Also triggers on phrases like 'sync my project', 'push my changes', 'pull latest', or 'run the sync' when in the context of the FoundIt project."
---

# FoundIt GitHub Sync

This skill handles the automated GitHub sync for the FoundIt project. It pulls new commits, commits local changes, pushes them, and logs the result.

## Repository Details

- **Remote:** `https://github.com/carlheinmostert/foundit.app.git`
- **Branch:** `main`
- **Token location:** `tools/github-sync/.git-sync-token` (inside the repo)
- **Log location:** `tools/github-sync/sync-log.md` (inside the repo)

## How to Run the Sync

### 1. Locate the repository

```bash
REPO=$(echo /sessions/*/mnt/FoundItGit)
```

If that returns nothing or errors, fall back to searching for a `.git` directory:

```bash
REPO=$(find /sessions -maxdepth 4 -name ".git" -type d 2>/dev/null | head -1 | sed 's|/.git||')
```

If the repo still can't be found, log the failure and stop.

### 2. Read the GitHub Personal Access Token

```bash
TOKEN=$(cat "$REPO/tools/github-sync/.git-sync-token" | tr -d '[:space:]')
```

If the file is missing or empty, log to sync-log.md: "FAILED — .git-sync-token file is missing or empty." Then stop.

### 3. Pull latest changes

```bash
git -C "$REPO" pull "https://$TOKEN@github.com/carlheinmostert/foundit.app.git" main --ff-only 2>&1
```

Capture the output. Note whether it was "Already up to date" or how many commits were pulled.

If the pull fails due to a merge conflict or non-fast-forward error, do NOT push. Log: "CONFLICT detected. No changes were pushed. Needs manual resolution." Then stop.

### 4. Check for local changes

```bash
git -C "$REPO" status --porcelain
```

### 5. Commit and push (only if there are local changes)

```bash
git -C "$REPO" add -A
git -C "$REPO" -c user.name="Cowork Sync" -c user.email="sync@cowork.local" commit -m "Daily sync — $(date '+%d %b %Y')"
git -C "$REPO" push "https://$TOKEN@github.com/carlheinmostert/foundit.app.git" main 2>&1
```

### 6. Log the result

Append an entry to `$REPO/tools/github-sync/sync-log.md` (create the file if it doesn't exist):

```
### [date and time]
- Pull: [e.g. "2 new commits" or "Already up to date"]
- Push: [e.g. "4 files committed and pushed" or "Nothing to push"]
- Issues: [e.g. "None" or description of what went wrong]
```

## Important

- Never display or log the token value.
- If any step fails, still write a log entry describing what went wrong.
- The token is gitignored and must never be committed.
