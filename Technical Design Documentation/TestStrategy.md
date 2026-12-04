# FoundIt Test Strategy

## Version History

| Version | Date       | Description                                          |
|---------|------------|------------------------------------------------------|
| 1.0     | 2026-03-30 | Initial document — 51 tests across 6 suites          |
| 1.1     | 2026-03-31 | Added print template endpoint, updated controller/entity lists |
| 1.2     | 2026-04-24 | Added PrintSessionTests (6) and PaymentTests (6); extracted GetAccountId to ApiControllerBase; refactored NotificationService fire-and-forget |

## Table of Contents

- [1. Overview](#1-overview)
- [2. Architecture](#2-architecture)
  - [2.1 Test Infrastructure](#21-test-infrastructure)
  - [2.2 Why Testcontainers, Not Mocks](#22-why-testcontainers-not-mocks)
  - [2.3 Source Hash Build Verification](#23-source-hash-build-verification)
- [3. Test Suites](#3-test-suites)
  - [3.1 Infrastructure Tests (12 tests)](#31-infrastructure-tests-12-tests)
  - [3.2 Auth Tests (8 tests)](#32-auth-tests-8-tests)
  - [3.3 Item Tests (12 tests)](#33-item-tests-12-tests)
  - [3.4 Category Tests (8 tests)](#34-category-tests-8-tests)
  - [3.5 Tag Tests (5 tests)](#35-tag-tests-5-tests)
  - [3.6 Family Member Tests (5 tests)](#36-family-member-tests-5-tests)
- [3.7 Print Session Tests (6 tests)](#37-print-session-tests-6-tests)
- [3.8 Payment Tests (6 tests)](#38-payment-tests-6-tests)
- [4. Running Tests](#4-running-tests)
  - [4.1 Full Suite](#41-full-suite)
  - [4.2 Filtered Runs](#42-filtered-runs)
  - [4.3 Negative Test: Stale DLL Detection](#43-negative-test-stale-dll-detection)
- [5. What Each Layer Catches](#5-what-each-layer-catches)
- [6. Commit Workflow](#6-commit-workflow)
- [7. Known Gaps and Future Work](#7-known-gaps-and-future-work)

---

## 1. Overview

[Back to Table of Contents](#table-of-contents)

All tests are API integration tests running against a real PostgreSQL database via Testcontainers. There are no mocked database tests — this is a deliberate decision after a prior incident where mocked tests passed but a production migration failed.

| Metric        | Value                                        |
|---------------|----------------------------------------------|
| Framework     | xUnit                                        |
| Assertions    | FluentAssertions                             |
| Database      | Testcontainers.PostgreSql (postgres:16-alpine)|
| PDF generation| QuestPDF                                     |
| Image processing | SixLabors.ImageSharp.Drawing              |
| Project       | `src/FoundIt.Api.Tests`                      |
| Total tests   | 63 (51 existing + 6 PrintSession + 6 Payment) |
| Typical run   | ~2–3 seconds                                 |

---

## 2. Architecture

[Back to Table of Contents](#table-of-contents)

### 2.1 Test Infrastructure

[Back to Table of Contents](#table-of-contents)

**`FoundItWebFactory`** (`Infrastructure/FoundItWebFactory.cs`)

A custom `WebApplicationFactory<Program>` that:

1. Starts a disposable PostgreSQL container via Testcontainers
2. Swaps the real `AppDbContext` registration to point at the container
3. Lets `Program.cs` run its normal startup — including `db.Database.MigrateAsync()` and `SeedData.SeedCatalogueDataAsync()`
4. Provides `CreateAuthenticatedClientAsync()` which registers a user, logs in, and returns an `HttpClient` with a valid JWT Bearer token

**`TestBase`** (`Infrastructure/TestBase.cs`)

Abstract base class providing:
- `Factory` — the shared `FoundItWebFactory` instance (one per test class via `IClassFixture`)
- `Client` — an unauthenticated `HttpClient` for testing anonymous endpoints

Each test method that needs auth calls `Factory.CreateAuthenticatedClientAsync(email: "unique-per-test@example.com")` with a unique email to guarantee isolation between tests.

**Key services under test** (exercised via integration tests through their controllers):
- `PrintAssetService` — generates print-ready PDF assets via QuestPDF
- `BrandedQrService` — generates branded QR codes with FoundIt styling via SixLabors.ImageSharp.Drawing

### 2.2 Why Testcontainers, Not Mocks

[Back to Table of Contents](#table-of-contents)

We run every test against a real PostgreSQL instance because:

1. **Migration verification** — the exact same `MigrateAsync()` that runs in production runs in tests. If a migration is broken, tests fail.
2. **EF Core behaviour fidelity** — .NET 10's EF Core has bugs (ghost properties, `PendingModelChangesWarning`) that only surface against a real database. An in-memory provider would hide them.
3. **Seed data validation** — the seed data (`SeedData.SeedCatalogueDataAsync`) runs against the test database, proving it works with the current schema.
4. **Query correctness** — EF-to-SQL translation differences (e.g., `AsSplitQuery`, `IgnoreQueryFilters`, client-side evaluation) are caught because queries actually execute.

The trade-off is that Docker must be running. Tests take ~2–3s (container startup is the bottleneck), which is acceptable for a 51-test suite.

### 2.3 Source Hash Build Verification

[Back to Table of Contents](#table-of-contents)

Both `FoundIt.Api.csproj` and `FoundIt.Shared.csproj` contain a `ComputeSourceHash` MSBuild target that runs before every compile:

```
find . -name '*.cs' ! -path './obj/*' ! -path './bin/*' -print0 \
  | sort -z | xargs -0 cat | shasum -a 256 | cut -c1-16
```

This produces a 16-character hex hash of **all source file content** (not just file names), which is embedded into the assembly as:

```csharp
[assembly: AssemblyMetadata("SourceHash", "2b2a943447c52ea4")]
```

At test time, `LoadedApiAssembly_MatchesCurrentSource` and `LoadedSharedAssembly_MatchesCurrentSource` re-run the same shell command against current source on disk and compare. If they differ, the test fails with:

```
DLL was built from hash '2b2a943447c52ea4'
but current source has hash '6cb6e0546d7d0129'.
The running DLL is stale — rebuild or kill zombie dotnet processes.
```

This catches:
- Zombie `dotnet` processes serving old DLLs (our most painful debugging session — issue #11)
- Forgetting to rebuild after editing service logic
- Test runner picking up a cached DLL from a different build configuration

---

## 3. Test Suites

[Back to Table of Contents](#table-of-contents)

### 3.1 Infrastructure Tests (12 tests)

[Back to Table of Contents](#table-of-contents)

**File:** `Infrastructure/DatabaseInfrastructureTests.cs`

These are guardrails against the EF Core and build issues we've encountered. They run before (and alongside) the functional tests.

#### Database Integrity

| Test | What it catches | Origin |
|------|----------------|--------|
| `Model_HasNoPendingMigrations` | Defined migrations don't match applied migrations. Catches forgotten `dotnet ef migrations add`. | PendingModelChangesWarning crash |
| `AllMigrations_ApplyCleanly` | Migrations fail to apply to a fresh database. | `credit_bundles` table missing on first test run |
| `AllEntityTables_ExistInDatabase` | A `DbSet<T>` exists but the migration never created the table. | Catalogue entities added without migration |
| `AllMappedColumns_ExistInDatabase` | EF model has a property but the column doesn't exist in the database. | **LockedAt ghost property** — EF tried to INSERT a column that was never created (issue #8) |
| `SeedData_RunsWithoutErrors` | `SeedCatalogueDataAsync` crashed because a table didn't exist. | `credit_bundles` seed failure |

#### Build Freshness

| Test | What it catches | Origin |
|------|----------------|--------|
| `LoadedAssembly_ContainsAllExpectedControllers` | Old DLL missing a recently added controller (e.g., `SystemCategoriesController`). Reflects against the running assembly. | Zombie process scenario |
| `AllExpectedEndpoints_AreRoutable` | Routes return 404 instead of 200/401. Proves every endpoint group is registered in the running host. | Zombie process scenario |
| `LoadedAssembly_ContainsAllExpectedEntities` | Stale `FoundIt.Shared.dll` missing entities like `CreditBundle`. | Zombie process scenario |
| `LoadedAssembly_IsRecentBuild` | DLL on disk is older than 24 hours. | Forgotten rebuild |
| `LoadedApiAssembly_MatchesCurrentSource` | **Source hash mismatch** — the DLL was built from different code than what's currently on disk. Catches any implementation change, not just structural. | Zombie process serving old DLL (issue #11) |
| `LoadedSharedAssembly_MatchesCurrentSource` | Same as above for `FoundIt.Shared.dll`. | Stale entity/DTO changes |
| `HealthEndpoint_ReturnsHealthy` | Host failed to start entirely. Basic smoke test. | General |

**Current expected controllers:** includes `PrintTemplatesController` (added v1.1).

**Current expected endpoints:** includes `/v1/print-templates` (added v1.1).

**Maintenance:** When adding a new controller, add its name to the `expectedControllers` array. When adding a new entity, add it to `expectedEntities`. When adding a new endpoint group, add it to `endpointChecks`.

### 3.2 Auth Tests (8 tests)

[Back to Table of Contents](#table-of-contents)

**File:** `AuthTests.cs`

| Test | Endpoint | Verifies |
|------|----------|----------|
| `Register_ValidRequest_ReturnsCreatedWithToken` | `POST /v1/auth/register` | 201, returns `accessToken` |
| `Register_DuplicateEmail_ReturnsValidationProblem` | `POST /v1/auth/register` | Duplicate email rejected |
| `Register_MissingTermsAcceptance_ReturnsBadRequest` | `POST /v1/auth/register` | `acceptTerms: false` → 400 |
| `Login_ValidCredentials_ReturnsToken` | `POST /v1/auth/login` | 200, returns `accessToken` |
| `Login_InvalidPassword_ReturnsUnauthorized` | `POST /v1/auth/login` | Wrong password → 401 |
| `Me_Authenticated_ReturnsAccountInfo` | `GET /v1/auth/me` | Returns display name and email |
| `Me_Unauthenticated_ReturnsUnauthorized` | `GET /v1/auth/me` | No token → 401 |
| `UpdateMe_ChangesDisplayName` | `PATCH /v1/auth/me` | Display name updates |
| `DeleteMe_ReturnsNoContent` | `DELETE /v1/auth/me` | 204, post-delete login returns 401 |

### 3.3 Item Tests (12 tests)

[Back to Table of Contents](#table-of-contents)

**File:** `ItemTests.cs`

| Test | Endpoint | Verifies |
|------|----------|----------|
| `CreateItem_ValidRequest_ReturnsCreated` | `POST /v1/items` | 201, name/description returned |
| `CreateItem_WithCategoryId_ReturnsCategoryInfo` | `POST /v1/items` | CategoryId populates `categoryName` in response |
| `CreateItem_WithL2Category_ReturnsParentCategoryName` | `POST /v1/items` | L2 category populates `parentCategoryName` |
| `GetItems_ReturnsOwnItemsOnly` | `GET /v1/items` | Account isolation — user A can't see user B's items |
| `GetItems_Unauthenticated_ReturnsUnauthorized` | `GET /v1/items` | No token → 401 |
| `GetItems_FilterByCategoryId_ReturnsFilteredResults` | `GET /v1/items?categoryId=` | Only matching items returned |
| `UpdateItem_ChangesName` | `PATCH /v1/items/{id}` | Name updates |
| `UpdateItem_ChangesCategory` | `PATCH /v1/items/{id}` | Category switches via PATCH |
| `UpdateItem_PrivacyToggles` | `PATCH /v1/items/{id}` | `showNameOnTag`/`showNameOnFinder` toggle |
| `DeleteItem_ReturnsNoContent` | `DELETE /v1/items/{id}` | 204, subsequent GET returns 404 |
| `DeleteItem_NonexistentId_ReturnsNotFound` | `DELETE /v1/items/{id}` | Random GUID → 404 |
| `MarkAsLost_ThenFound_UpdatesStatus` | `POST /v1/items/{id}/lost` + `/found` | Status transitions: Draft → Active → Lost → Active |

### 3.4 Category Tests (8 tests)

[Back to Table of Contents](#table-of-contents)

**File:** `CategoryTests.cs`

| Test | Endpoint | Verifies |
|------|----------|----------|
| `GetCategories_Authenticated_ReturnsSeededData` | `GET /v1/categories` | System categories included in response |
| `GetCategories_Unauthenticated_ReturnsUnauthorized` | `GET /v1/categories` | No token → 401 |
| `CreateCategory_ValidRequest_ReturnsCreated` | `POST /v1/categories` | 201, custom category name returned |
| `CreateCategory_DuplicateName_ReturnsConflict` | `POST /v1/categories` | Same name twice → 409 |
| `DeleteCategory_OwnCustomCategory_ReturnsNoContent` | `DELETE /v1/categories/{id}` | 204 |
| `GetSystemCategories_Anonymous_ReturnsOk` | `GET /v1/system-categories` | **[AllowAnonymous]** — 200 without auth |
| `GetSystemCategories_ReturnsHierarchicalStructure` | `GET /v1/system-categories` | L1 categories have `id`, `name`, `children` array |
| `GetSystemCategories_L2CategoriesHaveParentId` | `GET /v1/system-categories` | Child categories reference parent via `parentId` |

### 3.5 Tag Tests (5 tests)

[Back to Table of Contents](#table-of-contents)

**File:** `TagTests.cs`

| Test | Endpoint | Verifies |
|------|----------|----------|
| `CreateTag_UsesCredit_ReturnsCreated` | `POST /v1/tags` | 201, `freeCreditsRemaining` decrements |
| `CreateTag_DuplicateForItem_ReturnsConflict` | `POST /v1/tags` | Second tag for same item → 400 (item no longer in Draft status) |
| `GetTags_ReturnsAccountTags` | `GET /v1/tags` | Returns tags belonging to the account |
| `GetQrCode_ReturnsImage` | `GET /v1/tags/{id}/qr` | Content-Type is `image/png` |
| `TransferTag_ValidEmail_ReturnsOk` | `POST /v1/tags/{id}/transfer` | Tag transferred to different account |

### 3.6 Family Member Tests (5 tests)

[Back to Table of Contents](#table-of-contents)

**File:** `FamilyMemberTests.cs`

| Test | Endpoint | Verifies |
|------|----------|----------|
| `CreateFamilyMember_ValidRequest_ReturnsCreated` | `POST /v1/family-members` | 201, name returned |
| `GetFamilyMembers_ReturnsOwnMembersOnly` | `GET /v1/family-members` | Account isolation |
| `UpdateFamilyMember_ChangesDisplayName` | `PATCH /v1/family-members/{id}` | Display name updates |
| `DeleteFamilyMember_ReturnsNoContent` | `DELETE /v1/family-members/{id}` | 204 |
| `DeleteFamilyMember_NonexistentId_ReturnsNotFound` | `DELETE /v1/family-members/{id}` | Random GUID → 404 |

### 3.7 Print Session Tests (6 tests)

[Back to Table of Contents](#table-of-contents)

**File:** `PrintSessionTests.cs`

| Test | Endpoint | Verifies |
|------|----------|----------|
| `Reserve_WithoutCredits_Returns402` | `POST /v1/print-sessions` | No credits → 402 Payment Required |
| `Reserve_UnknownItem_Returns404` | `POST /v1/print-sessions` | Unknown item ID → 404 |
| `Reserve_ZeroStickerCount_ReturnsBadRequest` | `POST /v1/print-sessions` | Zero stickers → 400 |
| `Confirm_UnknownSession_Returns404` | `POST /v1/print-sessions/{id}/confirm` | Unknown session → 404 |
| `Refund_UnknownSession_Returns404` | `POST /v1/print-sessions/{id}/refund` | Unknown session → 404 |
| `Reserve_Unauthenticated_Returns401` | `POST /v1/print-sessions` | No token → 401 |

### 3.8 Payment Tests (6 tests)

[Back to Table of Contents](#table-of-contents)

**File:** `PaymentTests.cs`

| Test | Endpoint | Verifies |
|------|----------|----------|
| `Checkout_Unauthenticated_Returns401` | `POST /v1/payments/checkout` | No token → 401 |
| `Checkout_EmptyCart_ReturnsBadRequest` | `POST /v1/payments/checkout` | No cart → 400 |
| `Notify_EmptyBody_Returns200` | `POST /v1/payments/notify` | ITN always returns 200 (PayFast spec) |
| `Notify_MalformedBody_Returns200` | `POST /v1/payments/notify` | Malformed ITN body → 200 (not 500) |
| `Cancel_UnknownPayment_ReturnsNotFound` | `POST /v1/payments/{id}/cancel` | Unknown payment → 404 |
| `GetCart_EmptyCart_ReturnsNullOk` | `GET /v1/orders/cart` | Empty cart returns 200 with null body |

---

## 4. Running Tests

[Back to Table of Contents](#table-of-contents)

**Prerequisites:** Docker must be running (Testcontainers spins up a PostgreSQL container).

### 4.1 Full Suite

[Back to Table of Contents](#table-of-contents)

```bash
dotnet test src/FoundIt.Api.Tests/FoundIt.Api.Tests.csproj
```

### 4.2 Filtered Runs

[Back to Table of Contents](#table-of-contents)

```bash
# Infrastructure only
dotnet test src/FoundIt.Api.Tests --filter "DatabaseInfrastructure"

# Single suite
dotnet test src/FoundIt.Api.Tests --filter "ItemTests"

# Single test
dotnet test src/FoundIt.Api.Tests --filter "CreateItem_WithCategoryId_ReturnsCategoryInfo"
```

### 4.3 Negative Test: Stale DLL Detection

[Back to Table of Contents](#table-of-contents)

To prove the source hash verification works, intentionally create a stale DLL:

```bash
# 1. Build normally (hash embedded)
dotnet build src/FoundIt.Api.Tests/FoundIt.Api.Tests.csproj -q

# 2. Modify source WITHOUT rebuilding
echo "// stale-test" >> src/FoundIt.Api/Services/ItemService.cs

# 3. Run test with --no-build (uses old DLL)
dotnet test src/FoundIt.Api.Tests --no-build --filter "LoadedApiAssembly_MatchesCurrentSource"
# → FAILS: "DLL was built from hash 'abc...' but current source has hash 'xyz...'"

# 4. Clean up
git checkout src/FoundIt.Api/Services/ItemService.cs
```

This simulates the zombie process scenario where a `dotnet` process serves an old DLL while the source has changed.

---

## 5. What Each Layer Catches

[Back to Table of Contents](#table-of-contents)

| Failure scenario | Which test(s) catch it |
|-----------------|----------------------|
| Migration never created a table | `AllEntityTables_ExistInDatabase` |
| Migration created table but missed a column | `AllMappedColumns_ExistInDatabase` |
| Model changed but `migrations add` was forgotten | `Model_HasNoPendingMigrations` |
| Seed data references a table that doesn't exist | `SeedData_RunsWithoutErrors` |
| Zombie process serving old DLL (same endpoints) | `LoadedApiAssembly_MatchesCurrentSource` |
| Zombie process serving old DLL (missing endpoint) | `AllExpectedEndpoints_AreRoutable` |
| Zombie process missing new controller class | `LoadedAssembly_ContainsAllExpectedControllers` |
| Stale Shared.dll missing new entity | `LoadedAssembly_ContainsAllExpectedEntities` |
| Forgot to rebuild after code change | `LoadedAssembly_IsRecentBuild` + source hash tests |
| CORS/Auth middleware not wired | `Me_Unauthenticated_ReturnsUnauthorized` |
| Account isolation broken | `GetItems_ReturnsOwnItemsOnly`, `GetFamilyMembers_ReturnsOwnMembersOnly` |
| Privacy toggle regression | `UpdateItem_PrivacyToggles` |
| Credit decrement not working | `CreateTag_UsesCredit_ReturnsCreated` |
| Category hierarchy broken | `GetSystemCategories_ReturnsHierarchicalStructure`, `GetSystemCategories_L2CategoriesHaveParentId` |
| Print template endpoint missing | `AllExpectedEndpoints_AreRoutable` (checks `/v1/print-templates`) |
| PrintTemplatesController not loaded | `LoadedAssembly_ContainsAllExpectedControllers` |

---

## 6. Commit Workflow

[Back to Table of Contents](#table-of-contents)

Every commit that changes API or Shared code must:

1. **Add/update tests** for the changed functionality
2. **Run the full suite** — all 51 tests must pass
3. **Include a test report** in the commit process confirming pass count

```
Passed! - Failed: 0, Passed: 51, Skipped: 0, Total: 51
```

When adding a new controller:
- Add its name to `expectedControllers` in `DatabaseInfrastructureTests`
- Add its primary GET endpoint to `endpointChecks`

When adding a new entity:
- Add its name to `expectedEntities` in `DatabaseInfrastructureTests`

When adding a new migration:
- The `Model_HasNoPendingMigrations` and `AllMigrations_ApplyCleanly` tests will verify it

---

## 7. Known Gaps and Future Work

[Back to Table of Contents](#table-of-contents)

| Gap | Priority | Notes |
|-----|----------|-------|
| No frontend/Blazor tests | Medium | Dashboard (Blazor Server) and Finder (Razor Pages) are untested. bUnit or Playwright would cover this. |
| No load/performance tests | Low | Tag scanning endpoint (`/v1/system-categories`) is public — rate limiting is configured but untested. |
| No photo upload tests | Medium | `PhotosController` upload + ImageSharp processing untested. Requires multipart form data in test client. |
| No notification hub tests | Low | SignalR `NotificationHub` untested. Requires SignalR test client. |
| No scan event tests | Medium | `ItemScanEventsController` and `TagScanEventsController` lack dedicated test suites. |
| No print template tests | Medium | `PrintTemplatesController` covered by infrastructure routability but lacks dedicated CRUD test suite. PrintAssetService (QuestPDF) and BrandedQrService (ImageSharp.Drawing) untested in isolation. |
| No full PayFast payment-complete test | High | ITN with a valid signature and a real payment in the DB is untested. Requires a test fixture that creates Payment rows and generates a valid PayFast HMAC signature. |
| No PrintSession confirm/refund with real credit | High | Happy-path tests (reserve → confirm, reserve → refund) require a credit bundle purchase, which depends on PayFast ITN. Consider a seed helper that grants credits directly in the test database. |
| Source hash is macOS-only | Low | The `find \| sort \| shasum` command is POSIX but untested on Windows. CI would need adaptation. |
