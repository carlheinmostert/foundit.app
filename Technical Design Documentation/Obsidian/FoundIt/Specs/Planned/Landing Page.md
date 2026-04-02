# Landing Page

**GitHub Issue**: #33 — Feature: Landing page
**Phase**: 6 — Launch Readiness
**Status**: Planned

## What It's Meant to Do

A public marketing page that introduces FoundIt, explains the value proposition, shows pricing, and drives registration. This is the first thing potential customers see at foundit.app.

## Acceptance Criteria (from issue)

- Hero section with value proposition
- How-it-works section (3-4 steps)
- Pricing teaser
- Call-to-action (register)
- Styled with brand tokens (navy #0d1f3c, lime #7fff4f, Fraunces/DM Sans)

## Design Intent (from wireframes)

The landing page wireframe shows:

- Navigation bar with logo, tagline, nav links, Log In and Get Started buttons
- Hero: "Your child's stuff, always findable." with lime accent
- 4-step process: Register, Tag, Someone Finds, You Get Notified
- Free banner: "First 5 items FREE FOR LIFE. No credit card needed."
- "Why FoundIt" section: 6 feature cards (privacy-first, family account, no app needed, optional rewards, scans logged, works everywhere)
- Pricing section: no subscriptions, DIY or order stickers, family bundles
- Testimonials: 3 review cards with 5-star ratings
- Final CTA: "Start tagging your stuff"
- Footer: "Made in South Africa" with links

## How It Relates to Existing Features

- [[Authentication]] — the Register CTA links to the registration flow
- [[Onboarding Flow]] — new registrations arriving from the landing page should enter onboarding immediately
- The landing page is a separate concern from both the [[Dashboard]] (Blazor Server) and [[Finder Page]] (Razor Pages). It has no authenticated state and no dynamic server-rendered content.
- [[Admin Price Catalogue]] — pricing displayed on the landing page must stay consistent with the catalogue

## Open Questions

- Should the landing page be a static HTML page, a Razor Page, or part of the Blazor app? Static HTML would be fastest to load and best for SEO. A Razor Page keeps it within the existing project structure but adds server overhead for a page that has no dynamic content.
- Domain: GitHub issue #1 confirms foundit.app as the domain. Is the domain purchased and configured?
- Testimonials: are these real or placeholder? Are there beta users who can provide testimonials before launch?
- Pricing section: final pricing structure needs to be defined in [[Admin Price Catalogue]] before the landing page can show real numbers. Until then, the wireframe copy ("no subscriptions, pay per sticker") serves as a placeholder.
- SEO and meta tags: does the landing page need structured data (JSON-LD), OpenGraph tags for social sharing, and a robots.txt/sitemap?
- Analytics: should the landing page have tracking (Google Analytics, Plausible, etc.)? If so, this affects CSP headers in [[Security Hardening]].
- Mobile responsiveness: the wireframe appears to be desktop-first. What is the expected mobile layout?
