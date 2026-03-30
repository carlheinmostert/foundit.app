# FoundIt — Daily GitHub Sync Setup Guide

This guide sets up an automated daily sync between your colleague's computer and the FoundIt GitHub repository. Once done, she never needs to touch Git. She just works in her folder — Cowork handles the rest.

---

## What it does

Every weekday at 6pm, Cowork will automatically:
1. Pull any new changes from GitHub down to her computer
2. Commit and push any changes she made that day up to GitHub
3. Send Carl a WhatsApp confirming what happened (or flagging any issues)

---

## One-time setup (do this on her computer)

### Step 1 — Install Git

Check if Git is already installed by opening Terminal and typing `git --version`. If it returns a version number, skip this step.

If not installed, download Git from https://git-scm.com/downloads and install with all default options.

### Step 2 — Clone the repository

Open Terminal and run:

```bash
git clone https://github.com/carlheinmostert/foundit.app.git
```

This creates a `foundit.app` folder. Move or rename it if you want it somewhere more friendly (e.g., `FoundIt` on the Desktop). The folder name does not matter — just note where it ends up.

Set a git identity for commits from her machine (replace with her actual name and email):

```bash
git config --global user.name "Colleague Name"
git config --global user.email "colleague@email.com"
```

### Step 3 — Create a GitHub Personal Access Token (PAT)

This is the password Cowork uses to push and pull on her behalf. It is stored only on her computer and never committed to GitHub.

1. Log into GitHub as the account that has write access to `carlheinmostert/foundit.app`
2. Go to: **Settings → Developer settings → Personal access tokens → Tokens (classic)**
3. Click **Generate new token (classic)**
4. Give it a name like `cowork-sync`
5. Set expiration to **No expiration** (or 1 year — just remember to renew it)
6. Under **Select scopes**, tick **repo** (the top-level checkbox — this covers everything needed)
7. Click **Generate token** and copy it immediately (you won't see it again)

### Step 4 — Save the token

Inside the cloned repo folder, open `tools/github-sync/.git-sync-token` in any text editor and replace the placeholder text with the token you just copied. The file should contain only the token on a single line, nothing else. Save and close.

> **Important:** This file is already listed in `.gitignore` so it will never be accidentally committed to GitHub.

### Step 5 — Install Cowork and mount the folder

Install Cowork on her computer. When prompted to select a folder, select the cloned repo folder (e.g., `FoundIt` on her Desktop).

---

## Create the scheduled task (do this inside Cowork on her computer)

Open a new Cowork session and paste the following message exactly:

---

**Paste this into Cowork:**

> Create a scheduled task called `daily-foundit-sync` that runs every weekday at 6pm. Here is the exact prompt to use:
>
> ---
> You are running the daily automated GitHub sync for the FoundIt project.
>
> OBJECTIVE: Pull any new commits from GitHub, commit any local changes, push them up, and notify Carl via WhatsApp.
>
> REPOSITORY: https://github.com/carlheinmostert/foundit.app.git (branch: main)
>
> STEPS:
>
> 1. Find the local repository path by running this in Bash:
>    `REPO=$(echo /sessions/*/mnt/foundit.app)`
>    If that returns nothing or errors, try:
>    `REPO=$(find /sessions -maxdepth 4 -name ".git" -type d 2>/dev/null | head -1 | sed 's|/.git||')`
>
> 2. Read the GitHub Personal Access Token:
>    `TOKEN=$(cat "$REPO/tools/github-sync/.git-sync-token" | tr -d '[:space:]')`
>    If the file does not exist or is empty, send a WhatsApp to Carl saying: "⚠️ FoundIt sync FAILED — .git-sync-token file is missing or empty. Please check the setup." Then stop.
>
> 3. Pull latest changes from GitHub:
>    `git -C "$REPO" pull https://$TOKEN@github.com/carlheinmostert/foundit.app.git main --ff-only 2>&1`
>    - Capture the output. Note whether it was "Already up to date" or how many commits came in.
>    - If pull fails due to a merge conflict or non-fast-forward error, do NOT proceed to push. Send a WhatsApp to Carl saying: "⚠️ FoundIt sync — CONFLICT detected. No changes were pushed. Carl needs to resolve manually." Then stop.
>
> 4. Check for local changes:
>    `git -C "$REPO" status --porcelain`
>    Note the output.
>
> 5. If there are local changes:
>    a. `git -C "$REPO" add -A`
>    b. `git -C "$REPO" -c user.name="Cowork Sync" -c user.email="sync@cowork.local" commit -m "Daily sync — $(date '+%d %b %Y')"`
>    c. `git -C "$REPO" push https://$TOKEN@github.com/carlheinmostert/foundit.app.git main 2>&1`
>    Note whether push succeeded.
>
> 6. Send a WhatsApp to Carl (use the send-whatsapp skill) with a summary in this format:
>
> ```
> ✅ FoundIt sync — [date]
> 📥 Pull: [e.g. "2 new commits" or "Already up to date"]
> 📤 Push: [e.g. "4 files committed and pushed" or "Nothing to push"]
> ⚠️ Issues: None
> ```
>
> If anything went wrong, replace ✅ with ⚠️ and describe the issue clearly under Issues.

---

That's the full prompt. Cowork will confirm the task has been created and show you a schedule. It will run automatically every weekday at 6pm from that point forward.

---

## Adjusting the schedule

If you want a different time (e.g., 8am, or 7 days a week), just tell Cowork when creating the task. Example: *"…runs every day at 8am"* or *"…runs every day including weekends at 7pm"*.

---

## If something goes wrong

- **Token expired:** Generate a new PAT on GitHub (Step 3) and paste it into `.git-sync-token` again.
- **Conflict notification on WhatsApp:** This means you and your colleague both edited the same part of the same file. Open the file in the repo, look for the conflict markers (`<<<<<<<` / `=======` / `>>>>>>>`), resolve them, save, and the next day's sync will proceed normally.
- **Nothing is syncing:** Check that Cowork is installed and running on her computer, and that the scheduled task is enabled.
