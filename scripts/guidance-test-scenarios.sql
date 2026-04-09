-- =============================================================
-- Contextual Guidance — Test Scenario Setup
-- =============================================================
-- Run individual scenarios against the 'foundit' database.
-- Each scenario resets the test account to a specific journey stage.
-- Connection: Host=localhost;Port=5433;Database=foundit;User=foundit;Password=foundit_dev
--
-- Usage: psql -h localhost -p 5433 -U foundit -d foundit -f scripts/guidance-test-scenarios.sql
--   Or run individual sections in a SQL client.
-- =============================================================

-- =============================================
-- SCENARIO 1: BRAND NEW (0 items)
-- Dashboard should show SmartEmptyState
-- =============================================
-- Uncomment to run:

-- DELETE FROM "ScanEvents" WHERE "TagId" IN (SELECT "Id" FROM "Tags" WHERE "AccountId" = (SELECT "Id" FROM "AspNetUsers" WHERE "Email" = 'parent@test.com'));
-- DELETE FROM "Tags" WHERE "AccountId" = (SELECT "Id" FROM "AspNetUsers" WHERE "Email" = 'parent@test.com');
-- DELETE FROM "ItemPhotos" WHERE "ItemId" IN (SELECT "Id" FROM "Items" WHERE "AccountId" = (SELECT "Id" FROM "AspNetUsers" WHERE "Email" = 'parent@test.com'));
-- DELETE FROM "ItemCategory" WHERE "ItemsId" IN (SELECT "Id" FROM "Items" WHERE "AccountId" = (SELECT "Id" FROM "AspNetUsers" WHERE "Email" = 'parent@test.com'));
-- DELETE FROM "Items" WHERE "AccountId" = (SELECT "Id" FROM "AspNetUsers" WHERE "Email" = 'parent@test.com');
-- UPDATE "AspNetUsers" SET "HasUsedTrialTag" = false, "FreeCreditsRemaining" = 5 WHERE "Email" = 'parent@test.com';


-- =============================================
-- SCENARIO 2: FIRST ITEM (trial tag just issued, 90 days)
-- Dashboard should show CelebrationMoment + ExpiryBadge(90 days)
-- Item page should show print-at-home hint
-- =============================================
-- Run Scenario 1 first to clean up, then:

-- Step 1: Create an item via the app (click "Add Item" on dashboard)
--   → This auto-creates a trial tag with 90-day expiry
--   → Item goes straight to Active
--   → Dashboard shows celebration


-- =============================================
-- SCENARIO 3: PROTECTED (trial active, 72 days left)
-- Dashboard shows ExpiryBadge(normal), family hint if 0 members
-- Activities shows SmartEmptyState if 0 scans, or scan feed
-- =============================================

-- UPDATE "Tags"
-- SET "ExpiresAt" = NOW() + INTERVAL '72 days',
--     "GracePeriodEndsAt" = NOW() + INTERVAL '79 days'
-- WHERE "AccountId" = (SELECT "Id" FROM "AspNetUsers" WHERE "Email" = 'parent@test.com')
--   AND "IsTrialTag" = true;

-- Add some fake scans (optional — to test activity feed):
-- INSERT INTO "ScanEvents" ("Id", "TagId", "Type", "IpAddress", "IsRead", "CreatedAt")
-- SELECT gen_random_uuid(),
--        t."Id",
--        0, -- Scan type
--        '192.168.1.100',
--        false,
--        NOW() - INTERVAL '2 days'
-- FROM "Tags" t
-- WHERE t."AccountId" = (SELECT "Id" FROM "AspNetUsers" WHERE "Email" = 'parent@test.com')
--   AND t."IsTrialTag" = true
-- LIMIT 1;


-- =============================================
-- SCENARIO 4: EXPIRY WARNING (14 days left)
-- Dashboard shows InlineHint(accent) "expires in 14 days"
-- ExpiryBadge turns amber
-- Item page shows upgrade hint
-- Tags & Pricing shows upgrade card
-- =============================================

-- UPDATE "Tags"
-- SET "ExpiresAt" = NOW() + INTERVAL '14 days',
--     "GracePeriodEndsAt" = NOW() + INTERVAL '21 days'
-- WHERE "AccountId" = (SELECT "Id" FROM "AspNetUsers" WHERE "Email" = 'parent@test.com')
--   AND "IsTrialTag" = true;


-- =============================================
-- SCENARIO 4b: EXPIRY WARNING (3 days left — stronger nudge)
-- =============================================

-- UPDATE "Tags"
-- SET "ExpiresAt" = NOW() + INTERVAL '3 days',
--     "GracePeriodEndsAt" = NOW() + INTERVAL '10 days'
-- WHERE "AccountId" = (SELECT "Id" FROM "AspNetUsers" WHERE "Email" = 'parent@test.com')
--   AND "IsTrialTag" = true;


-- =============================================
-- SCENARIO 5: GRACE PERIOD (expired, 5 days grace left)
-- Dashboard shows InlineHint(urgent/red)
-- ExpiryBadge turns red "Trial expired"
-- Finder page shows "trial account" banner
-- =============================================

-- UPDATE "Tags"
-- SET "ExpiresAt" = NOW() - INTERVAL '2 days',
--     "GracePeriodEndsAt" = NOW() + INTERVAL '5 days'
-- WHERE "AccountId" = (SELECT "Id" FROM "AspNetUsers" WHERE "Email" = 'parent@test.com')
--   AND "IsTrialTag" = true;


-- =============================================
-- SCENARIO 6: FULLY EXPIRED (past grace period)
-- Finder page shows "tag no longer active"
-- Dashboard shows expired badge + urgent upgrade hint
-- =============================================

-- UPDATE "Tags"
-- SET "ExpiresAt" = NOW() - INTERVAL '10 days',
--     "GracePeriodEndsAt" = NOW() - INTERVAL '3 days'
-- WHERE "AccountId" = (SELECT "Id" FROM "AspNetUsers" WHERE "Email" = 'parent@test.com')
--   AND "IsTrialTag" = true;


-- =============================================
-- SCENARIO 7: SCAN LIMIT HIT (50 scans reached)
-- Same behaviour as time expiry — triggers grace period
-- =============================================

-- First set tag back to active (not time-expired):
-- UPDATE "Tags"
-- SET "ExpiresAt" = NOW() + INTERVAL '60 days',
--     "GracePeriodEndsAt" = NOW() + INTERVAL '67 days'
-- WHERE "AccountId" = (SELECT "Id" FROM "AspNetUsers" WHERE "Email" = 'parent@test.com')
--   AND "IsTrialTag" = true;

-- Then insert 50 scan events:
-- INSERT INTO "ScanEvents" ("Id", "TagId", "Type", "IpAddress", "IsRead", "CreatedAt")
-- SELECT gen_random_uuid(),
--        t."Id",
--        0,
--        '10.0.0.' || gs,
--        false,
--        NOW() - (gs || ' hours')::interval
-- FROM "Tags" t,
--      generate_series(1, 50) gs
-- WHERE t."AccountId" = (SELECT "Id" FROM "AspNetUsers" WHERE "Email" = 'parent@test.com')
--   AND t."IsTrialTag" = true;


-- =============================================
-- SCENARIO 8: UPGRADED (permanent tag, no prints ordered)
-- Dashboard shows CelebrationMoment "Tag upgraded!"
-- NextStepNudge shows "order professional prints"
-- Print flow becomes available
-- =============================================

-- UPDATE "Tags"
-- SET "IsTrialTag" = false,
--     "ExpiresAt" = NULL,
--     "GracePeriodEndsAt" = NULL,
--     "TrialScanLimit" = NULL,
--     "TrialReportLimit" = NULL
-- WHERE "AccountId" = (SELECT "Id" FROM "AspNetUsers" WHERE "Email" = 'parent@test.com');


-- =============================================
-- SCENARIO 9: POWER USER (multiple items, prints ordered)
-- No guidance shown — clean workspace
-- =============================================

-- First ensure tag is permanent (run Scenario 8)
-- Then add more items (create via app, they'll go to Draft since trial is used)
-- Allocate credits to activate them
-- To simulate "has ordered prints", add an order with status Paid:
-- (For now, the guidance system checks HasEverOrderedPrints which is TODO)


-- =============================================
-- UTILITY: Check current state
-- =============================================

-- SELECT u."Email", u."HasUsedTrialTag", u."FreeCreditsRemaining",
--        t."IsTrialTag", t."ExpiresAt", t."GracePeriodEndsAt",
--        t."TrialScanLimit", t."TrialReportLimit",
--        i."Name" AS "ItemName", i."Status" AS "ItemStatus",
--        (SELECT COUNT(*) FROM "ScanEvents" se WHERE se."TagId" = t."Id" AND se."Type" = 0) AS "ScanCount",
--        (SELECT COUNT(*) FROM "ScanEvents" se WHERE se."TagId" = t."Id" AND se."Type" = 1) AS "ReportCount"
-- FROM "AspNetUsers" u
-- LEFT JOIN "Tags" t ON t."AccountId" = u."Id"
-- LEFT JOIN "Items" i ON i."Id" = t."ItemId"
-- WHERE u."Email" = 'parent@test.com';


-- =============================================
-- UTILITY: Get finder URL for trial tag
-- =============================================

-- SELECT 'https://localhost:5269/item/' || t."OpaqueId" AS "FinderUrl"
-- FROM "Tags" t
-- WHERE t."AccountId" = (SELECT "Id" FROM "AspNetUsers" WHERE "Email" = 'parent@test.com')
-- LIMIT 1;
