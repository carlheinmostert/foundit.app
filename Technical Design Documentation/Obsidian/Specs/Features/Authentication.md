# Authentication

## What It Does

Allows users to create accounts, sign in, manage their profile, and delete their account. Provides JWT-based access tokens for API authentication. Supports email/password registration and login.

## Who Uses It and When

- **New users** register with email, password, display name, and must accept Terms & Privacy
- **Returning users** log in with email/password
- **Authenticated users** view/update their profile or delete their account
- **The dashboard app** stores the JWT token in encrypted browser session storage

## Business Rules and Logic

- Registration requires explicit acceptance of Terms of Service and Privacy Policy (timestamps recorded)
- New accounts receive 5 free QR tag credits
- Passwords must be at least 8 characters with digit, lowercase, uppercase, and special character; minimum 4 unique characters
- Account lockout after 5 failed login attempts (15-minute lockout)
- JWT access tokens expire after a configurable period (currently 120 minutes in dev)
- Account deletion is a soft delete -- sets status to Deleted and deactivates all [[Tags and QR Codes]] but does not remove data
- Deleted accounts cannot log in
- Display name can be updated after registration

## Inputs, Outputs, and Validation

- **Register**: email (unique, valid format), password (strength rules), display name (required), accept terms (must be true), accept privacy (must be true) -- returns access token + account info
- **Login**: email, password -- returns access token + account info, or 401 if invalid
- **View profile**: authenticated request -- returns account ID, email, display name, status, free credits remaining, creation date
- **Update profile**: display name (optional) -- returns updated account
- **Delete account**: authenticated request -- 204 no content, all tags deactivated

## Edge Cases and Error States

- Duplicate email registration returns validation error
- Missing terms/privacy acceptance returns 400
- Login with deleted account returns 401
- Token expiry requires re-login (refresh tokens not yet implemented)
- Browser refresh loses the in-memory JWT; session restoration reads from encrypted browser storage but the Blazor Server prerender cycle can cause a redirect to login before the circuit establishes

## Dependencies

- [[Dashboard]] uses auth state for rendering protected routes
- [[Tags and QR Codes]] -- free credits allocated at registration
- [[Finder Page]] -- does not require authentication

## Gaps and Conflicts

- ⚠️ **Social login (Google, Facebook, Apple, Twitter/X)**: Documented in REQUIREMENTS.md (AUTH-02 through AUTH-04) and DESIGN.md, but NOT implemented in code. The API endpoints return 501 Not Implemented. The registration wireframe shows social login buttons.
- ⚠️ **Refresh tokens**: DESIGN.md specifies 15-minute access / 7-day refresh tokens. Code has refresh endpoint returning 501 Not Implemented. Dev config uses 120-minute access tokens as a workaround.
- ⚠️ **Account linking**: Documented requirement (AUTH-05) to link multiple auth providers to one account -- not implemented.
- ⚠️ **Session persistence bug**: GitHub issue #5 -- dashboard session does not survive page refresh. Current workaround is extended token expiry.
- ⚠️ **Dev auto-login**: The dashboard supports automatic login via configuration for development convenience -- not documented in design docs.
