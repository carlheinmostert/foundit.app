namespace FoundIt.Shared.Helpers;

// Shared fallback logic for "what to call this item". Item.Name was
// deprecated 2026-04-11 — Description now carries the user-facing
// identity, and when empty we compute "{FirstName}'s {L1 category}"
// from the owner + category relationships.
public static class ItemDescriptionResolver
{
    public static string Resolve(
        string? description,
        string? firstName,
        string? parentCategory,
        string? leafCategory)
    {
        if (!string.IsNullOrWhiteSpace(description))
            return description!;

        var who = string.IsNullOrWhiteSpace(firstName) ? null : firstName!.Trim();
        var what = !string.IsNullOrWhiteSpace(parentCategory)
            ? parentCategory!
            : !string.IsNullOrWhiteSpace(leafCategory)
                ? leafCategory!
                : "item";

        return who is null ? what : $"{who}'s {what}";
    }

    // Public/finder variant: never leak the owner's first name even when
    // the private Description is blank. Used by the finder page and
    // notification payloads where privacy outweighs personalisation.
    public static string ResolvePublic(
        string? description,
        string? parentCategory,
        string? leafCategory)
    {
        if (!string.IsNullOrWhiteSpace(description))
            return description!;

        return !string.IsNullOrWhiteSpace(parentCategory)
            ? parentCategory!
            : !string.IsNullOrWhiteSpace(leafCategory)
                ? leafCategory!
                : "item";
    }
}
