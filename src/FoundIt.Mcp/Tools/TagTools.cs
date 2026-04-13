using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Server;

namespace FoundIt.Mcp.Tools;

[McpServerToolType]
public static class TagTools
{
    [McpServerTool(Name = "list_tags")]
    [Description(
        "List all QR tags belonging to the authenticated user. " +
        "Tags are physical QR codes that can be attached to personal items (keys, luggage, devices, etc.). " +
        "When scanned by a finder, the tag links to the item's lost-and-found profile so the owner can be contacted. " +
        "Returns a JSON array of tag objects.")]
    public static async Task<string> ListTags(IApiClient apiClient)
    {
        return await apiClient.GetStringAsync("v1/tags");
    }

    [McpServerTool(Name = "get_tag")]
    [Description(
        "Get a single QR tag by its unique identifier. " +
        "Returns full tag details including its linked item, activation status, and scan history metadata. " +
        "Use list_tags first if you need to find a tag's ID.")]
    public static async Task<string> GetTag(
        IApiClient apiClient,
        [Description("The unique identifier of the tag (GUID format, e.g. '3fa85f64-5717-4562-b3fc-2c963f66afa6').")] string id)
    {
        return await apiClient.GetStringAsync($"v1/tags/{id}");
    }

    [McpServerTool(Name = "create_tag")]
    [Description(
        "Create a new QR tag and link it to an existing item. " +
        "This registers a new physical QR tag in the system and associates it with the specified item. " +
        "Once created, the tag's QR code can be printed and attached to the physical item for lost-and-found recovery. " +
        "The item must already exist — use create_item first if needed.")]
    public static async Task<string> CreateTag(
        IApiClient apiClient,
        [Description("The unique identifier of the item to attach the tag to (GUID format). The item must already exist.")] string itemId)
    {
        var result = await apiClient.PostAsync<JsonElement>("v1/tags", new { itemId });
        return result.ToString();
    }

    [McpServerTool(Name = "transfer_tag")]
    [Description(
        "Transfer ownership of a QR tag to another user by email address. " +
        "This is useful when giving a tagged item to someone else — the new owner receives the tag " +
        "and its linked item so they can manage their own lost-and-found settings. " +
        "The recipient must have a FoundIt account associated with the given email.")]
    public static async Task<string> TransferTag(
        IApiClient apiClient,
        [Description("The unique identifier of the tag to transfer (GUID format).")] string id,
        [Description("The email address of the user to transfer the tag to. They must have an existing FoundIt account.")] string email)
    {
        var result = await apiClient.PostAsync<JsonElement>($"v1/tags/{id}/transfer", new { email });
        return result.ToString();
    }
}
