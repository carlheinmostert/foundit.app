using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;

namespace FoundIt.Finder.Pages;

[EnableRateLimiting("finder-page")]
public class ThanksModel : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string OpaqueId { get; set; } = string.Empty;

    public string? LocationText { get; set; }
    public string? FinderName { get; set; }

    public IActionResult OnGet(string opaqueId)
    {
        OpaqueId = opaqueId;
        LocationText = TempData["LocationText"] as string;
        FinderName = TempData["FinderName"] as string;

        // If someone navigates directly without submitting, still show a generic thanks
        return Page();
    }
}
