using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Server;

namespace FoundIt.Mcp.Tools;

[McpServerToolType]
public static class ItemTools
{
    private static readonly JsonSerializerOptions IndentedJson = new() { WriteIndented = true };

    [McpServerTool, Description(
        "List items tracked in FoundIt. Optionally filter by status (Active, Lost, Found, Archived), " +
        "family member ID, category ID, or limit the number of results.")]
    public static async Task<string> list_items(
        IApiClient apiClient,
        [Description("Filter by item status: Active, Lost, Found, or Archived")] string? status = null,
        [Description("Filter by family member ID (GUID)")] string? familyMemberId = null,
        [Description("Filter by category ID (GUID)")] string? categoryId = null,
        [Description("Maximum number of items to return")] int? limit = null)
    {
        var queryParams = new List<string>();

        if (status is not null)
            queryParams.Add($"status={Uri.EscapeDataString(status)}");
        if (familyMemberId is not null)
            queryParams.Add($"familyMemberId={Uri.EscapeDataString(familyMemberId)}");
        if (categoryId is not null)
            queryParams.Add($"categoryId={Uri.EscapeDataString(categoryId)}");
        if (limit is not null)
            queryParams.Add($"limit={limit}");

        var path = "v1/items";
        if (queryParams.Count > 0)
            path += "?" + string.Join("&", queryParams);

        var json = await apiClient.GetStringAsync(path);
        // Re-serialize for consistent indented output
        var parsed = JsonSerializer.Deserialize<JsonElement>(json);
        return JsonSerializer.Serialize(parsed, IndentedJson);
    }

    [McpServerTool, Description(
        "Get full details for a single FoundIt item by its ID.")]
    public static async Task<string> get_item(
        IApiClient apiClient,
        [Description("The item ID (GUID)")] string id)
    {
        var json = await apiClient.GetStringAsync($"v1/items/{Uri.EscapeDataString(id)}");
        var parsed = JsonSerializer.Deserialize<JsonElement>(json);
        return JsonSerializer.Serialize(parsed, IndentedJson);
    }

    [McpServerTool, Description(
        "Create a new item in FoundIt. Provide at minimum a name; " +
        "optionally set a description, family member, and category.")]
    public static async Task<string> create_item(
        IApiClient apiClient,
        [Description("Name of the item")] string name,
        [Description("Optional description of the item")] string? description = null,
        [Description("Optional family member ID to assign the item to (GUID)")] string? familyMemberId = null,
        [Description("Optional category ID for the item (GUID)")] string? categoryId = null)
    {
        var body = new Dictionary<string, object?> { ["name"] = name };

        if (description is not null)
            body["description"] = description;
        if (familyMemberId is not null)
            body["familyMemberId"] = familyMemberId;
        if (categoryId is not null)
            body["categoryId"] = categoryId;

        var result = await apiClient.PostAsync<JsonElement>("v1/items", body);
        return JsonSerializer.Serialize(result, IndentedJson);
    }

    [McpServerTool, Description(
        "Update an existing FoundIt item. Provide the item ID and any fields to change " +
        "(name, description, family member, or category).")]
    public static async Task<string> update_item(
        IApiClient apiClient,
        [Description("The item ID to update (GUID)")] string id,
        [Description("New name for the item")] string? name = null,
        [Description("New description for the item")] string? description = null,
        [Description("New family member ID to assign the item to (GUID)")] string? familyMemberId = null,
        [Description("New category ID for the item (GUID)")] string? categoryId = null)
    {
        var body = new Dictionary<string, object?>();

        if (name is not null)
            body["name"] = name;
        if (description is not null)
            body["description"] = description;
        if (familyMemberId is not null)
            body["familyMemberId"] = familyMemberId;
        if (categoryId is not null)
            body["categoryId"] = categoryId;

        var result = await apiClient.PatchAsync<JsonElement>(
            $"v1/items/{Uri.EscapeDataString(id)}", body);
        return JsonSerializer.Serialize(result, IndentedJson);
    }

    [McpServerTool, Description(
        "Delete an item from FoundIt permanently. This cannot be undone.")]
    public static async Task<string> delete_item(
        IApiClient apiClient,
        [Description("The item ID to delete (GUID)")] string id)
    {
        await apiClient.DeleteAsync($"v1/items/{Uri.EscapeDataString(id)}");
        return $"Item {id} has been deleted successfully.";
    }

    [McpServerTool, Description(
        "Mark a FoundIt item as lost. Optionally attach a message and reward details " +
        "that will be shown on the item's public lost page.")]
    public static async Task<string> mark_item_lost(
        IApiClient apiClient,
        [Description("The item ID to mark as lost (GUID)")] string id,
        [Description("Optional message to display on the lost item page")] string? lostMessage = null,
        [Description("Optional reward amount for returning the item")] decimal? rewardAmount = null,
        [Description("Optional currency code for the reward (e.g. USD, EUR)")] string? rewardCurrency = null)
    {
        var body = new Dictionary<string, object?>();

        if (lostMessage is not null)
            body["lostMessage"] = lostMessage;
        if (rewardAmount is not null)
            body["rewardAmount"] = rewardAmount;
        if (rewardCurrency is not null)
            body["rewardCurrency"] = rewardCurrency;

        var result = await apiClient.PostAsync<JsonElement>(
            $"v1/items/{Uri.EscapeDataString(id)}/lost", body);
        return JsonSerializer.Serialize(result, IndentedJson);
    }

    [McpServerTool, Description(
        "Mark a FoundIt item as found, indicating it has been recovered.")]
    public static async Task<string> mark_item_found(
        IApiClient apiClient,
        [Description("The item ID to mark as found (GUID)")] string id)
    {
        var result = await apiClient.PostAsync<JsonElement>(
            $"v1/items/{Uri.EscapeDataString(id)}/found");
        return JsonSerializer.Serialize(result, IndentedJson);
    }
}
