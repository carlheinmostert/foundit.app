# Foundly Dot Matrix Font -- Design

[Back to Design Specs](.)

---

## Table of Contents

- [What It Is](#what-it-is)
- [Where It Lives](#where-it-lives)
- [Hard Rules -- Never Use For](#hard-rules--never-use-for)
- [Safe To Use For](#safe-to-use-for)
- [Currently Applied On](#currently-applied-on)
- [How To Add New Uses](#how-to-add-new-uses)
- [Fallback Strategy](#fallback-strategy)
- [Known Limitations](#known-limitations)

---

## What It Is

[Back to top](#table-of-contents)

**Foundly Dot Matrix Regular** is a custom display-only face designed to pair with the brand logotype. PostScript name `FoundlyDotMatrix-Regular`. 7x9 round-dot grid, proportional spacing, single weight.

The glyph pipeline (source, build script, glyph map) lives in `Brand/BMS/Logo Generator Working Folder/font/` -- see its `README.md`. The binary artefact is a ~2KB WOFF2.

**Character set -- 78 glyphs, ASCII only:**
- A-Z, a-z (52)
- 0-9 (10)
- Punctuation: `. , ! ? ' " - + : ; ( ) & / |` (15)
- Space (1)

**Internal-use only.** No trademark clearance has been completed. Do not ship to a public CDN or expose outside Foundly-controlled surfaces.

## Where It Lives

[Back to top](#table-of-contents)

Two copies of the WOFF2 are served from the Blazor apps:

- `src/FoundIt.Web/wwwroot/fonts/foundly-dot-matrix.woff2`
- `src/FoundIt.Finder/wwwroot/fonts/foundly-dot-matrix.woff2`

Each app registers the face with a single `@font-face` block near the top of its stylesheet:

- **Web:** `src/FoundIt.Web/wwwroot/app.css` (just below the `:root` tokens)
- **Finder:** inline style block in `src/FoundIt.Finder/Pages/_Layout.cshtml`

Both apps expose the font as a CSS custom property `--font-dotmatrix` and a utility class `.font-dotmatrix`. The Web app additionally wires the font into several semantic selectors (`.breadcrumb-bar`, `.card-reward`, `.flow-step-num`, `.card-title`, etc) in the "Dot-matrix display applications" block of `app.css`.

Reference preview page: `/brand-fonts` in the Web app -- unlisted, shows the full character set, size ladder, logo pairing, and in-context samples.

## Hard Rules -- Never Use For

[Back to top](#table-of-contents)

Breaking any of these silently degrades the brand surface or creates accessibility regressions. When Carl asks for a font change that would cross one of these lines, **push back and explain which rule applies** before making the change. If Carl confirms he wants the rule broken anyway, cite which one and proceed.

1. **User-entered content.** Item names, family member names, descriptions, item messages -- anything the user typed or pasted will contain characters the 78-glyph set doesn't cover:
   - Curly apostrophe `'` (U+2019) -- iOS and macOS auto-replace straight `'` with curly.
   - Em and en dashes (U+2014, U+2013) -- auto-replaced from `--`.
   - Accented letters -- `EMILIE`, `Zoe`, `Soren`, any `n`/`e`/`o`/`a` variants.
   - Curly quotes, ellipsis `...`, no-break space, bullets, emoji, symbols.
   - Anything pasted from WhatsApp, Word, web pages.
   Missing glyphs silently fall back to the backup font, producing multi-font strings like "EMMA" + fallback-quote + "S LUNCHBOX".

2. **Anything below 16px.** The font is unreadable below about 16px -- the 7x9 round-dot grid needs screen real estate to resolve. Filter labels, chip counters, form captions, footnotes, dense tables -- none of these survive at typical UI sizes.

3. **Body text.** Paragraphs, multi-sentence descriptions, empty-state explainers longer than one line, terms of service text, help copy. Even at 16px+ the font fatigues readers after about 4 words.

4. **Mixed case running longer than ~4 words.** Long strings become ransom notes. "CATEGORY" and "LOST - REWARD" work. "Emma's blue school lunchbox from Woolworths" does not.

5. **Form fields.** Input values, placeholders, validation messages, select options. Forms are a reading context; the font is a display context. They fight.

6. **Link text that wraps.** Breadcrumbs above 20px are fine because they don't wrap; wrapped navigation text in the font looks accidentally broken.

7. **Print fulfilment output.** The admin pre-print batch print view, PrintTemplate rendering, PayFast invoice PDFs, customer-facing PDFs. Trademark clearance is not yet in place -- keep the face inside Foundly-controlled surfaces until that is resolved.

8. **Anything a screen reader would benefit from being in the brand body face.** The font renders, but assistive tech handles familiar body faces more gracefully at low vision settings.

9. **Inline mixing with another font on the same baseline.** Never place a dot-matrix span next to a span in another face on a single text line where the two share a baseline -- for example a DM Sans label followed by a dot-matrix count like `All 12`, or a Fraunces readout followed by a DM Sans suffix like `47 left`. The dot-matrix face has different metrics (baseline position, x-height, cap-height) from Fraunces and DM Sans, so the two siblings visibly misalign no matter what `vertical-align`, `line-height`, or `align-items` you set on the parent. **Either the whole line is dot-matrix or none of it is.** If you want a mix, split the elements onto different visual rows so they are not sharing a baseline.
   - Example offenders that were caught and reverted on 2026-04-11: dashboard filter chip counts (`.filter-chip .chip-count`), admin fulfillment tab counts (`.bf-fulfillment-count`), self-print credits readout (`.bf-self-print-credits` + "left" suffix).
   - Safe counter-example: the header credits badge (`.credits-badge`) is whole-line dot-matrix -- no siblings in a different face share its baseline.

## Safe To Use For

[Back to top](#table-of-contents)

The font excels in a narrow band: **display-only, static, short, all-caps, greater than or equal to 16px**. Specifically:

- Numeric readouts -- credit balances, scan counts, reward amounts, stat badges, print credits remaining.
- Short all-caps labels from a fixed vocabulary -- "LOST", "ACTIVE", "PREMIUM", "QUEUED", "DELIVERED".
- Section headers and eyebrow labels that come from code, not user input.
- Step indicators in flows (1 / 2 / 3 / 4 / 5).
- Breadcrumb chains (chain uses 20px which is above the floor).
- Taglines that are fixed brand strings -- "FOUNDLY.APP", "Scan. Reunite. Repeat."
- L1 category names on item cards (they come from a fixed system category list, not user input).

## Currently Applied On

[Back to top](#table-of-contents)

See `app.css` "Dot-matrix display applications" block for the current selectors. As of 2026-04-11 the applied set is:

- `.breadcrumb-bar` -- all breadcrumbs chain-wide (inherited by `.breadcrumb-link`, `.breadcrumb-sep`, `.breadcrumb-current`).
- `.btn-notification .notif-badge` -- header cart/notification counters.
- `.credits-badge` -- header print-credits chip.
- `.filter-chip .chip-count` -- dashboard filter chip counts.
- `.card-reward`, `.card-badges-right .card-reward` -- item card reward pill.
- `.card-title` -- item card L1 category label (**not** the item name subtitle).
- `.hero-title` -- item detail hero category label.
- `.flow-step-num` -- print flow step numbers.
- `.bf-bundle-price` -- credit bundle prices on `/credits`.
- `.bf-fulfillment-count` -- admin fulfillment status tab counts.
- `.bf-self-print-credits` -- self-print credits-remaining readout.
- Finder page header tagline (`.header-tagline` in `_Layout.cshtml`).

## How To Add New Uses

[Back to top](#table-of-contents)

1. Check the [Hard Rules](#hard-rules--never-use-for) list. If the element crosses any rule, stop.
2. Check the element's font-size. If anywhere on the page it renders below 16px (including responsive breakpoints), stop.
3. Check whether the string source is a fixed code literal or a finite enum. If it comes from user input or an external API, stop.
4. If all three checks pass, add the selector to the "Dot-matrix display applications" block in `app.css` rather than inlining the family via `.font-dotmatrix` on the element -- semantic selectors keep the application list auditable in one place.
5. For one-off adoption in a page where a selector doesn't make sense, use the `.font-dotmatrix` utility class on the specific element.

## Fallback Strategy

[Back to top](#table-of-contents)

`--font-dotmatrix` is currently declared as `'FoundlyDotMatrix', ui-monospace, monospace`. This means any glyph the custom face can't render drops to a system monospace -- which looks visibly different (different x-height, different stroke weight, different spacing).

**If** Carl chooses to apply the font to an element that carries user content despite the hard rule, the fallback should be changed to `'FoundlyDotMatrix', 'DM Sans', sans-serif` so the fragments land in the brand body face rather than a terminal font. The result is still multi-font per string, but it reads as "brand + accent" rather than "brand + error message".

This change has **not** been made yet. It remains a fallback Carl can opt into explicitly.

## Known Limitations

[Back to top](#table-of-contents)

- **Single weight only.** There is no bold variant. Any `font-weight: 700` declaration causes the browser to synthesise bold by thickening strokes algorithmically -- which on a round-dot grid usually just enlarges each dot. Acceptable on some backgrounds, fuzzy on others. An alternative is `-webkit-text-stroke: 0.5px currentColor` which adds a sub-pixel halo without the synth-bold blur.
- **No italic.** Synthesised italic on a pixel font is always wrong.
- **Low-DPI displays.** The dot grid relies on fractional pixel positioning; at 1x DPR on older monitors individual dots may drift onto half-pixels and blur. Retina and high-DPI mobile displays do not show this.
- **Non-integer zoom.** Browser zoom at 110%, 125%, 150% can shift dot positions between pixel boundaries and soften the rendering. Users who zoom the page should get the normal body face -- reach for media queries if this becomes a problem.
- **Print accessibility.** Pixel fonts do not reflow cleanly to printer DPI. Do not apply to any element that may be captured by a PDF export job or a `window.print()` call.
