# FoundIt Sync — Bootstrap Instructions

Follow these steps once on Anya's machine to get auto-sync working.

---

## Step 1 — Copy the files

Copy these two items from your USB / AirDrop into her repo folder:

| What | Where on her machine |
|------|----------------------|
| `sync git` folder (the whole folder) | Into the root of her repo |
| `.gitignore` | Into the root of her repo |

Her repo root is wherever her FoundIt folder lives, e.g. `/Users/anjaberkowitz/FoundIt`

---

## Step 2 — Make the script executable

Open Terminal and run this exact command:

```
chmod +x ~/[her-repo-path]/sync\ git/manual-sync.command
```

Replace `[her-repo-path]` with the actual path to her repo folder.

---

## Step 3 — Test it once

Still in Terminal, run:

```
~/[her-repo-path]/sync\ git/manual-sync.command
```

If it exits silently with no message, it worked. If something is wrong,
check the log file at: `sync git/sync-logs/sync-logs.log`

---

## Step 4 — Set up the scheduler

This is handled separately — see the launchd setup (not yet built).
Once done, the script will fire automatically every 5 minutes.
Anya will never need to touch anything.

---

## That's it

Once the scheduler is running, Anya just works normally in Finder.
Everything syncs automatically in the background.
