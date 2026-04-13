namespace FoundIt.Shared.Helpers;

public static class FinderUrls
{
    public const string TagPathPrefix = "/t/";

    public static string TagUrl(string finderBaseUrl, string opaqueId)
        => $"{finderBaseUrl.TrimEnd('/')}/t/{opaqueId}";
}
