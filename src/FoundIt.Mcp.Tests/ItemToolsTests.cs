using System.Text.Json;
using FluentAssertions;
using FoundIt.Mcp;
using FoundIt.Mcp.Tools;
using NSubstitute;

namespace FoundIt.Mcp.Tests;

public class ItemToolsTests
{
    private readonly IApiClient _apiClient = Substitute.For<IApiClient>();

    private static readonly JsonSerializerOptions IndentedJson = new() { WriteIndented = true };

    // ── list_items ─────────────────────────────────────────────────

    [Fact]
    public async Task list_items_no_filters_calls_v1_items()
    {
        var json = """[{"id":"1","name":"Keys"}]""";
        _apiClient.GetStringAsync("v1/items").Returns(json);

        var result = await ItemTools.list_items(_apiClient);

        await _apiClient.Received(1).GetStringAsync("v1/items");
        result.Should().Contain("Keys");
    }

    [Fact]
    public async Task list_items_with_status_filter_includes_status_in_query()
    {
        var json = """[{"id":"1","name":"Keys","status":"Lost"}]""";
        _apiClient.GetStringAsync("v1/items?status=Lost").Returns(json);

        var result = await ItemTools.list_items(_apiClient, status: "Lost");

        await _apiClient.Received(1).GetStringAsync("v1/items?status=Lost");
        result.Should().Contain("Lost");
    }

    [Fact]
    public async Task list_items_with_multiple_filters_includes_all_in_query()
    {
        var familyMemberId = "aaa-bbb";
        var categoryId = "ccc-ddd";
        var expectedPath = $"v1/items?status=Active&familyMemberId={familyMemberId}&categoryId={categoryId}&limit=10";
        var json = """[{"id":"1","name":"Wallet"}]""";
        _apiClient.GetStringAsync(expectedPath).Returns(json);

        var result = await ItemTools.list_items(
            _apiClient, status: "Active", familyMemberId: familyMemberId,
            categoryId: categoryId, limit: 10);

        await _apiClient.Received(1).GetStringAsync(expectedPath);
        result.Should().Contain("Wallet");
    }

    // ── get_item ───────────────────────────────────────────────────

    [Fact]
    public async Task get_item_calls_correct_path()
    {
        var id = "item-123";
        var json = """{"id":"item-123","name":"Backpack"}""";
        _apiClient.GetStringAsync($"v1/items/{id}").Returns(json);

        var result = await ItemTools.get_item(_apiClient, id);

        await _apiClient.Received(1).GetStringAsync($"v1/items/{id}");
        result.Should().Contain("Backpack");
        result.Should().Contain("item-123");
    }

    // ── create_item ────────────────────────────────────────────────

    [Fact]
    public async Task create_item_with_name_only_posts_name_in_body()
    {
        var responseElement = JsonSerializer.Deserialize<JsonElement>(
            """{"id":"new-1","name":"Phone"}""");
        _apiClient.PostAsync<JsonElement>("v1/items", Arg.Any<object?>())
            .Returns(responseElement);

        var result = await ItemTools.create_item(_apiClient, "Phone");

        await _apiClient.Received(1).PostAsync<JsonElement>(
            "v1/items",
            Arg.Is<Dictionary<string, object?>>(d =>
                d.ContainsKey("name") &&
                (string)d["name"]! == "Phone" &&
                d.Count == 1));
        result.Should().Contain("Phone");
    }

    [Fact]
    public async Task create_item_with_all_fields_posts_complete_body()
    {
        var responseElement = JsonSerializer.Deserialize<JsonElement>(
            """{"id":"new-2","name":"Laptop","description":"Work laptop","familyMemberId":"fm-1","categoryId":"cat-1"}""");
        _apiClient.PostAsync<JsonElement>("v1/items", Arg.Any<object?>())
            .Returns(responseElement);

        var result = await ItemTools.create_item(
            _apiClient, "Laptop",
            description: "Work laptop",
            familyMemberId: "fm-1",
            categoryId: "cat-1");

        await _apiClient.Received(1).PostAsync<JsonElement>(
            "v1/items",
            Arg.Is<Dictionary<string, object?>>(d =>
                (string)d["name"]! == "Laptop" &&
                (string)d["description"]! == "Work laptop" &&
                (string)d["familyMemberId"]! == "fm-1" &&
                (string)d["categoryId"]! == "cat-1" &&
                d.Count == 4));
        result.Should().Contain("Laptop");
        result.Should().Contain("Work laptop");
    }

    // ── update_item ────────────────────────────────────────────────

    [Fact]
    public async Task update_item_patches_correct_path_with_body()
    {
        var id = "item-456";
        var responseElement = JsonSerializer.Deserialize<JsonElement>(
            """{"id":"item-456","name":"Updated Wallet"}""");
        _apiClient.PatchAsync<JsonElement>($"v1/items/{id}", Arg.Any<object>())
            .Returns(responseElement);

        var result = await ItemTools.update_item(_apiClient, id, name: "Updated Wallet");

        await _apiClient.Received(1).PatchAsync<JsonElement>(
            $"v1/items/{id}",
            Arg.Is<Dictionary<string, object?>>(d =>
                (string)d["name"]! == "Updated Wallet" &&
                d.Count == 1));
        result.Should().Contain("Updated Wallet");
    }

    // ── delete_item ────────────────────────────────────────────────

    [Fact]
    public async Task delete_item_deletes_correct_path_and_returns_confirmation()
    {
        var id = "item-789";

        var result = await ItemTools.delete_item(_apiClient, id);

        await _apiClient.Received(1).DeleteAsync($"v1/items/{id}");
        result.Should().Contain(id);
        result.Should().Contain("deleted successfully");
    }

    // ── mark_item_lost ─────────────────────────────────────────────

    [Fact]
    public async Task mark_item_lost_with_reward_posts_body_with_reward_fields()
    {
        var id = "item-lost-1";
        var responseElement = JsonSerializer.Deserialize<JsonElement>(
            """{"id":"item-lost-1","status":"Lost","rewardAmount":50.00}""");
        _apiClient.PostAsync<JsonElement>($"v1/items/{id}/lost", Arg.Any<object?>())
            .Returns(responseElement);

        var result = await ItemTools.mark_item_lost(
            _apiClient, id,
            lostMessage: "Please return my keys!",
            rewardAmount: 50.00m,
            rewardCurrency: "USD");

        await _apiClient.Received(1).PostAsync<JsonElement>(
            $"v1/items/{id}/lost",
            Arg.Is<Dictionary<string, object?>>(d =>
                (string)d["lostMessage"]! == "Please return my keys!" &&
                (decimal)d["rewardAmount"]! == 50.00m &&
                (string)d["rewardCurrency"]! == "USD" &&
                d.Count == 3));
        result.Should().Contain("Lost");
    }

    [Fact]
    public async Task mark_item_lost_without_optional_fields_posts_empty_body()
    {
        var id = "item-lost-2";
        var responseElement = JsonSerializer.Deserialize<JsonElement>(
            """{"id":"item-lost-2","status":"Lost"}""");
        _apiClient.PostAsync<JsonElement>($"v1/items/{id}/lost", Arg.Any<object?>())
            .Returns(responseElement);

        var result = await ItemTools.mark_item_lost(_apiClient, id);

        await _apiClient.Received(1).PostAsync<JsonElement>(
            $"v1/items/{id}/lost",
            Arg.Is<Dictionary<string, object?>>(d => d.Count == 0));
        result.Should().Contain("Lost");
    }

    // ── mark_item_found ────────────────────────────────────────────

    [Fact]
    public async Task mark_item_found_posts_to_correct_path()
    {
        var id = "item-found-1";
        var responseElement = JsonSerializer.Deserialize<JsonElement>(
            """{"id":"item-found-1","status":"Found"}""");
        _apiClient.PostAsync<JsonElement>($"v1/items/{id}/found", Arg.Any<object?>())
            .Returns(responseElement);

        var result = await ItemTools.mark_item_found(_apiClient, id);

        await _apiClient.Received(1).PostAsync<JsonElement>(
            $"v1/items/{id}/found", Arg.Any<object?>());
        result.Should().Contain("Found");
        result.Should().Contain("item-found-1");
    }

    // ── return value formatting ────────────────────────────────────

    [Fact]
    public async Task list_items_returns_indented_json()
    {
        var json = """[{"id":"1","name":"Keys"}]""";
        _apiClient.GetStringAsync("v1/items").Returns(json);

        var result = await ItemTools.list_items(_apiClient);

        // The method re-serializes with WriteIndented = true
        result.Should().Contain("\n");
        result.Should().Contain("  ");
    }

    [Fact]
    public async Task get_item_returns_indented_json()
    {
        var json = """{"id":"x","name":"Hat"}""";
        _apiClient.GetStringAsync("v1/items/x").Returns(json);

        var result = await ItemTools.get_item(_apiClient, "x");

        result.Should().Contain("\n");
        result.Should().Contain("Hat");
    }
}
