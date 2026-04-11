# Authentication -- Design

## Table of Contents

- [[#Technical Approach]]
- [[#Context Diagram]]
- [[#Data Model]]
- [[#API Contracts]]
- [[#Component Structure]]
- [[#Authorization Policies]]
- [[#Key Decisions and Reasoning]]
- [[#Known Tech Debt]]

---

## Technical Approach

[Back to top](#table-of-contents)

Authentication is built on ASP.NET Core Identity (`IdentityUser<Guid>`) for account storage and password hashing, with a custom JWT token layer for stateless API authentication. The Blazor Server dashboard uses a client-side `AuthenticationStateProvider` that holds the JWT in-memory and persists it across page refreshes via `ProtectedSessionStorage`. The API is purely stateless -- there is no server-side session; every request is authenticated by validating the bearer token.

The system supports email/password authentication today, with scaffolding in place for OAuth social login and provider linking (both return 501 Not Implemented). Account deletion is a soft-delete that sets `AccountStatus.Deleted` and a `DeletedAt` timestamp, then deactivates all associated [[Tags and QR Codes|tags]].

## Context Diagram

[Back to top](#table-of-contents)

![[authentication-context.svg]]

## Data Model

[Back to top](#table-of-contents)

- **Account** (table: `accounts`): inherits `IdentityUser<Guid>`. Id (Guid PK), Email (string, required, max 255, unique index), DisplayName (string, required, max 100), PasswordHash (string, max 255 -- managed by Identity), Status (AccountStatus enum stored as string: Active | Deleted), TermsAcceptedAt (DateTime), PrivacyAcceptedAt (DateTime), NotificationPrefs (jsonb, nullable), FreeCreditsRemaining (int, default 5), CreatedAt (DateTime, default `CURRENT_TIMESTAMP`), UpdatedAt (DateTime), DeletedAt (DateTime, nullable). Global query filter: `DeletedAt == null`.
- **AuthProvider** (table: `auth_providers`): Id (Guid PK), AccountId (Guid FK to Account, cascade delete), Provider (string, required, max 50), ProviderAccountId (string, required, max 255), CreatedAt (DateTime, default `CURRENT_TIMESTAMP`). Unique composite index on `(Provider, ProviderAccountId)`.
- **RefreshToken** (table: `refresh_tokens`): Id (Guid PK), AccountId (Guid FK to Account, cascade delete), Token (string, required, max 256, unique index), ExpiresAt (DateTime), CreatedAt (DateTime, default `CURRENT_TIMESTAMP`), RevokedAt (DateTime, nullable), ReplacedByToken (string, nullable). Computed properties: IsExpired (`ExpiresAt <= DateTime.UtcNow`), IsRevoked (`RevokedAt != null`), IsActive (`!IsExpired && !IsRevoked`).
- **Roles**: ASP.NET Identity roles ("Admin", "User") seeded on startup via `SeedData.SeedRolesAsync`. Uses standard `AspNetRoles` and `AspNetUserRoles` tables. Every new registration gets "User" role. Admin promoted via `FOUNDIT_ADMIN_EMAIL` env var on startup.
- **Relationships**: Account has many AuthProviders (cascade), has many RefreshTokens (cascade), has many [[Family Members|FamilyMembers]] (cascade), has many [[Items]] (cascade), has many [[Categories]] (cascade, FK optional), has many [[Tags and QR Codes|Tags]] (cascade), has many [[Orders]] (cascade), has many [[Notifications]] (cascade).

## API Contracts

[Back to top](#table-of-contents)

All endpoints are under `/v1/auth`.

- **POST /v1/auth/register** `[AllowAnonymous]` -- RegisterRequest: email (required, email format), password (required, min 8), displayName (required), acceptTerms (required, must be true), acceptPrivacy (required, must be true). Returns 201 with AuthResponse. Assigns "User" role on creation. AuthResponse includes roles in AccountDto. Validation: rejects if terms or privacy not accepted; returns Identity validation errors (duplicate email, weak password, etc.) as ValidationProblemDetails.
- **POST /v1/auth/login** `[AllowAnonymous]` -- LoginRequest: email (required, email format), password (required). Returns 200 with AuthResponse. Self-heals: if user lacks "User" role, adds it automatically (handles pre-existing accounts created before roles were introduced). AuthResponse includes roles in AccountDto. Returns 401 if credentials invalid or account status is Deleted.
- **POST /v1/auth/refresh** `[AllowAnonymous]` -- RefreshTokenRequest: refreshToken (required). Validates refresh token from DB, checks IsActive, rotates (revokes old token, creates new token pair), returns new access + refresh token pair in AuthResponse. Returns 401 if token invalid/expired/revoked.
- **POST /v1/auth/logout** `[Authorize]` -- RefreshTokenRequest: refreshToken (required). Revokes the refresh token server-side. Returns 204.
- **POST /v1/auth/social-login** `[AllowAnonymous]` -- SocialLoginRequest: provider (required), accessToken (required). Returns 501 Not Implemented (stub).
- **POST /v1/auth/link-provider** `[Authorize]` -- LinkProviderRequest: provider (required), accessToken (required). Returns 501 Not Implemented (stub).
- **GET /v1/auth/me** `[Authorize]` -- no body. Returns 200 with AccountDto (includes roles) or 404 if account not found.
- **PATCH /v1/auth/me** `[Authorize]` -- UpdateAccountRequest: displayName (optional). Returns 200 with AccountDto (includes roles). Only updates fields that are non-null in the request.
- **DELETE /v1/auth/me** `[Authorize]` -- no body. Soft-deletes account (sets Status to Deleted, sets DeletedAt, sets UpdatedAt). Revokes all refresh tokens for the account, then calls `TagService.DeactivateAccountTagsAsync` to deactivate all tags. Returns 204.

**AuthResponse DTO**: accessToken (string), refreshToken (string), expiresAt (DateTime), account (AccountDto).

**AccountDto**: id (Guid), email (string), displayName (string), status (string), freeCreditsRemaining (int), createdAt (DateTime), roles (List&lt;string&gt;).

## Component Structure

[Back to top](#table-of-contents)

### API layer

- **AuthController** (`/v1/auth`): all registration, login, account management endpoints. Uses ASP.NET Core Identity `UserManager<Account>` for account creation and password validation. Injects `ITokenService` for JWT generation and `ITagService` for tag deactivation on account deletion.
- **TokenService** (`ITokenService`): generates JWT access tokens with claims (sub, email, display_name, jti, roles), generates random 64-byte refresh tokens, and validates expired tokens for future refresh flow. Signing: HMAC-SHA256 with symmetric key from `Jwt:Key` config. Expiry from `Jwt:AccessTokenExpirationMinutes` (default 60).
- **RefreshTokenService** (`IRefreshTokenService`): manages persistent refresh tokens. `CreateAsync` generates a cryptographically random token and persists it to the `refresh_tokens` table. `GetByTokenAsync` looks up a token with Account include. `RevokeAsync` revokes a single token (sets `RevokedAt`, optionally sets `ReplacedByToken`). `RevokeAllForAccountAsync` bulk-revokes all active tokens for an account (used during account deletion).
- **SeedData**: `SeedRolesAsync` performs idempotent creation of "Admin" and "User" roles. `BootstrapAdminAsync` promotes a user to "Admin" by email, configured via `FOUNDIT_ADMIN_EMAIL` env var or `AdminBootstrap:Email` config setting.

### Dashboard layer (Blazor Server)

- **IAuthService / AuthService**: client-side auth facade. Holds the JWT token in-memory (`_token`). Persists access token, refresh token, and AccountDto to `ProtectedSessionStorage` (encrypted browser session storage). Exposes `LoginAsync`, `RegisterAsync`, `LogoutAsync`, `RestoreSessionAsync`. `TryRefreshTokenAsync` method attempts token refresh on 401 responses. `LogoutAsync` now calls `POST /v1/auth/logout` to revoke the refresh token server-side before clearing local state. Fires `OnAuthStateChanged` event on every state mutation. Supports `DevAutoLogin` configuration for development convenience.
- **ApiAuthStateProvider**: custom `AuthenticationStateProvider`. Parses JWT claims client-side using `JwtSecurityTokenHandler.ReadJwtToken`. Delegates to `IAuthService` for token access. **Self-restoring**: `GetAuthenticationStateAsync` calls `EnsureSessionRestoredAsync()` on every invocation, which uses `??=` on a cached `Task<bool>` to run `AuthService.RestoreSessionAsync` exactly once. This guarantees that `AuthorizeRouteView` never evaluates auth state before the session (or dev auto-login) has been restored -- eliminating the race condition where the first render would see an anonymous user and redirect to login before the circuit-dependent `ProtectedSessionStorage` restore could fire. `TryRestoreSessionAsync` (called from `MainLayout.OnAfterRenderAsync`) delegates to the same `EnsureSessionRestoredAsync` and fires `NotifyAuthenticationStateChanged` to re-evaluate the auth state. Subscribes to `OnAuthStateChanged` to push state changes to Blazor's auth system.
- **RedirectToLogin.razor**: minimal component rendered by `AuthorizeRouteView`'s `<NotAuthorized>` slot. Simply calls `Navigation.NavigateTo("/login")` in `OnInitialized`. By the time this component renders, `GetAuthenticationStateAsync` has already completed session restore, so reaching this component means the user is genuinely unauthenticated.
- **Login.razor** (`/login`): standalone page with `EmptyLayout`. Email/password form, error display, enter-key submit. Supports `DevAutoLogin` auto-login on first render via `OnAfterRenderAsync`. Redirects to `/` on success.

> [!question] Claude:
> There is no Register.razor page in the codebase. The Login page links to `/register` but the target page was not found. Is registration handled elsewhere, or is this a missing page?
> [!comment] Carl:
> This is a missing page



## Authorization Policies

[Back to top](#table-of-contents)

Two named policies defined in `Program.cs`:
- **RequireAdmin** -- `policy.RequireRole("Admin")`
- **RequireUser** -- `policy.RequireRole("User")`

Protected endpoints:
- **TagVariantsController**: GET endpoints `[AllowAnonymous]`, POST/PATCH/DELETE `[Authorize(Roles = "Admin")]`
- **Admin Blazor pages** (AdminHub, TagVariants, TagVariantEditor): `[Authorize(Roles = "Admin")]`
- **All other catalogue controllers** (PrintProducts, PrintTemplates, SystemCategories): remain `[AllowAnonymous]` (read-only endpoints)

## Key Decisions and Reasoning

[Back to top](#table-of-contents)

- **JWT over cookie-based auth**: the API serves both the Blazor Server dashboard and the future mobile app. Stateless JWT is portable across clients and avoids CORS cookie issues.
- **ProtectedSessionStorage for token persistence**: Blazor Server renders on the server but needs the token to survive page refreshes. `ProtectedSessionStorage` encrypts data in the browser's `sessionStorage`, scoped to the Data Protection key. It is not accessible during prerender, which is handled with try/catch guards.
- **Soft-delete for accounts**: accounts own physical QR tags that exist in the real world. Hard-deleting would orphan tag scans. Soft-delete with a global query filter (`DeletedAt == null`) keeps the data for audit while hiding it from normal queries.
- **ASP.NET Core Identity for password management**: avoids implementing password hashing, lockout, and validation from scratch. The Account entity extends `IdentityUser<Guid>` to get all Identity features while keeping domain-specific fields (DisplayName, Status, FreeCreditsRemaining).
- **DevAutoLogin**: a configuration-driven developer convenience that auto-logs in during development. Implemented in both `AuthService.RestoreSessionAsync` and `Login.razor.OnAfterRenderAsync` to cover both session-restore and fresh-page-load scenarios.
- **Session restore at the provider level**: `GetAuthenticationStateAsync` itself triggers session restore (via `EnsureSessionRestoredAsync`) rather than relying on individual components to call `TryRestoreSessionAsync` before auth state is evaluated. This ensures any `[Authorize]` page added in the future automatically benefits from session restore without the developer needing to wire anything up. The previous approach -- where restore was triggered from `OnAfterRenderAsync` -- caused a race condition: `AuthorizeRouteView` would evaluate auth state on first render (returning anonymous), fire `RedirectToLogin`, and never give the restore a chance to run.
- **Client-side JWT parsing**: `ApiAuthStateProvider` reads claims directly from the JWT without calling the API. This avoids an extra HTTP round-trip on every auth state check, at the cost of trusting the token until it is naturally rejected by the API.
- **Role-based admin access**: Admin pages and catalogue write endpoints are protected with `[Authorize(Roles = "Admin")]`. Admin nav link hidden via `<AuthorizeView Roles="Admin">` in MainLayout. No hardcoded admin identities -- promotion via environment variable at startup.
- **Refresh token rotation**: Each refresh creates a new token and revokes the old one (rotation). Revoked tokens track `ReplacedByToken` for audit trail. Account deletion bulk-revokes all tokens.
- **Self-healing role assignment**: Login checks if existing users have the "User" role and adds it if missing, handling pre-existing accounts that were created before roles were introduced.

## Known Tech Debt

[Back to top](#table-of-contents)

- ~~**Refresh token flow is a stub**~~ -- **RESOLVED**: Refresh tokens are now persisted in the `refresh_tokens` table with full rotation, revocation, and expiry.
- **Social login and provider linking are stubs** -- endpoints return 501. The `AuthProvider` entity and `SocialLoginRequest`/`LinkProviderRequest` DTOs exist but are unused.
- **No email verification** -- accounts are active immediately after registration. There is no email confirmation flow.
- **No password reset** -- no forgot-password or reset-password endpoints exist.
- **Session storage clears on browser close** -- `ProtectedSessionStorage` uses `sessionStorage`, not `localStorage`. Users must re-login after closing the browser tab. This may be intentional for security but could frustrate returning users.
- ~~**Register page missing**~~ -- **RESOLVED**: `Register.razor` now exists in the codebase at `src/FoundIt.Web/Components/Pages/Register.razor`.
- **UpdateMe only supports DisplayName** -- the PATCH endpoint only updates `DisplayName`. Email changes, password changes, and notification preferences are not exposed.
- **No refresh token cleanup** -- expired/revoked refresh tokens accumulate in the database. A background job to purge old tokens would be beneficial.
- **Single admin bootstrap email** -- the env var approach supports one email at a time. Multiple admins require sequential promotions.

> [!review] Claude:
> The login flow does not check for `AccountStatus.Deleted` before generating tokens during **registration**. A deleted account's email could potentially be re-registered (Identity would reject the duplicate email, but the soft-deleted row is hidden by the query filter). Consider whether re-registration of a previously deleted email should be explicitly allowed or blocked.
> [!answer] Carl:
> It should be allowed.  user should be offered an opportunity to bring the soft deleted account back to life.
