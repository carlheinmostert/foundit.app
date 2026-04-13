using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Server;

namespace FoundIt.Mcp.Tools;

[McpServerToolType]
public static class NotificationTools
{
    private static readonly JsonSerializerOptions IndentedJson = new() { WriteIndented = true };

    [McpServerTool, Description(
        "List notifications for the current FoundIt user. Notifications include alerts for scan events, " +
        "lost/found status changes, and other account activity.")]
    public static async Task<string> list_notifications(
        IApiClient apiClient,
        [Description("Maximum number of notifications to return (default 50)")] int? limit = null)
    {
        var path = "v1/notifications";
        if (limit is not null)
            path += $"?limit={limit}";

        var json = await apiClient.GetStringAsync(path);
        var parsed = JsonSerializer.Deserialize<JsonElement>(json);
        return JsonSerializer.Serialize(parsed, IndentedJson);
    }

    [McpServerTool, Description(
        "Get the number of unread notifications for the current FoundIt user.")]
    public static async Task<string> get_unread_count(
        IApiClient apiClient)
    {
        var json = await apiClient.GetStringAsync("v1/notifications/unread-count");
        var parsed = JsonSerializer.Deserialize<JsonElement>(json);
        return JsonSerializer.Serialize(parsed, IndentedJson);
    }

    [McpServerTool, Description(
        "Mark a specific notification as read.")]
    public static async Task<string> mark_notification_read(
        IApiClient apiClient,
        [Description("The notification ID to mark as read (GUID)")] string id)
    {
        await apiClient.PostAsync($"v1/notifications/{Uri.EscapeDataString(id)}/read");
        return $"Notification {id} has been marked as read.";
    }

    [McpServerTool, Description(
        "Mark all notifications as read for the current FoundIt user.")]
    public static async Task<string> mark_all_notifications_read(
        IApiClient apiClient)
    {
        await apiClient.PostAsync("v1/notifications/read-all");
        return "All notifications have been marked as read.";
    }

    [McpServerTool, Description(
        "List scan events for a specific FoundIt item. Scan events are triggered when someone scans " +
        "a QR tag attached to an item, capturing details such as the scanner's location, contact info, " +
        "and any message they left. Useful for tracking finder interactions with lost items.")]
    public static async Task<string> list_item_scan_events(
        IApiClient apiClient,
        [Description("The item ID to list scan events for (GUID)")] string itemId)
    {
        var json = await apiClient.GetStringAsync(
            $"v1/items/{Uri.EscapeDataString(itemId)}/scan-events");
        var parsed = JsonSerializer.Deserialize<JsonElement>(json);
        return JsonSerializer.Serialize(parsed, IndentedJson);
    }

    [McpServerTool, Description(
        "List scan events for a specific FoundIt tag. Returns scan events recorded when someone " +
        "scans this particular QR tag, including location, finder details, and messages.")]
    public static async Task<string> list_tag_scan_events(
        IApiClient apiClient,
        [Description("The tag ID to list scan events for (GUID)")] string tagId)
    {
        var json = await apiClient.GetStringAsync(
            $"v1/tags/{Uri.EscapeDataString(tagId)}/scan-events");
        var parsed = JsonSerializer.Deserialize<JsonElement>(json);
        return JsonSerializer.Serialize(parsed, IndentedJson);
    }
}
