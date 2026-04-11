namespace FoundIt.Shared.Helpers;

public static class CategoryIcons
{
    // Lucide/Feather-style monoline icons. 24x24 viewBox, navy stroke, 1.5 width,
    // no fill, round line joins and caps. Replaces the earlier hand-crafted 120x120
    // glyphs that felt inconsistent with the rest of the app's icon set (printer,
    // cart, notification, flow-step, etc). Using currentColor wherever possible so
    // hover / highlighter / dark-mode treatments can override via CSS.
    //
    // To add a new category:
    //   1. Pick an icon from lucide.dev or draft a compatible monoline 24x24 shape.
    //   2. Use stroke="#0d1f3c" explicitly (matches existing consumers — the card
    //      renderer does not set a parent color, so currentColor would inherit the
    //      default text colour which is not always navy).
    //   3. Keep the shape centered in the 24x24 box so it scales uniformly into
    //      any container size.
    public static readonly Dictionary<string, string> Icons = new(StringComparer.OrdinalIgnoreCase)
    {
        // Watch face — wrist strap stubs top and bottom, clock hands inside.
        // Primary shape: the circular watch face.
        ["Accessories"] = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="#0d1f3c" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><circle class="icon-fill" cx="12" cy="12" r="6"/><path d="M12 9v3l2 1"/><path d="M9 4V2h6v2"/><path d="M9 20v2h6v-2"/></svg>""",

        // Backpack — rounded body with top strap and front pocket.
        // Primary shape: the backpack silhouette.
        ["Bags"] = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="#0d1f3c" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path class="icon-fill" d="M4 20V10a4 4 0 014-4h8a4 4 0 014 4v10"/><path d="M8 21v-8a1 1 0 011-1h6a1 1 0 011 1v8"/><path d="M8 16h8"/><path d="M10 6V5a2 2 0 014 0v1"/><path d="M4 20h16v1a1 1 0 01-1 1H5a1 1 0 01-1-1v-1z"/></svg>""",

        // T-shirt — single path outline, fills as the garment.
        ["Clothing"] = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="#0d1f3c" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path class="icon-fill" d="M20.38 3.46L16 2a4 4 0 01-8 0L3.62 3.46a2 2 0 00-1.34 2.23l.58 3.47a1 1 0 00.99.84H6v10a2 2 0 002 2h8a2 2 0 002-2V10h2.15a1 1 0 00.99-.84l.58-3.47a2 2 0 00-1.34-2.23z"/></svg>""",

        // Water bottle — primary shape is the body (the second path),
        // not the cap rectangle which is small and decorative.
        ["Drinkware"] = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="#0d1f3c" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path d="M10 2h4v3h-4z"/><path class="icon-fill" d="M9 5h6v3a3 3 0 013 3v9a2 2 0 01-2 2H8a2 2 0 01-2-2v-9a3 3 0 013-3V5z"/><path d="M6 13h12"/></svg>""",

        // Smartphone — rectangle fills as the screen body.
        ["Electronics"] = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="#0d1f3c" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><rect class="icon-fill" x="5" y="2" width="14" height="20" rx="2" ry="2"/><line x1="12" y1="18" x2="12.01" y2="18"/></svg>""",

        // Takeaway / lunch container — primary shape is the box body.
        ["Lunchware"] = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="#0d1f3c" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path class="icon-fill" d="M3 7l1 13a2 2 0 002 2h12a2 2 0 002-2l1-13"/><path d="M2 7h20"/><path d="M9 4h6a2 2 0 012 2v1H7V6a2 2 0 012-2z"/><path d="M12 11v8"/></svg>""",

        // Music — double note. Fill both note heads (the circles).
        ["Musical Instruments"] = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="#0d1f3c" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><circle class="icon-fill" cx="6" cy="18" r="3"/><circle class="icon-fill" cx="18" cy="16" r="3"/><path d="M9 18V5l12-3v14"/></svg>""",

        // Briefcase — the rectangular body fills as the case interior.
        ["My Stuff"] = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="#0d1f3c" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><rect class="icon-fill" x="2" y="7" width="20" height="14" rx="2" ry="2"/><path d="M16 21V5a2 2 0 00-2-2h-4a2 2 0 00-2 2v16"/></svg>""",

        // Open book — filled cover first, spine separator drawn on top so
        // it remains visible when the fill is lime (otherwise the cover
        // floods the whole box and you lose the book silhouette).
        ["School Supplies"] = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="#0d1f3c" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path class="icon-fill" d="M6.5 2H20v20H6.5A2.5 2.5 0 014 19.5v-15A2.5 2.5 0 016.5 2z"/><path d="M4 19.5A2.5 2.5 0 016.5 17H20"/></svg>""",

        // Trophy — the last path is the cup body (closed rectangle with
        // rounded bottom). Handles, base line and stem stay hollow.
        ["Sports Equipment"] = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="#0d1f3c" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path d="M6 9H4.5a2.5 2.5 0 010-5H6"/><path d="M18 9h1.5a2.5 2.5 0 000-5H18"/><path d="M4 22h16"/><path d="M10 14.66V17c0 .55-.47.98-.97 1.21C7.85 18.75 7 20.24 7 22"/><path d="M14 14.66V17c0 .55.47.98.97 1.21C16.15 18.75 17 20.24 17 22"/><path class="icon-fill" d="M18 2H6v7a6 6 0 0012 0V2z"/></svg>""",

        // Alias of Sports Equipment so legacy "Sports" category keeps matching.
        ["Sports"] = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="#0d1f3c" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path d="M6 9H4.5a2.5 2.5 0 010-5H6"/><path d="M18 9h1.5a2.5 2.5 0 000-5H18"/><path d="M4 22h16"/><path d="M10 14.66V17c0 .55-.47.98-.97 1.21C7.85 18.75 7 20.24 7 22"/><path d="M14 14.66V17c0 .55.47.98.97 1.21C16.15 18.75 17 20.24 17 22"/><path class="icon-fill" d="M18 2H6v7a6 6 0 0012 0V2z"/></svg>""",
    };

    public static string GetAllIcon() => AllIcon;

    // 2x2 grid — "everything". All four squares fill lime.
    private const string AllIcon = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="#0d1f3c" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><rect class="icon-fill" x="3" y="3" width="7" height="7"/><rect class="icon-fill" x="14" y="3" width="7" height="7"/><rect class="icon-fill" x="14" y="14" width="7" height="7"/><rect class="icon-fill" x="3" y="14" width="7" height="7"/></svg>""";

    // Package box — fallback when a category has no mapped icon. The second
    // path is the cube silhouette; fill it so the fallback still reads lime.
    private const string DefaultIcon = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="#0d1f3c" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path d="M16.5 9.4l-9-5.19"/><path class="icon-fill" d="M21 16V8a2 2 0 00-1-1.73l-7-4a2 2 0 00-2 0l-7 4A2 2 0 003 8v8a2 2 0 001 1.73l7 4a2 2 0 002 0l7-4A2 2 0 0021 16z"/><polyline points="3.27 6.96 12 12.01 20.73 6.96"/><line x1="12" y1="22.08" x2="12" y2="12"/></svg>""";

    public static string GetIcon(string? categoryName)
    {
        if (string.IsNullOrEmpty(categoryName))
            return DefaultIcon;
        if (categoryName == "All")
            return AllIcon;
        return Icons.TryGetValue(categoryName, out var svg) ? svg : DefaultIcon;
    }
}
