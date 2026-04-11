namespace FoundIt.Shared.Helpers;

/// <summary>
/// Monoline avatar icons for family members. Same visual language as
/// <see cref="CategoryIcons"/>: 24x24 viewBox, navy stroke, 1.5 width,
/// primary shape marked with <c>class="icon-fill"</c> so the consuming
/// CSS can paint a lime interior without the icon picker caring.
///
/// Keys are opaque strings stored on <c>FamilyMember.IconKey</c>. Adding a
/// new avatar means adding a new entry here — the picker UI enumerates the
/// dictionary so it picks up additions automatically.
/// </summary>
public static class FamilyMemberIcons
{
    public static readonly Dictionary<string, (string Label, string Svg)> Icons = new(StringComparer.OrdinalIgnoreCase)
    {
        ["girl"] = ("Girl", """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="#0d1f3c" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><circle class="icon-fill" cx="12" cy="8" r="4"/><path d="M8 8c0-2 1-4 4-4s4 2 4 4"/><path d="M6 8c0-3 2-6 6-6s6 3 6 6"/><path d="M6 20v-1a6 6 0 0112 0v1"/><path d="M6 8v4"/><path d="M18 8v4"/></svg>"""),
        ["boy"] = ("Boy", """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="#0d1f3c" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><circle class="icon-fill" cx="12" cy="9" r="4"/><path d="M7 6l5-3 5 3"/><path d="M6 20v-1a6 6 0 0112 0v1"/></svg>"""),
        ["woman"] = ("Woman", """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="#0d1f3c" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><circle class="icon-fill" cx="12" cy="7" r="4"/><path d="M7 7c-1 2-1 4 0 6"/><path d="M17 7c1 2 1 4 0 6"/><path d="M6 21l2-7a4 4 0 014-3 4 4 0 014 3l2 7"/></svg>"""),
        ["man"] = ("Man", """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="#0d1f3c" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><circle class="icon-fill" cx="12" cy="7" r="4"/><path d="M4 21v-2a7 7 0 0116 0v2"/><path d="M9 11l-2 3"/><path d="M15 11l2 3"/></svg>"""),
        ["grandma"] = ("Grandma", """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="#0d1f3c" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><circle class="icon-fill" cx="12" cy="8" r="4"/><path d="M6 8c2-4 10-4 12 0"/><path d="M10 10h4"/><circle cx="10" cy="8" r="0.5" fill="#0d1f3c"/><circle cx="14" cy="8" r="0.5" fill="#0d1f3c"/><path d="M6 21l1-5a5 5 0 0110 0l1 5"/></svg>"""),
        ["grandpa"] = ("Grandpa", """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="#0d1f3c" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><circle class="icon-fill" cx="12" cy="8" r="4"/><path d="M8 10c1 1 3 2 4 2s3-1 4-2"/><circle cx="10" cy="8" r="0.5" fill="#0d1f3c"/><circle cx="14" cy="8" r="0.5" fill="#0d1f3c"/><path d="M6 4h12"/><path d="M5 21v-2a7 7 0 0114 0v2"/></svg>"""),
        ["baby"] = ("Baby", """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="#0d1f3c" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><circle class="icon-fill" cx="12" cy="10" r="6"/><path d="M9 11h.01"/><path d="M15 11h.01"/><path d="M10 14a2 2 0 004 0"/><path d="M6 21v-1a4 4 0 014-4h4a4 4 0 014 4v1"/></svg>"""),
        ["toddler"] = ("Toddler", """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="#0d1f3c" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><circle class="icon-fill" cx="12" cy="9" r="4.5"/><path d="M9 9h.01"/><path d="M15 9h.01"/><path d="M10 12c.5.5 1 1 2 1s1.5-.5 2-1"/><path d="M6 21v-1a5 5 0 0112 0v1"/></svg>"""),
        ["pet"] = ("Pet", """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="#0d1f3c" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path class="icon-fill" d="M12 11c-3 0-5 2-5 5v3h10v-3c0-3-2-5-5-5z"/><ellipse cx="7" cy="7" rx="1.5" ry="2.5"/><ellipse cx="17" cy="7" rx="1.5" ry="2.5"/><ellipse cx="4" cy="12" rx="1.5" ry="2"/><ellipse cx="20" cy="12" rx="1.5" ry="2"/></svg>"""),
        ["generic"] = ("Generic", """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="#0d1f3c" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><circle class="icon-fill" cx="12" cy="8" r="4"/><path d="M4 21v-1a7 7 0 0116 0v1"/></svg>"""),
    };

    /// <summary>Returns the SVG markup for a key, falling back to generic.</summary>
    public static string GetIcon(string? key)
    {
        if (string.IsNullOrWhiteSpace(key)) return Icons["generic"].Svg;
        return Icons.TryGetValue(key, out var entry) ? entry.Svg : Icons["generic"].Svg;
    }

    /// <summary>Returns the label for a key, for use in pickers and tooltips.</summary>
    public static string GetLabel(string? key)
    {
        if (string.IsNullOrWhiteSpace(key)) return Icons["generic"].Label;
        return Icons.TryGetValue(key, out var entry) ? entry.Label : Icons["generic"].Label;
    }
}
