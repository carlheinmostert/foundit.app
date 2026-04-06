namespace FoundIt.Shared.Helpers;

public static class BrandColours
{
    public static readonly Dictionary<string, string> Palette = new()
    {
        ["navy"] = "#0d1f3c",
        ["lime"] = "#7fff4f",
        ["cream"] = "#f5f0e8",
        ["white"] = "#ffffff",
        ["grey"] = "#8a8f9a",
        ["red"] = "#ff5555",
        ["rewardGold"] = "#FFC700"
    };

    public static string Resolve(string name)
    {
        if (string.IsNullOrEmpty(name)) return "#000000";
        if (name.StartsWith('#') || name.StartsWith("rgb")) return name;
        return Palette.TryGetValue(name, out var hex) ? hex : name;
    }
}
