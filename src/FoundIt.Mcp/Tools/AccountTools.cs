using System.ComponentModel;
using ModelContextProtocol.Server;

namespace FoundIt.Mcp.Tools;

[McpServerToolType]
public static class AccountTools
{
    // ── Account ──────────────────────────────────────────────────────

    [McpServerTool, Description(
        "Get the current FoundIt user account details including id, email, display name, " +
        "account status, remaining free credits, and creation date.")]
    public static async Task<string> get_account(IApiClient apiClient)
    {
        return await apiClient.GetStringAsync("v1/auth/me");
    }

    [McpServerTool, Description(
        "Update the current FoundIt user account. Currently supports changing the display name.")]
    public static async Task<string> update_account(
        IApiClient apiClient,
        [Description("New display name for the account")] string? displayName = null)
    {
        var body = new { displayName };
        var result = await apiClient.PatchAsync<object>("v1/auth/me", body);
        return System.Text.Json.JsonSerializer.Serialize(result);
    }

    // ── Family members ───────────────────────────────────────────────

    [McpServerTool, Description(
        "List all family members in the FoundIt account. Family members represent people " +
        "whose items you track (e.g. kids, partner, yourself). Includes item counts per member.")]
    public static async Task<string> list_family_members(IApiClient apiClient)
    {
        return await apiClient.GetStringAsync("v1/family-members");
    }

    [McpServerTool, Description(
        "Create a new family member. Family members represent people whose items you track " +
        "in FoundIt — for example a child, partner, or yourself.")]
    public static async Task<string> create_family_member(
        IApiClient apiClient,
        [Description("First name of the family member")] string name,
        [Description("Surname of the family member")] string? surname = null,
        [Description("Relationship to the account owner (e.g. 'child', 'partner', 'self')")] string? relationship = null)
    {
        var body = new { name, surname, relationship };
        var result = await apiClient.PostAsync<object>("v1/family-members", body);
        return System.Text.Json.JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description(
        "Update an existing family member's details such as name, surname, or relationship.")]
    public static async Task<string> update_family_member(
        IApiClient apiClient,
        [Description("ID of the family member to update")] string id,
        [Description("Updated first name")] string? name = null,
        [Description("Updated surname")] string? surname = null,
        [Description("Updated relationship (e.g. 'child', 'partner', 'self')")] string? relationship = null)
    {
        var body = new { name, surname, relationship };
        var result = await apiClient.PatchAsync<object>($"v1/family-members/{id}", body);
        return System.Text.Json.JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description(
        "Delete a family member from the FoundIt account. This does not delete their tracked items.")]
    public static async Task<string> delete_family_member(
        IApiClient apiClient,
        [Description("ID of the family member to delete")] string id)
    {
        await apiClient.DeleteAsync($"v1/family-members/{id}");
        return $"Family member {id} deleted successfully.";
    }

    // ── Categories ───────────────────────────────────────────────────

    [McpServerTool, Description(
        "List the current user's custom categories. Categories are used to organize tracked " +
        "items in FoundIt (e.g. 'School Uniforms', 'Sports Gear').")]
    public static async Task<string> list_categories(IApiClient apiClient)
    {
        return await apiClient.GetStringAsync("v1/categories");
    }

    [McpServerTool, Description(
        "List all system-defined categories. These are the built-in hierarchical categories " +
        "provided by FoundIt, organized with parent categories and their children. " +
        "Does not require authentication.")]
    public static async Task<string> list_system_categories(IApiClient apiClient)
    {
        return await apiClient.GetStringAsync("v1/system-categories");
    }

    [McpServerTool, Description(
        "Create a new custom category for organizing items in FoundIt.")]
    public static async Task<string> create_category(
        IApiClient apiClient,
        [Description("Name for the new category (max 50 characters)")] string name)
    {
        var body = new { name };
        var result = await apiClient.PostAsync<object>("v1/categories", body);
        return System.Text.Json.JsonSerializer.Serialize(result);
    }
}
