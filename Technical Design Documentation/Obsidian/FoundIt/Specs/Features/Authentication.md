# Authentication

## Table of Contents

- [[#What It Does]]
- [[#Who Uses It and When]]
- [[#Business Rules and Logic]]
- [[#Inputs, Outputs, and Validation]]
- [[#Edge Cases and Error States]]
- [[#Dependencies]]
- [[#Gaps and Conflicts]]

---

## What It Does

[Back to top](#table-of-contents)

Authentication lets users create accounts, sign in, and manage their identity. It controls access to all protected features in the [[Dashboard]] and API. Each account starts with 5 free credits for activating [[Tags and QR Codes|QR tags]] and tracks consent for terms of service and privacy policy.

## Who Uses It and When

[Back to top](#table-of-contents)

- **New users** register with email, password, and display name, accepting terms and privacy policy
- **Returning users** sign in with email and password from the [[Login|login page]]
- **Authenticated users** view and update their profile (display name)
- **Departing users** delete their account, which soft-deletes the record and deactivates all their [[Tags and QR Codes|tags]]
- **Developers** use the DevAutoLogin configuration to bypass the login page during local development

## Business Rules and Logic

[Back to top](#table-of-contents)

- Registration requires explicit acceptance of both terms of service and privacy policy
- Passwords must be at least 8 characters (additional rules from ASP.NET Core Identity defaults: uppercase, lowercase, digit, special character)
- Each account starts with **5 free credits** for tag activation
- Accounts have two statuses: **Active** and **Deleted**
- Deleted accounts cannot log in (login returns 401)
- Account deletion is a soft-delete: the account is marked Deleted with a timestamp, and all associated [[Tags and QR Codes|tags]] are deactivated
- Soft-deleted accounts are hidden from normal database queries via a global query filter
- JWT access tokens carry the user's ID, email, display name, and roles
- Access tokens expire after a configurable period (default 60 minutes)
- Session tokens are stored in encrypted browser session storage and survive page refreshes but not browser tab closure
- On circuit reconnect (Blazor Server), the session is restored from browser storage and verified against the `/me` endpoint

## Inputs, Outputs, and Validation

[Back to top](#table-of-contents)

- **Register**: email (required, valid format, unique), password (required, min 8 chars), displayName (required), acceptTerms (required, must be true), acceptPrivacy (required, must be true) -- returns access token, refresh token, expiry, and account details
- **Login**: email (required, valid format), password (required) -- returns access token, refresh token, expiry, and account details
- **View profile** (`GET /me`): no input -- returns account ID, email, display name, status, free credits remaining, creation date
- **Update profile** (`PATCH /me`): displayName (optional) -- returns updated account details
- **Delete account** (`DELETE /me`): no input -- soft-deletes account and deactivates all tags, returns 204

## Edge Cases and Error States

[Back to top](#table-of-contents)

- Registering with a duplicate email returns Identity validation errors (the email uniqueness constraint catches this)
- Logging in with a soft-deleted account returns 401 "Account deleted"
- Logging in with incorrect credentials returns a generic 401 "Invalid credentials" (does not reveal whether the email exists)
- `ProtectedSessionStorage` is unavailable during Blazor Server prerender -- all storage operations are wrapped in try/catch to handle this gracefully. Prerender is disabled (`prerender: false` in App.razor) so storage is available from the first interactive render.
- Session restore (including DevAutoLogin) runs automatically inside `GetAuthenticationStateAsync` on its first call, before any `[Authorize]` page evaluates auth state. This prevents a race condition where the user would be redirected to login before the session could be restored.
- If the stored token is found during session restore but the account data is missing, the system calls `/me` to re-fetch it; if that fails, the token is cleared
- DevAutoLogin silently falls back to the normal login page if auto-login fails

> [!question] Claude:
> Re-registering with a previously deleted account's email: the global query filter hides the soft-deleted row, so Identity's unique-email check would not see it. However, the database-level unique index on email would still reject the duplicate. This means a deleted user **cannot** re-register with the same email unless the database row is physically removed or the email is changed on the deleted record.

## Dependencies

[Back to top](#table-of-contents)

- [[Tags and QR Codes]] -- account deletion deactivates all tags
- [[Items]] -- items belong to the account (cascade delete in DB config)
- [[Family Members]] -- family members belong to the account (cascade delete)
- [[Categories]] -- custom categories belong to the account (cascade delete)
- [[Orders]] -- orders belong to the account (cascade delete)
- [[Notifications]] -- notifications belong to the account (cascade delete)
- [[Dashboard]] -- primary interface for authenticated users

## Gaps and Conflicts

[Back to top](#table-of-contents)

- There is no **Register.razor** page. The login page links to `/register` but the target component is missing from the codebase. Registration may only be testable via the API directly.
- **Refresh token flow** is stubbed -- the endpoint returns 501. Tokens are generated and returned on login/register but are never persisted or validated. Users must re-authenticate when access tokens expire.
- **Social login** (Google, Apple, etc.) is scaffolded with DTOs and an endpoint but returns 501. The `AuthProvider` entity exists in the database schema but is never populated.
- **Provider linking** (connecting a social account to an existing email/password account) is similarly stubbed at 501.
- **No email verification** -- accounts become active immediately. There is no confirmation email or verified-email flag.
- **No password reset** -- no forgot-password flow exists. Users who lose their password have no self-service recovery path.
- **No account lockout** -- repeated failed login attempts are not throttled or locked. ASP.NET Core Identity supports this but it is not configured.
- The soft-delete query filter may conflict with email uniqueness at the database level: a deleted account's email occupies the unique index, preventing re-registration with the same address (see Edge Cases).
- `UpdateMe` only supports changing `DisplayName`. Email changes, password changes, and notification preference updates are not available through the API.
