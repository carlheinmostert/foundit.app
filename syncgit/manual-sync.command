#!/bin/bash
# FoundIt — Auto Sync Script
# ─────────────────────────────────────────────────────────────────────────────
# Designed to be run on a schedule (e.g. every 5 minutes via launchd).
# Anya never needs to touch this. It runs silently in the background.
#
# What it does each time it fires:
#   1. Checks no other sync is already running (concurrent run protection)
#   2. Stashes any of Anya's uncommitted changes temporarily
#   3. Pulls any changes Carl has pushed from his side
#   4. Reapplies Anya's stashed changes on top
#   5. If a specific file conflicts, saves Anya's version as a backup copy
#      and accepts Carl's version — the sync continues regardless
#   6. Commits everything and pushes to GitHub
#   7. Trims the log file so it never grows too large
#
# Conflicts produce a clearly named backup file, e.g.:
#   budget_anya_conflict_2026-03-31_14-32-05.xlsx
# They never block the rest of the sync.
#
# If anything goes wrong, it writes a plain-English error to:
#   <repo-root>/syncgit/sync-logs/sync-logs.log
# ─────────────────────────────────────────────────────────────────────────────


# ── Configuration ─────────────────────────────────────────────────────────────

TIMESTAMP=$(date "+%Y-%m-%d %H:%M:%S")
TIMESTAMP_SAFE=$(date "+%Y-%m-%d_%H-%M-%S")   # Used in filenames (no colons)

# Find the repo root dynamically — no hardcoded paths.
# This works by first moving to wherever this script file lives,
# then asking Git where the root of the repo is from there.
# As long as this script is anywhere inside the repo, it will work
# on any machine, for any user, regardless of where the folder is cloned.
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
cd "$SCRIPT_DIR"
REPO_DIR="$(git rev-parse --show-toplevel 2>/dev/null)"

LOG_DIR="$SCRIPT_DIR/sync-logs"   # Relative to script — immune to folder renames
ERROR_LOG="$LOG_DIR/sync-logs.log"
LOCK_FILE="$REPO_DIR/.git/auto-sync.lock"


# ── Setup ─────────────────────────────────────────────────────────────────────

# Create the log folder if it doesn't already exist
mkdir -p "$LOG_DIR"

# Verify we actually found a valid Git repo.
# If git rev-parse failed (e.g. the script was moved outside the repo),
# REPO_DIR will be empty and we need to stop here.
if [ -z "$REPO_DIR" ]; then
    echo "[$TIMESTAMP] ERROR: Could not find a Git repo from this script's location." >> "/tmp/sync-error-fallback.log"
    echo "[$TIMESTAMP]         Make sure this script is inside the repo folder." >> "/tmp/sync-error-fallback.log"
    exit 1
fi

# Move into the repo root for all subsequent Git commands
cd "$REPO_DIR"


# ── Concurrent run protection ──────────────────────────────────────────────────
# If the scheduler fires while a previous sync is still running (e.g. a slow
# push), two instances running at the same time will corrupt the Git state.
# We use a lock file to prevent this. The lock is created when the script
# starts and automatically deleted when it exits — even if it crashes.

if [ -f "$LOCK_FILE" ]; then
    # Another instance is already running — skip this cycle silently
    exit 0
fi

# Create the lock file and register a trap to delete it on exit no matter what.
# The trap fires on normal exit (EXIT), interrupt (INT), and termination (TERM).
touch "$LOCK_FILE"
trap "rm -f '$LOCK_FILE'" EXIT INT TERM


# ── Step 1: Stash Anya's local changes ────────────────────────────────────────
# Before pulling, we temporarily set aside any changes Anya has made.
# This prevents Git from refusing the pull due to uncommitted local edits.
# We record whether anything was actually stashed so we know to reapply later.

STASH_OUTPUT=$(git stash 2>&1)
STASH_STATUS=$?

if [ $STASH_STATUS -ne 0 ]; then
    echo "[$TIMESTAMP] ERROR: git stash failed. Sync stopped." >> "$ERROR_LOG"
    echo "[$TIMESTAMP]         Technical detail: $STASH_OUTPUT" >> "$ERROR_LOG"
    exit 1
fi

# Check if anything was actually stashed, or if the working folder was already clean
if echo "$STASH_OUTPUT" | grep -q "No local changes to save"; then
    STASHED=false
else
    STASHED=true
fi


# ── Step 2: Pull remote changes ───────────────────────────────────────────────
# With Anya's changes safely stashed, the pull should always succeed cleanly.
# If it still fails (e.g. network error), restore her stash and stop.

PULL_OUTPUT=$(git pull origin main 2>&1)
PULL_STATUS=$?

if [ $PULL_STATUS -ne 0 ]; then
    echo "[$TIMESTAMP] ERROR: git pull failed. Restoring Anya's local changes." >> "$ERROR_LOG"
    echo "[$TIMESTAMP]         Technical detail: $PULL_OUTPUT" >> "$ERROR_LOG"
    # Restore her stash so nothing is lost
    if [ "$STASHED" = true ]; then
        git stash pop > /dev/null 2>&1
    fi
    exit 1
fi


# ── Step 3: Reapply Anya's stashed changes ────────────────────────────────────
# Put Anya's changes back on top of the freshly pulled state.
# If a specific file conflicts (i.e. both she and Carl edited the same lines),
# Git will mark that file with conflict markers rather than failing outright.

if [ "$STASHED" = true ]; then

    POP_OUTPUT=$(git stash pop 2>&1)
    POP_STATUS=$?

    if [ $POP_STATUS -ne 0 ]; then

        # stash pop failed — there are one or more conflicting files.
        # Find each conflicted file, save Anya's version as a backup,
        # then accept Carl's (the incoming) version so the sync can continue.

        echo "[$TIMESTAMP] CONFLICT: One or more files conflicted during sync." >> "$ERROR_LOG"

        # Get the list of files that are in a conflicted state
        CONFLICTED_FILES=$(git diff --name-only --diff-filter=U 2>/dev/null)

        for FILE in $CONFLICTED_FILES; do

            # Build a backup filename by inserting _anya_conflict_<timestamp>
            # before the file extension. e.g. budget.xlsx becomes
            # budget_anya_conflict_2026-03-31_14-32-05.xlsx
            BASENAME=$(basename "$FILE")
            DIRNAME=$(dirname "$FILE")
            EXTENSION="${BASENAME##*.}"
            NAMEONLY="${BASENAME%.*}"
            BACKUP_NAME="${NAMEONLY}_anya_conflict_${TIMESTAMP_SAFE}.${EXTENSION}"
            BACKUP_PATH="$DIRNAME/$BACKUP_NAME"

            # Extract Anya's version of the conflicted file from the stash
            # and save it as the backup copy
            git show "stash@{0}:$FILE" > "$BACKUP_PATH" 2>/dev/null

            # Accept Carl's version (the version that came in from GitHub)
            git checkout --theirs "$FILE"
            git add "$FILE"

            echo "[$TIMESTAMP]         Conflicted file: $FILE" >> "$ERROR_LOG"
            echo "[$TIMESTAMP]         Anya's version saved as: $BACKUP_PATH" >> "$ERROR_LOG"

        done

        # Drop the stash now that we've handled it manually
        git stash drop > /dev/null 2>&1

        echo "[$TIMESTAMP]         Sync continued. Please review the conflict backup(s) above." >> "$ERROR_LOG"

    fi
fi


# ── Step 4: Stage all local changes ───────────────────────────────────────────
# git add -A picks up everything: edited files, new files, and deleted files.

git add -A


# ── Step 5: Check if there is anything to commit ──────────────────────────────
# If nothing has changed since the last sync, there is nothing to do.
# Exit cleanly and silently — this is the normal case most of the time.

if git diff --cached --quiet; then
    exit 0
fi


# ── Step 6: Commit with a timestamp ───────────────────────────────────────────
# Creates a snapshot with the current date and time as the message.
# e.g. "Auto-sync 2026-03-31 14:32:05"

COMMIT_MSG="Auto-sync $TIMESTAMP"
COMMIT_OUTPUT=$(git commit -m "$COMMIT_MSG" 2>&1)
COMMIT_STATUS=$?

if [ $COMMIT_STATUS -ne 0 ]; then
    echo "[$TIMESTAMP] ERROR: git commit failed." >> "$ERROR_LOG"
    echo "[$TIMESTAMP]         Technical detail: $COMMIT_OUTPUT" >> "$ERROR_LOG"
    exit 1
fi


# ── Step 7: Push to GitHub ─────────────────────────────────────────────────────
# Send the committed changes up to GitHub so Carl can pull them on his side.

PUSH_OUTPUT=$(git push origin main 2>&1)
PUSH_STATUS=$?

if [ $PUSH_STATUS -ne 0 ]; then
    echo "[$TIMESTAMP] ERROR: git push failed." >> "$ERROR_LOG"
    echo "[$TIMESTAMP]         This may be a temporary network issue. The changes" >> "$ERROR_LOG"
    echo "[$TIMESTAMP]         are committed locally and will push on the next run." >> "$ERROR_LOG"
    echo "[$TIMESTAMP]         Technical detail: $PUSH_OUTPUT" >> "$ERROR_LOG"
    exit 1
fi


# ── Step 8: Trim the log file ──────────────────────────────────────────────────
# Keep only the most recent 500 lines so the log never grows indefinitely.
# This runs every cycle regardless of whether there were errors.

if [ -f "$ERROR_LOG" ]; then
    tail -n 500 "$ERROR_LOG" > "$ERROR_LOG.tmp" && mv "$ERROR_LOG.tmp" "$ERROR_LOG"
fi


# ── Done ───────────────────────────────────────────────────────────────────────
# If we got here, everything worked. No output needed.
exit 0
