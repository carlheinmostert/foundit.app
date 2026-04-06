# Authentication -- Design

## Table of Contents

- [[#Technical Approach]]
- [[#Context Diagram]]
- [[#Data Model]]
- [[#API Contracts]]
- [[#Component Structure]]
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
- **Relationships**: Account has many AuthProviders (cascade), has many [[Family Members|FamilyMembers]] (cascade), has many [[Items]] (cascade), has many [[Categories]] (cascade, FK optional), has many [[Tags and QR Codes|Tags]] (cascade), has many [[Orders]] (cascade), has many [[Notifications]] (cascade).

## API Contracts

[Back to top](#table-of-contents)

All endpoints are under `/v1/auth`.

- **POST /v1/auth/register** `[AllowAnonymous]` -- RegisterRequest: email (required, email format), password (required, min 8), displayName (required), acceptTerms (required, must be true), acceptPrivacy (required, must be true). Returns 201 with AuthResponse. Validation: rejects if terms or privacy not accepted; returns Identity validation errors (duplicate email, weak password, etc.) as ValidationProblemDetails.
- **POST /v1/auth/login** `[AllowAnonymous]` -- LoginRequest: email (required, email format), password (required). Returns 200 with AuthResponse. Returns 401 if credentials invalid or account status is Deleted.
- **POST /v1/auth/refresh** `[AllowAnonymous]` -- RefreshTokenRequest: refreshToken (required). Returns 501 Not Implemented (stub).
- **POST /v1/auth/social-login** `[AllowAnonymous]` -- SocialLoginRequest: provider (required), accessToken (required). Returns 501 Not Implemented (stub).
- **POST /v1/auth/link-provider** `[Authorize]` -- LinkProviderRequest: provider (required), accessToken (required). Returns 501 Not Implemented (stub).
- **GET /v1/auth/me** `[Authorize]` -- no body. Returns 200 with AccountDto or 404 if account not found.
- **PATCH /v1/auth/me** `[Authorize]` -- UpdateAccountRequest: displayName (optional). Returns 200 with AccountDto. Only updates fields that are non-null in the request.
- **DELETE /v1/auth/me** `[Authorize]` -- no body. Soft-deletes account (sets Status to Deleted, sets DeletedAt, sets UpdatedAt). Also calls `TagService.DeactivateAccountTagsAsync` to deactivate all tags. Returns 204.

**AuthResponse DTO**: accessToken (string), refreshToken (string), expiresAt (DateTime), account (AccountDto).

**AccountDto**: id (Guid), email (string), displayName (string), status (string), freeCreditsRemaining (int), createdAt (DateTime).

## Component Structure

[Back to top](#table-of-contents)

### API layer

- **AuthController** (`/v1/auth`): all registration, login, account management endpoints. Uses ASP.NET Core Identity `UserManager<Account>` for account creation and password validation. Injects `ITokenService` for JWT generation and `ITagService` for tag deactivation on account deletion.
- **TokenService** (`ITokenService`): generates JWT access tokens with claims (sub, email, display_name, jti, roles), generates random 64-byte refresh tokens, and validates expired tokens for future refresh flow. Signing: HMAC-SHA256 with symmetric key from `Jwt:Key` config. Expiry from `Jwt:AccessTokenExpirationMinutes` (default 60).

### Dashboard layer (Blazor Server)

- **IAuthService / AuthService**: client-side auth facade. Holds the JWT token in-memory (`_token`). Persists token and AccountDto to `ProtectedSessionStorage` (encrypted browser session storage). Exposes `LoginAsync`, `RegisterAsync`, `LogoutAsync`, `RestoreSessionAsync`. Fires `OnAuthStateChanged` event on every state mutation. Supports `DevAutoLogin` configuration for development convenience.
- **ApiAuthStateProvider**: custom `AuthenticationStateProvider`. Parses JWT claims client-side using `JwtSecurityTokenHandler.ReadJwtToken`. Delegates to `IAuthService` for token access. **Self-restoring**: `GetAuthenticationStateAsync` calls `EnsureSessionRestoredAsync()` on every invocation, which uses `??=` on a cached `Task<bool>` to run `AuthService.RestoreSessionAsync` exactly once. This guarantees that `AuthorizeRouteView` never evaluates auth state before the session (or dev auto-login) has been restored -- eliminating the race condition where the first render would see an anonymous user and redirect to login before the circuit-dependent `ProtectedSessionStorage` restore could fire. `TryRestoreSessionAsync` (called from `MainLayout.OnAfterRenderAsync`) delegates to the same `EnsureSessionRestoredAsync` and fires `NotifyAuthenticationStateChanged` to re-evaluate the auth state. Subscribes to `OnAuthStateChanged` to push state changes to Blazor's auth system.
- **RedirectToLogin.razor**: minimal component rendered by `AuthorizeRouteView`'s `<NotAuthorized>` slot. Simply calls `Navigation.NavigateTo("/login")` in `OnInitialized`. By the time this component renders, `GetAuthenticationStateAsync` has already completed session restore, so reaching this component means the user is genuinely unauthenticated.
- **Login.razor** (`/login`): standalone page with `EmptyLayout`. Email/password form, error display, enter-key submit. Supports `DevAutoLogin` auto-login on first render via `OnAfterRenderAsync`. Redirects to `/` on success.

> [!question] Claude:
> There is no Register.razor page in the codebase. The Login page links to `/register` but the target page was not found. Is registration handled elsewhere, or is this a missing page?
> [!comment] Carl:
> This is a missing page



## Key Decisions and Reasoning

[Back to top](#table-of-contents)

- **JWT over cookie-based auth**: the API serves both the Blazor Server dashboard and the future mobile app. Stateless JWT is portable across clients and avoids CORS cookie issues.
- **ProtectedSessionStorage for token persistence**: Blazor Server renders on the server but needs the token to survive page refreshes. `ProtectedSessionStorage` encrypts data in the browser's `sessionStorage`, scoped to the Data Protection key. It is not accessible during prerender, which is handled with try/catch guards.
- **Soft-delete for accounts**: accounts own physical QR tags that exist in the real world. Hard-deleting would orphan tag scans. Soft-delete with a global query filter (`DeletedAt == null`) keeps the data for audit while hiding it from normal queries.
- **ASP.NET Core Identity for password management**: avoids implementing password hashing, lockout, and validation from scratch. The Account entity extends `IdentityUser<Guid>` to get all Identity features while keeping domain-specific fields (DisplayName, Status, FreeCreditsRemaining).
- **DevAutoLogin**: a configuration-driven developer convenience that auto-logs in during development. Implemented in both `AuthService.RestoreSessionAsync` and `Login.razor.OnAfterRenderAsync` to cover both session-restore and fresh-page-load scenarios.
- **Session restore at the provider level**: `GetAuthenticationStateAsync` itself triggers session restore (via `EnsureSessionRestoredAsync`) rather than relying on individual components to call `TryRestoreSessionAsync` before auth state is evaluated. This ensures any `[Authorize]` page added in the future automatically benefits from session restore without the developer needing to wire anything up. The previous approach -- where restore was triggered from `OnAfterRenderAsync` -- caused a race condition: `AuthorizeRouteView` would evaluate auth state on first render (returning anonymous), fire `RedirectToLogin`, and never give the restore a chance to run.
- **Client-side JWT parsing**: `ApiAuthStateProvider` reads claims directly from the JWT without calling the API. This avoids an extra HTTP round-trip on every auth state check, at the cost of trusting the token until it is naturally rejected by the API.

## Known Tech Debt

[Back to top](#table-of-contents)

- **Refresh token flow is a stub** -- the endpoint returns 501. Refresh tokens are generated and returned but never persisted or validated server-side. When this is implemented, refresh tokens need a dedicated database table with expiry and rotation.
- **Social login and provider linking are stubs** -- endpoints return 501. The `AuthProvider` entity and `SocialLoginRequest`/`LinkProviderRequest` DTOs exist but are unused.
- **No email verification** -- accounts are active immediately after registration. There is no email confirmation flow.
- **No password reset** -- no forgot-password or reset-password endpoints exist.
- **No account lockout** -- ASP.NET Core Identity supports lockout on failed attempts, but it is not configured.
- **Session storage clears on browser close** -- `ProtectedSessionStorage` uses `sessionStorage`, not `localStorage`. Users must re-login after closing the browser tab. This may be intentional for security but could frustrate returning users.
- ~~**Register page missing**~~ -- **RESOLVED**: `Register.razor` now exists in the codebase at `src/FoundIt.Web/Components/Pages/Register.razor`.
- **UpdateMe only supports DisplayName** -- the PATCH endpoint only updates `DisplayName`. Email changes, password changes, and notification preferences are not exposed.

> [!review] Claude:
> The login flow does not check for `AccountStatus.Deleted` before generating tokens during **registration**. A deleted account's email could potentially be re-registered (Identity would reject the duplicate email, but the soft-deleted row is hidden by the query filter). Consider whether re-registration of a previously deleted email should be explicitly allowed or blocked.
> [!answer] Carl:
> It should be allowed.  user should be offered an opportunity to bring the soft deleted account back to life.
