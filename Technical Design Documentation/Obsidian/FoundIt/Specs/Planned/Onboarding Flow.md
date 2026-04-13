# Onboarding Flow

**GitHub Issue**: #34 — Feature: Onboarding flow
**Phase**: 6 — Launch Readiness
**Status**: Superseded by [[Features/Contextual Guidance]]

## What It's Meant to Do

Guide new users through a first-run experience after registration: set up family members, register their first item, and see their first QR tag. The flow is designed to get users to their first "aha moment" (a printed QR tag on their child's lunchbox) as quickly as possible.

## Acceptance Criteria (from issue)

- Post-registration welcome screen
- Family member setup prompt
- First item creation wizard
- QR tag activation success page

## Design Intent (from wireframes)

Three onboarding screens were wireframed:

**Step 1 — Family Setup** (skippable):

- Progress bar (step 1 of 2)
- "Set up your family" — add the people whose belongings you will tag
- Pre-filled example entries showing the expected pattern
- Fields: full name and display name (first name or nickname, no surnames)
- Help text: "The display name is what a finder sees"
- "Continue" or "Skip — I'll do this later"

**Step 2 — First Item** (skippable):

- Progress bar (step 2 of 2, last step)
- "Register your first item" — "What's the one thing your child loses the most?"
- Free reminder: "This is 1 of your 5 free tags"
- Form: item name, owner dropdown, description, photo upload, category selector (School pre-selected)
- "Register item & get your QR tag" or "Skip tour"

**Done — Success Page**:

- Completed progress bar
- Animated checkmark: "You're all set!"
- QR code preview with branded mockup showing what the printed tag looks like
- Download and Order Print buttons
- "What to do next" checklist: print and stick QR, register more items (shows remaining free credits), relax
- "Go to my dashboard" CTA

## How It Relates to Existing Features

- [[Authentication]] — onboarding starts immediately after a successful registration
- [[Family Members]] — step 1 creates family member records via the existing family members API
- [[Items]] — step 2 creates the first item via the existing items API
- [[Tags and QR Codes]] — step 2 allocates the first tag and generates the QR code
- [[Credit System and Cart]] — free tier credits are consumed during onboarding; the "5 free tags" messaging must reflect the actual credit balance
- [[Dashboard]] — the final CTA navigates to the dashboard; the dashboard should not re-prompt onboarding for users who completed it

## Open Questions

- How is onboarding state tracked? A flag on the Account entity (e.g. onboardingCompleted), or inferred from having zero items? A flag is more reliable because a user could skip onboarding and then add an item from the dashboard.
- Can users return to onboarding if they skipped it? If so, where is the re-entry point — a banner on the dashboard, a settings link, or automatic redirect?
- Should onboarding be a separate set of pages or a wizard component rendered within the dashboard layout?
- The wireframe shows pre-filled example family members (e.g. "Emily", "Jake"). Should these be created as real entries that the user edits, or are they purely visual placeholders in the input fields?
- Category "School" is pre-selected in the wireframe. Is this hardcoded or should it respect the most common category from the [[Admin Price Catalogue]] configuration?
- Photo upload in step 2: is this optional? The main [[Items]] flow treats photos as optional, so onboarding should be consistent.
