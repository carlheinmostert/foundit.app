# Hetzner Walkthrough — First-Time Console Guide

**Companion to**: [[Hetzner Setup]]
**Purpose**: A click-by-click, screen-by-screen walkthrough for a first-time Hetzner Cloud user, so you never have to guess which button to press.

> Read the whole thing once before you start clicking. It will take you about 45–60 minutes end-to-end if nothing goes wrong, or 2 hours if ID verification holds up your account.

---

## Part 0 — Before you touch Hetzner

You need three things ready before you log into Hetzner, or you'll get blocked halfway.

### 0.1 A payment method

Hetzner is not a free tier. They bill monthly. Have a **credit card** ready (SEPA direct debit also works if you have an EU bank). Two CX22 servers + backups is about **€11/month** total — they don't charge upfront, they invoice at month-end.

### 0.2 A government ID (maybe)

First-time Hetzner accounts sometimes get held for **identity verification**. They may ask you to upload a passport or driver's licence and occasionally do a short video call. **This can delay your first server by hours or even a day**. It's not happening because you did anything wrong — it's just their fraud prevention. Don't panic. Have ID handy.

### 0.3 An SSH key on your Mac

You need an SSH keypair on your workstation so Hetzner can install the public half on the servers and you can log in without a password. Open Terminal on your Mac and check if you already have one:

```
ls -la ~/.ssh/
```

If you see `id_ed25519` and `id_ed25519.pub` (or `id_rsa` / `id_rsa.pub`), you already have a key — skip to §0.4.

If you don't have one, generate a new one:

```
ssh-keygen -t ed25519 -C "carl@foundly-hetzner"
```

Press Enter at every prompt (accept default location, no passphrase is fine for now — you can add one later if you want). This creates two files in `~/.ssh/`:
- `id_ed25519` — **private key, never share this, never commit it**
- `id_ed25519.pub` — public key, this is what you paste into Hetzner

### 0.4 Copy your public key to the clipboard

```
pbcopy < ~/.ssh/id_ed25519.pub
```

Now your clipboard holds a single line starting with `ssh-ed25519 AAAA…` and ending with the comment you set. Don't paste anywhere yet — just keep it in your clipboard. If you lose it, re-run the command any time.

### 0.5 Know your current public IP

You'll lock SSH to your current IP in the firewall rule. Find it:

```
curl -4 ifconfig.me
```

Write it down. Call it `MY_IP` for the rest of this walkthrough.

> **Gotcha**: if your home internet has a dynamic IP (most residential ISPs), this IP will change every few days or after a router reboot. When you can no longer SSH in, the fix is to update the firewall rule with your new IP — not to panic. Section 6.4 covers this.

---

## Part 1 — Create a Hetzner Cloud account

### 1.1 Sign up

Go to **https://accounts.hetzner.com/signUp** in your browser.

Fill in the form:
- Email
- Password (use your password manager)
- Agree to terms

You'll get a confirmation email. Click the link in it.

### 1.2 Log into Hetzner Cloud Console

After confirming, go to **https://console.hetzner.cloud**. Log in with the same credentials.

**What you'll see**: a mostly empty page headed "Welcome to Hetzner Cloud" with a single blue button **"New project"** in the middle. If you instead see a message about account verification or billing, follow their instructions first — §0.2 territory.

### 1.3 Add a payment method

Before the first server boots, add payment. Look for your **name in the top-right corner** → click it → a dropdown appears → click **"Billing"**. You land on a page titled "Billing" with several tabs. Go to the **"Payment method"** tab and add your credit card or SEPA details.

Save. Go back to the Cloud Console (top-left "Cloud" logo).

### 1.4 Identity verification

Occasionally Hetzner will interrupt you with a modal demanding ID. If it happens, just follow the prompts — upload a passport/ID scan, wait for the email saying you're cleared. This can take anywhere from 5 minutes to 24 hours. **Stop here until it's done**. Don't try to create servers during this period — it'll fail confusingly.

---

## Part 2 — Create a Project

Projects are how Hetzner groups resources. Everything you create lives inside a project.

### 2.1 Click "New project"

From the console landing page, click **"+ New project"** (big blue button).

### 2.2 Name it

A modal pops up asking for a project name. Type: **`Foundly`**

Click **Add project**.

You land inside the Foundly project. From now on, the whole left sidebar is scoped to this project.

### 2.3 What the left sidebar looks like

Memorise this layout — you'll use it constantly:

```
Foundly (project name, top of sidebar)
├── Servers               ← where your VPSes live
├── Load Balancers        ← not needed
├── Volumes               ← extra block storage, not needed
├── Networks              ← private networks, not needed
├── Floating IPs          ← movable IPs, not needed
├── Primary IPs           ← IPs attached to servers
├── Firewalls             ← YOU WILL USE THIS
├── Certificates          ← TLS certs, not needed (Dokploy handles it)
├── Placement Groups      ← not needed
├── ISO Images            ← not needed
├── Snapshots             ← manual backups, not needed
├── Security              ← YOU WILL USE THIS (SSH keys live here)
│   ├── SSH Keys
│   └── API Tokens
├── Activity              ← audit log
└── Graphs                ← usage metrics
```

---

## Part 3 — Add your SSH key

**Do this before creating servers** so you can select it during server creation.

### 3.1 Open the SSH keys page

Left sidebar → **Security** → **SSH Keys**.

### 3.2 Add the key

You'll see an empty page with a button **"Add SSH key"**. Click it.

A modal opens with two fields:
- **SSH Key**: big textarea. Paste your public key here (it's still in your clipboard from §0.4 — paste with ⌘V).
- **Name**: give it a friendly name like `carl-macbook`.

Click **Add SSH key**.

### 3.3 Verify it's there

The key now appears in the list with its fingerprint (a `SHA256:…` string) and the name you gave it. You'll reference this later. If the fingerprint doesn't match what `ssh-keygen -lf ~/.ssh/id_ed25519.pub` prints on your Mac, you pasted the wrong thing — delete and re-add.

---

## Part 4 — Create the staging server

We're creating the staging box first deliberately. It's the rehearsal for the prod install. If you break something here, who cares — you haven't spent a cent on prod yet and nothing real depends on it.

### 4.1 Open the Servers page

Left sidebar → **Servers**. You'll see an empty page headed "Servers" with a blue button **"Add Server"**. Click it.

### 4.2 Fill in the Create Server form

The Create Server page is one long vertical form. Work through it top to bottom.

#### Location

You'll see cards with flags for each datacentre: **Nuremberg (NBG1)**, **Falkenstein (FSN1)**, **Helsinki (HEL1)**, **Ashburn (ASH)**, **Hillsboro (HIL)**, **Singapore (SIN)**.

Click **Falkenstein (FSN1)**. It highlights with a blue border.

> Why Falkenstein: closest to South Africa on latency. Nuremberg is equivalent — pick either, but be consistent across both boxes.

#### Image

Tabs across the top: **OS images**, **Apps**, **Backups**, **Snapshots**, **ISO Images**.

Stay on the **OS images** tab. You'll see a row of OS logos. Click **Ubuntu**, then click the **24.04** version tile to select it.

#### Type

Tabs: **Shared vCPU** and **Dedicated vCPU**. Stay on **Shared vCPU**.

Sub-tabs below: **Intel** (CX), **AMD** (CPX), **Arm64** (CAX). Click **Intel (CX)**.

You'll see a row of cards: **CX22**, **CX32**, **CX42**, **CX52**. Each shows vCPU/RAM/storage/price.

Click **CX22** (2 vCPU, 4 GB RAM, 40 GB SSD, ~€4.51/mo).

#### Networking

A section titled **"Networking"** with two toggles:
- **Public IPv4**: leave **ON** (needed — DNS A records point here)
- **Public IPv6**: leave **ON** (harmless, free)

Below that is **"Private networks"** — ignore it, don't attach anything.

#### SSH keys

A section titled **"SSH keys"** with a list showing the key you added in §3. Click the checkbox next to `carl-macbook` so it's ticked.

> **Critical**: if you skip this, the server will be created with a random root password emailed to you, and you'll have to reset to key-based auth manually. Don't skip.

#### Volumes

Skip. Don't add any volumes — Dokploy creates Docker volumes on the main disk, which is enough.

#### Firewalls

Skip for now — we'll create the firewall in Part 5 and apply it to both servers at once. Leave this section empty.

#### Backups

A section with a single toggle: **"Enable backups (+20%)"**. **Turn this ON**.

> This is the single most important checkbox on the page. Hetzner takes daily snapshots of the whole server and keeps 7. It's cheap insurance — roughly €0.90/mo extra for a CX22. If the server breaks in a way Dokploy can't fix, you rollback the entire disk from Hetzner's console and you're back in minutes instead of rebuilding from scratch.

#### Placement groups

Skip. Not relevant for single-server projects.

#### Labels

Skip. Optional metadata, nothing you need.

#### Cloud config

Skip. Leave the textarea empty.

#### Name

Text field at the bottom. Type: **`foundly-staging`**

#### Sidebar (right side of the page)

As you've been filling the form, a sidebar on the right has been updating with a running cost summary. It should say something like:

```
Location:   Falkenstein
Image:      Ubuntu 24.04
Type:       CX22
Networking: IPv4 + IPv6
Backups:    enabled
Monthly:    € 5.41
Hourly:     € 0.009
```

Double-check:
- Type is **CX22** (not CX32 or CPX31 — I sent you down the CPX31 path earlier, we corrected it)
- Backups is **enabled**
- Name is **foundly-staging**

### 4.3 Click "Create & Buy Now"

Bottom-right of the sidebar: the blue **"Create & Buy Now"** button. Click it.

> Yes, "Buy Now" feels ominous. You're not buying a year upfront — you're authorising hourly billing that starts now. The price is €0.009/hour. If you created the server by mistake, you can delete it in 5 minutes and you'll owe about €0.001.

### 4.4 Watch it provision

You'll see a progress screen: "Creating server…" for 30–60 seconds. Then it redirects to the server's detail page showing:

- A big status pill: **"Running"** in green
- The **IPv4 address** prominently displayed (something like `49.12.xxx.xxx`)
- Tabs: Overview / Graphs / Networking / Backups / Snapshots / ISO Images / Rescue / Firewalls / Placement / History

**Write down that IPv4 address right now**. This is `STAGING_IP`.

`STAGING_IP = _______________________________`

### 4.5 Test SSH access

Back on your Mac, in Terminal:

```
ssh root@<STAGING_IP>
```

First time you connect, SSH will ask:

```
The authenticity of host '49.12.xxx.xxx' can't be established.
ED25519 key fingerprint is SHA256:…
Are you sure you want to continue connecting (yes/no/[fingerprint])?
```

Type **`yes`** and press Enter. If you're then dropped into a `root@foundly-staging:~#` prompt, **you're in**. Congratulations, you own a cloud server.

Type `exit` to log out.

> **If this fails**: the most common cause is that you selected the wrong SSH key during server creation, or none at all. Delete the server (§7 for how) and start over — you'll waste 5 cents.

---

## Part 5 — Create the production server (repeat of Part 4)

Go back to **Servers** in the left sidebar and click **"Add Server"** again. Follow Part 4 exactly, with these changes:

- **Name**: `foundly-production`
- Everything else identical: Falkenstein, Ubuntu 24.04, CX22, IPv4+IPv6, same SSH key, backups enabled

Click **Create & Buy Now**. Wait for green "Running" status. Write down the IPv4.

`PROD_IP = _______________________________`

Test SSH:

```
ssh root@<PROD_IP>
```

Accept the fingerprint, confirm you land at a root prompt, type `exit`.

> **You now have two empty Ubuntu boxes costing ~€11/month combined**. Nothing's running on them yet except the bare OS and Hetzner's monitoring agent. Next step: lock down the network so only you can SSH in.

---

## Part 6 — Create and attach the firewall

### 6.1 Open the Firewalls page

Left sidebar → **Firewalls**. Click **"Create Firewall"**.

### 6.2 Fill in the firewall form

**Name**: `foundly-web`

The form has two sections: **Inbound Rules** and **Outbound Rules**. Outbound is empty by default (which means "allow all outbound") — leave it that way.

For **Inbound Rules**, you'll add three rules. Click **"Add rule"** to create each one.

#### Rule 1 — SSH from your IP only

- **Protocol**: TCP
- **Port**: `22`
- **Source IPs**: `<MY_IP>/32` (replace with the IP from §0.5, literally — e.g. `102.65.xxx.xxx/32`)
- **Description**: `SSH from Carl home`

Click **Add**.

#### Rule 2 — HTTP from anywhere

- **Protocol**: TCP
- **Port**: `80`
- **Source IPs**: leave the two default entries (`0.0.0.0/0` and `::/0`) — these mean "all IPv4" and "all IPv6"
- **Description**: `HTTP (redirect to HTTPS via Traefik)`

Click **Add**.

#### Rule 3 — HTTPS from anywhere

- **Protocol**: TCP
- **Port**: `443`
- **Source IPs**: `0.0.0.0/0`, `::/0` (defaults)
- **Description**: `HTTPS via Traefik`

Click **Add**.

### 6.3 Apply the firewall to both servers

Below the rules there's a section **"Apply to Resources"**. You can choose "Apply to Resources" with two sub-options: **"Apply to label selector"** or **"Apply to servers"**. Pick **"Apply to servers"** and select both:
- ✅ `foundly-staging`
- ✅ `foundly-production`

Click **Create Firewall** at the bottom.

### 6.4 Verify it's attached

After creation, you're back on the Firewalls list page. The `foundly-web` firewall should show "2 servers" in the "Applied to" column.

Click into each server (Servers → foundly-staging → Firewalls tab) and confirm `foundly-web` appears in the list.

Now test SSH still works:

```
ssh root@<STAGING_IP>
```

If you get in: firewall rule 1 is correct. Exit.

If you **don't** get in, it means your IP changed or you typed it wrong. Go back to Firewalls → `foundly-web` → edit rule 1 → update the source IP. Don't remove the firewall — that would leave the box exposed.

> **Dynamic IP problem**: if your home IP changes frequently, the pragmatic workaround is to temporarily widen rule 1 to `0.0.0.0/0` while you work, then tighten it back when done. It's not ideal, but it beats locking yourself out. Alternative: use Hetzner's **Web Console** (Servers → foundly-staging → top-right "Console" button) — it opens a browser-based terminal that bypasses SSH entirely and works even if the firewall is blocking you. Save that trick for emergencies.

---

## Part 7 — What's next (not in this walkthrough)

At this point you have:
- ✅ Hetzner account with payment on file
- ✅ Two Ubuntu 24.04 boxes running in Falkenstein
- ✅ Your SSH key installed on both
- ✅ Firewall locking down everything except SSH (from your IP) and HTTP/HTTPS (from the world)
- ✅ Daily snapshot backups enabled on both
- ✅ Two IP addresses written down: `STAGING_IP` and `PROD_IP`

**Stop here and take a breath**. The scary part is done. Everything from this point is software installation on the boxes themselves, not Hetzner console work.

The next phases — all covered in [[Hetzner Setup]]:

1. **Point DNS** at `PROD_IP` and `STAGING_IP` (7 A records — [[Hetzner Setup]] §3). Wait for propagation (~5 minutes at TTL 300).
2. **Install Dokploy** on each box via the one-line script (§4). SSH in, run the command, wait 3 minutes, done.
3. **Create Dokploy admin accounts** via SSH tunnel (§2 for the tunnel command, §4 for the UI setup).
4. **Create the four services** in each Dokploy instance (§5).
5. **Fill in environment variables** per service (§7).
6. **Wire the six webhook secrets** into GitHub Environments (§6). The workflow file is already set up to consume them — each webhook step is gated on the secret being non-empty, so it skips cleanly today and starts firing the moment you populate the secrets. No code change needed.
7. **Push to main** and watch the `deploy-staging` job run instead of skip — that's your confirmation the wiring landed.

When you're ready for the next phase, come back to me and I'll walk you through each step the same way.

---

## Emergency reference

### "I locked myself out"
Hetzner Console → Servers → foundly-staging → top-right **"Console"** button. Browser-based terminal, ignores firewall. Log in as `root` with the password Hetzner emailed you (or reset via the "Reset root password" button on the same page).

### "I deleted the wrong thing"
Most Hetzner resources (servers, firewalls, SSH keys) are not recoverable after deletion — there's no trash can. **But** if you had backups enabled, the server's daily snapshots survive deletion for 7 days. To restore: Servers → Add Server → Image tab → Backups → select the lost server's last snapshot.

### "I'm being charged more than expected"
Billing → Invoices shows line-by-line charges. The two usual culprits: (a) you forgot to delete a test server, (b) backups are charging 20% on top of server cost. Nothing in this setup should exceed ~€12/month total.

### "I want to pause everything without losing it"
You can't pause billing on a running server — Hetzner charges as long as it exists. What you **can** do is Servers → foundly-staging → top-right menu → "Shut down". A shut-down server still costs full price (because the disk and IP are reserved). To actually stop billing you must **delete** the server, which is why backups matter. A shut-down server's existing backups continue to work.

### "The console looks different from this walkthrough"
Hetzner updates the UI periodically. The labels and flow match what was live in late 2025 / early 2026. If you hit a truly different screen, look for buttons with similar meaning — the underlying concepts (Servers, Firewalls, SSH Keys, Backups toggle) don't change. Worst case, bring screenshots and I'll adapt.

---

## How It Relates to Existing Features

- [[Hetzner Setup]] — the full infrastructure spec; this walkthrough covers only the Hetzner console work (Parts 0–6 map to Hetzner Setup §1–2)
- [[Deployment Pipeline]] — the CI/CD side that eventually talks to these boxes
- [[Operational Procedures]] — day-to-day operations once Dokploy is installed
