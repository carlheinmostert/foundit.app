using FluentAssertions;
using FoundIt.Mcp;
using FoundIt.Mcp.Tools;
using NSubstitute;

namespace FoundIt.Mcp.Tests;

public class NotificationToolsTests
{
    private readonly IApiClient _apiClient = Substitute.For<IApiClient>();

    // ── list_notifications ────────────────────────────────────────

    [Fact]
    public async Task list_notifications_without_limit_calls_v1_notifications()
    {
        var json = """[{"id":"abc","message":"Tag scanned"}]""";
        _apiClient.GetStringAsync("v1/notifications").Returns(json);

        var result = await NotificationTools.list_notifications(_apiClient);

        await _apiClient.Received(1).GetStringAsync("v1/notifications");
        result.Should().Contain("abc");
        result.Should().Contain("Tag scanned");
    }

    [Fact]
    public async Task list_notifications_with_limit_includes_limit_in_query()
    {
        var json = """[{"id":"def","message":"Item found"}]""";
        _apiClient.GetStringAsync("v1/notifications?limit=10").Returns(json);

        var result = await NotificationTools.list_notifications(_apiClient, limit: 10);

        await _apiClient.Received(1).GetStringAsync("v1/notifications?limit=10");
        result.Should().Contain("def");
        result.Should().Contain("Item found");
    }

    [Fact]
    public async Task list_notifications_returns_indented_json()
    {
        var json = """[{"id":"abc","message":"Tag scanned"}]""";
        _apiClient.GetStringAsync("v1/notifications").Returns(json);

        var result = await NotificationTools.list_notifications(_apiClient);

        result.Should().Contain("\n");
        result.Should().Contain("  ");
    }

    // ── get_unread_count ──────────────────────────────────────────

    [Fact]
    public async Task get_unread_count_calls_correct_path_and_returns_json()
    {
        var json = """{"count":5}""";
        _apiClient.GetStringAsync("v1/notifications/unread-count").Returns(json);

        var result = await NotificationTools.get_unread_count(_apiClient);

        await _apiClient.Received(1).GetStringAsync("v1/notifications/unread-count");
        result.Should().Contain("5");
    }

    [Fact]
    public async Task get_unread_count_returns_indented_json()
    {
        var json = """{"count":5}""";
        _apiClient.GetStringAsync("v1/notifications/unread-count").Returns(json);

        var result = await NotificationTools.get_unread_count(_apiClient);

        result.Should().Contain("\n");
        result.Should().Contain("  ");
    }

    // ── mark_notification_read ────────────────────────────────────

    [Fact]
    public async Task mark_notification_read_posts_to_correct_path_and_returns_confirmation()
    {
        var id = "notif-001";
        _apiClient.PostAsync($"v1/notifications/{id}/read", Arg.Any<object?>())
            .Returns(Task.CompletedTask);

        var result = await NotificationTools.mark_notification_read(_apiClient, id);

        await _apiClient.Received(1).PostAsync($"v1/notifications/{id}/read", Arg.Any<object?>());
        result.Should().Contain(id);
        result.Should().Contain("marked as read");
    }

    // ── mark_all_notifications_read ───────────────────────────────

    [Fact]
    public async Task mark_all_notifications_read_posts_to_correct_path_and_returns_confirmation()
    {
        _apiClient.PostAsync("v1/notifications/read-all", Arg.Any<object?>())
            .Returns(Task.CompletedTask);

        var result = await NotificationTools.mark_all_notifications_read(_apiClient);

        await _apiClient.Received(1).PostAsync("v1/notifications/read-all", Arg.Any<object?>());
        result.Should().Contain("marked as read");
    }

    // ── list_item_scan_events ─────────────────────────────────────

    [Fact]
    public async Task list_item_scan_events_calls_correct_path_and_returns_json()
    {
        var itemId = "item-42";
        var json = """[{"id":"evt-1","location":"Auckland"}]""";
        _apiClient.GetStringAsync($"v1/items/{itemId}/scan-events").Returns(json);

        var result = await NotificationTools.list_item_scan_events(_apiClient, itemId);

        await _apiClient.Received(1).GetStringAsync($"v1/items/{itemId}/scan-events");
        result.Should().Contain("evt-1");
        result.Should().Contain("Auckland");
    }

    [Fact]
    public async Task list_item_scan_events_returns_indented_json()
    {
        var itemId = "item-42";
        var json = """[{"id":"evt-1","location":"Auckland"}]""";
        _apiClient.GetStringAsync($"v1/items/{itemId}/scan-events").Returns(json);

        var result = await NotificationTools.list_item_scan_events(_apiClient, itemId);

        result.Should().Contain("\n");
        result.Should().Contain("  ");
    }

    // ── list_tag_scan_events ──────────────────────────────────────

    [Fact]
    public async Task list_tag_scan_events_calls_correct_path_and_returns_json()
    {
        var tagId = "tag-99";
        var json = """[{"id":"evt-2","location":"Wellington"}]""";
        _apiClient.GetStringAsync($"v1/tags/{tagId}/scan-events").Returns(json);

        var result = await NotificationTools.list_tag_scan_events(_apiClient, tagId);

        await _apiClient.Received(1).GetStringAsync($"v1/tags/{tagId}/scan-events");
        result.Should().Contain("evt-2");
        result.Should().Contain("Wellington");
    }

    [Fact]
    public async Task list_tag_scan_events_returns_indented_json()
    {
        var tagId = "tag-99";
        var json = """[{"id":"evt-2","location":"Wellington"}]""";
        _apiClient.GetStringAsync($"v1/tags/{tagId}/scan-events").Returns(json);

        var result = await NotificationTools.list_tag_scan_events(_apiClient, tagId);

        result.Should().Contain("\n");
        result.Should().Contain("  ");
    }
}
