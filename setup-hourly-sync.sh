#!/bin/bash
# FoundIt — Hourly GitHub Sync Setup
# Run this script once to install an hourly cron job that pulls and pushes.

set -e

# Resolve paths
REPO_DIR="/Users/anjaberkowitz/FoundItGit"
GIT="$(which git)"

CRON_CMD="0 * * * * cd \"$REPO_DIR\" && $GIT pull origin main && $GIT push origin main >> \"$REPO_DIR/sync.log\" 2>&1"

# Check for existing FoundIt cron entry
if crontab -l 2>/dev/null | grep -q "foundit"; then
  echo "An existing FoundIt cron job was found. Replacing it."
  crontab -l 2>/dev/null | grep -v "foundit" | crontab -
fi

# Install the new cron job
(crontab -l 2>/dev/null; echo "$CRON_CMD  # foundit") | crontab -

echo ""
echo "Done! Hourly sync installed."
echo "  Repo:    $REPO_DIR"
echo "  Git:     $GIT"
echo "  Log:     $REPO_DIR/sync.log"
echo ""
echo "Verify with:  crontab -l"
echo "Remove with:  crontab -l | grep -v foundit | crontab -"
