namespace FoundIt.Shared.Helpers;

public static class CategoryIcons
{
    public static readonly Dictionary<string, string> Icons = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Clothing"] = """<svg viewBox="0 0 24 24"><path d="M6 2l-4 6 3 1.5V22h14V9.5L22 8l-4-6h-4a2 2 0 01-4 0H6z"/></svg>""",
        ["Bags"] = """<svg viewBox="0 0 24 24"><path d="M6 6h12v14a2 2 0 01-2 2H8a2 2 0 01-2-2V6z"/><path d="M9 6V4a3 3 0 016 0v2"/></svg>""",
        ["Electronics"] = """<svg viewBox="0 0 24 24"><rect x="2" y="3" width="20" height="14" rx="2"/><line x1="8" y1="21" x2="16" y2="21"/><line x1="12" y1="17" x2="12" y2="21"/></svg>""",
        ["School Supplies"] = """<svg viewBox="0 0 24 24"><path d="M17 3a2.83 2.83 0 114 4L7.5 20.5 2 22l1.5-5.5L17 3z"/></svg>""",
        ["Sports"] = """<svg viewBox="0 0 24 24"><circle cx="14" cy="8" r="6"/><line x1="9.5" y1="13.5" x2="3" y2="20"/><line x1="14" y1="5" x2="14" y2="11"/><line x1="11" y1="8" x2="17" y2="8"/></svg>""",
        ["Sports Equipment"] = """<svg viewBox="0 0 24 24"><circle cx="14" cy="8" r="6"/><line x1="9.5" y1="13.5" x2="3" y2="20"/><line x1="14" y1="5" x2="14" y2="11"/><line x1="11" y1="8" x2="17" y2="8"/></svg>""",
        ["Drinkware"] = """<svg viewBox="0 0 24 24"><path d="M17 8h1a4 4 0 010 8h-1"/><path d="M5 8h12v9a4 4 0 01-4 4H9a4 4 0 01-4-4V8z"/><line x1="6" y1="2" x2="6" y2="5"/><line x1="10" y1="2" x2="10" y2="5"/><line x1="14" y1="2" x2="14" y2="5"/></svg>""",
        ["Lunchware"] = """<svg viewBox="0 0 24 24"><rect x="3" y="6" width="18" height="12" rx="2"/><path d="M3 10h18"/><line x1="8" y1="6" x2="8" y2="3"/><line x1="16" y1="6" x2="16" y2="3"/></svg>""",
        ["Accessories"] = """<svg viewBox="0 0 24 24"><circle cx="12" cy="12" r="10"/><circle cx="12" cy="12" r="6"/><line x1="12" y1="6" x2="12" y2="2"/><line x1="12" y1="12" x2="15" y2="9"/><line x1="12" y1="12" x2="12" y2="8"/></svg>""",
        ["Musical Instruments"] = """<svg viewBox="0 0 24 24"><path d="M9 18V5l12-2v13"/><circle cx="6" cy="18" r="3"/><circle cx="18" cy="16" r="3"/></svg>""",
        ["My Stuff"] = """<svg viewBox="0 0 24 24"><path d="M21 16V8a2 2 0 00-1-1.73l-7-4a2 2 0 00-2 0l-7 4A2 2 0 003 8v8a2 2 0 001 1.73l7 4a2 2 0 002 0l7-4A2 2 0 0021 16z"/><polyline points="3.27 6.96 12 12.01 20.73 6.96"/><line x1="12" y1="22.08" x2="12" y2="12"/></svg>""",
    };

    private const string DefaultIcon = """<svg viewBox="0 0 24 24"><circle cx="12" cy="12" r="10"/><line x1="12" y1="8" x2="12" y2="16"/><line x1="8" y1="12" x2="16" y2="12"/></svg>""";

    public static readonly string AllIcon = """<svg viewBox="0 0 24 24"><rect x="3" y="3" width="7" height="7" rx="1"/><rect x="14" y="3" width="7" height="7" rx="1"/><rect x="3" y="14" width="7" height="7" rx="1"/><rect x="14" y="14" width="7" height="7" rx="1"/></svg>""";

    public static string GetIcon(string? categoryName)
    {
        if (string.IsNullOrEmpty(categoryName))
            return DefaultIcon;

        return Icons.TryGetValue(categoryName, out var svg)
            ? svg
            : DefaultIcon;
    }

    public static string GetAllIcon() => AllIcon;

    /// <summary>
    /// Returns HTML for a category icon rendered at hero size with an optional navy background.
    /// </summary>
    public static string GetIconHtml(string? categoryName, int sizePx, bool withBackground = false)
    {
        var svg = GetIcon(categoryName);

        if (!withBackground)
            return svg;

        var radius = (int)(sizePx * 0.2);
        return $"""<div class="category-icon-hero" style="width:{sizePx}px;height:{sizePx}px;border-radius:{radius}px;">{svg}</div>""";
    }
}
