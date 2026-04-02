# Self-Print Brand Compliance

**GitHub Issue**: #7 — T&C Enforcing Self Print Adherence
**Phase**: Undetermined
**Status**: Discussion

## What It's Meant to Do

Address the challenge of users who self-print QR tags: they must print in colour and follow brand guidelines for the tags to be recognisable, scannable, and trustworthy. The concern is that poor-quality self-prints damage trust in the FoundIt system. A finder who encounters a faded, monochrome, or incorrectly sized tag may not trust it enough to scan it, which defeats the purpose of the tag entirely.

This spec is about how to communicate and enforce brand compliance for self-printed tags without burying the requirements in legal documents that nobody reads.

## Context (from issue)

The issue was raised as a discussion point rather than a defined feature. If FoundIt allows self-printing, users need to be clearly informed that they must print in colour and adhere to brand guidelines. Failure to comply could result in account suspension. The challenge is communicating this in a user-friendly way, not buried in Terms and Conditions.

The core tension: FoundIt needs to protect brand integrity and scan reliability, but heavy-handed enforcement risks alienating users who are simply trying to protect their children's belongings.

## How It Relates to Existing Features

- [[Tags and QR Codes]] — the QR code design uses lime green on black, which requires colour printing to maintain the branded appearance and scanner contrast
- [[Print Templates]] — templates are designed for professional printing but self-printing needs the same visual standards applied in a home-printer context
- [[Print Orders and Fulfillment]] — professional prints guarantee brand compliance because FoundIt controls the output; self-prints hand that control to the user
- [[Admin Price Catalogue]] — the pricing model creates an incentive question: if self-printing is free but unreliable, does that undercut paid professional prints or complement them?
- [[Credit System and Cart]] — the self-print download flow would happen after a logical tag is created but before (or instead of) a print order
- [[Onboarding Flow]] — first-time users choosing self-print need guidance at the point where they first encounter the option, not after the fact
- [[Dashboard]] — the download/self-print action likely lives on the tag detail page within the dashboard
- The Terms and Conditions (TERMS_AND_CONDITIONS.md) would need a clause about self-print requirements, but the spec's premise is that T&C alone is insufficient

## Open Questions

- What specific brand guidelines must self-printers follow? Colour accuracy tolerances, minimum physical size, paper type or weight, lamination recommendations?
- How is compliance detected? Can FoundIt tell if a self-printed tag does not meet standards, or is this only discoverable when a finder reports a problem?
- What are the consequences of non-compliance? Account suspension seems disproportionate for a printing issue. A graduated approach (guidance, then warnings, then restrictions) may be more appropriate.
- Should the self-print download page include prominent printing instructions inline, rather than linking to a separate document?
- Could the QR download bundle include a "printing guide" PDF alongside the QR image, with colour swatches and size rulers for verification?
- Is there a minimum print resolution or DPI requirement, and can the download file enforce this by providing only high-resolution assets?
- Should finders be able to report poorly-printed tags that are hard to scan? If so, what happens with that report?
- The Brand Config Tool defines visual parameters for QR generation. Should self-print guidelines be auto-generated from those parameters so they stay in sync when the brand evolves?
- Is there a middle ground between "fully professional print" and "uncontrolled self-print"? For example, a print-at-home template that constrains layout and colour, reducing the ways a user can get it wrong.
- Should self-printed tags be visually distinguishable from professionally printed ones, or should they look identical when done correctly?
