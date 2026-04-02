# i18n Framework

**GitHub Issue**: #35 — Feature: i18n framework
**Phase**: 6 — Launch Readiness
**Status**: Planned

## What It's Meant to Do

Set up the internationalisation infrastructure so the application can be translated into multiple languages. English is the only language required at launch, but the framework must be in place so that translations can be added later without code changes.

## Acceptance Criteria (from issue)

- IStringLocalizer setup across all user-facing projects
- English .resx resource files containing all hardcoded strings
- Accept-Language middleware for automatic language detection
- At least one Afrikaans translation file to prove the framework works end-to-end

## How It Relates to Existing Features

- [[Dashboard]] — all labels, headings, button text, validation messages, and toast notifications need to be wrapped in localisation calls
- [[Finder Page]] — the finder page is public-facing and may be accessed by anyone; language detection matters here more than anywhere else
- [[Landing Page]] — marketing copy should be localisable, though it may be handled separately if the landing page is static HTML
- [[Onboarding Flow]] — onboarding text is especially important to get right in the user's language since it is their first experience
- [[Notifications]] — notification titles and bodies sent via email or push need localised templates
- Currency formatting (ZAR) and date formatting should use CultureInfo to respect locale conventions

## Open Questions

- Should the [[Finder Page]] auto-detect language from the browser's Accept-Language header, or should it inherit a language preference from the item owner's account settings? The finder is a stranger, not the account holder, so Accept-Language is more appropriate — but the item owner might want the page in a specific language.
- How many strings need extraction? This is effectively a full audit of all hardcoded strings across three applications (API error messages, dashboard UI, finder page). What is the scope and effort estimate?
- Afrikaans is the second most common home language in the Western Cape. Zulu and Xhosa are nationally significant. What is the priority order after English?
- Should the finder page support an explicit language selector, or is automatic detection from the browser sufficient?
- The DESIGN.md specifies IStringLocalizer with .resx files. Should the Finder Page (which is a separate Razor Pages project) use the same shared .resx files, or maintain its own?
- MudBlazor components have their own localisation system. How does this integrate with the .resx approach?
- Plural forms and gendered language: does the framework need to handle these, or is English-style string interpolation sufficient for the initial languages?
