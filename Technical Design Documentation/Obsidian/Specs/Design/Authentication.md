# Authentication — Design

## Technical Approach

Authentication is built on ASP.NET Core Identity with JWT bearer tokens. The API issues stateless access tokens; the Blazor Server dashboard stores them in encrypted browser session storage (ProtectedSessionStorage).

## Architecture Decisions

- **ASP.NET Core Identity** was chosen over custom auth because it provides battle-tested password hashing (PBKDF2 with HMAC-SHA256), account lockout, and social login infrastructure out of the box.
- **JWT over sessions** because the API must support both the web dashboard and a future mobile app — stateless tokens work across clients without server-side session state.
- **No refresh tokens yet** — the spec calls for 15-minute access + 7-day refresh, but the current implementation uses long-lived access tokens (120 min in dev) as a shortcut. Refresh token storage requires a persistent token table.

## Data Model

- **Account** extends IdentityUser with: DisplayName, Status (Active/Deleted), FreeCreditsRemaining (int, default 5), TermsAcceptedAt, PrivacyAcceptedAt, NotificationPrefs (JSONB), CreatedAt/UpdatedAt/DeletedAt.
- **AuthProvider**: AccountId, Provider (string), ProviderAccountId (string), CreatedAt — designed for multiple OAuth providers per account but only the table exists; no providers are stored yet.

## API Contracts

- **POST /v1/auth/register** — accepts RegisterRequest (email, password, displayName, acceptTerms, acceptPrivacy). Returns 201 with AuthResponse (accessToken, refreshToken [null], expiresAt, account DTO).
- **POST /v1/auth/login** — accepts LoginRequest (email, password). Returns 200 with AuthResponse, or 401.
- **GET /v1/auth/me** — bearer auth. Returns 200 with AccountDto (id, email, displayName, status, freeCreditsRemaining, createdAt).
- **PATCH /v1/auth/me** — accepts UpdateAccountRequest (displayName). Returns 200 with updated AccountDto.
- **DELETE /v1/auth/me** — bearer auth. Returns 204, soft-deletes account, deactivates all [[Tags]].
- **POST /v1/auth/refresh** — returns 501 (not implemented).
- **POST /v1/auth/social-login** — returns 501.
- **POST /v1/auth/link-provider** — returns 501.

## Component Structure

- **AuthController**: handles all auth endpoints.
- **TokenService**: generates JWT access tokens (claims: NameIdentifier, Email, GivenName, roles), validates expired tokens for refresh.
- **AuthService** (dashboard): manages login/register API calls, stores/restores tokens from ProtectedSessionStorage, fires OnAuthStateChanged events.
- **ApiAuthStateProvider** (dashboard): custom AuthenticationStateProvider that parses JWT claims and integrates with Blazor's authorization system.
- **ApiClient** (dashboard): HTTP client that injects Bearer token into Authorization header before each request.

## Key Decisions and Reasoning

- **Soft delete for accounts**: tags exist in the physical world (printed on stickers). A hard delete would leave orphaned QR codes pointing nowhere. Soft delete allows the [[Finder Page]] to show "account no longer active" instead of a broken link.
- **Free credits at registration**: 5 free tag credits incentivise immediate use and demonstrate value before any purchase. See [[Tags]] for credit allocation logic.
- **Zero clock skew on token validation**: prevents any replay window — tokens expire exactly at their stated time.
- **Account lockout (5 attempts, 15 min)**: balances security against the consumer audience who may mistype passwords.

## Known Tech Debt

- Refresh token flow not implemented — requires a RefreshToken table and rotation logic.
- Social login endpoints exist but return 501 — full OAuth2 server-side flow needed for Google, Facebook, Apple, Twitter/X.
- Session persistence across page refresh is fragile (GitHub issue #5) — the Blazor Server prerender cycle evaluates auth before the circuit establishes. A cookie-based auth layer alongside JWT would fix this.
- Dev auto-login feature is undocumented and should be stripped or gated before deployment.
