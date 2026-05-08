using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using FoundIt.Api.Tests.Infrastructure;

namespace FoundIt.Api.Tests;

/// <summary>
/// Verifies authorization boundaries: unauthenticated access returns 401,
/// cross-account access returns 404 (not 403 — we don't leak existence),
/// and admin-only endpoints reject regular users with 403.
/// </summary>
[Collection("Database")]
public class SecurityTests : TestBase
{
    public SecurityTests(FoundItWebFactory factory) : base(factory) { }

    // ── Unauthenticated access ────────────────────────────────────────────────

    [Theory]
    [InlineData("GET",    "/v1/items")]
    [InlineData("GET",    "/v1/tags")]
    [InlineData("GET",    "/v1/family-members")]
    [InlineData("GET",    "/v1/notifications")]
    [InlineData("GET",    "/v1/notifications/unread-count")]
    [InlineData("GET",    "/v1/categories")]
    public async Task UnauthenticatedGet_ProtectedEndpoints_Returns401(string method, string url)
    {
        var request = new HttpRequestMessage(new HttpMethod(method), url);
        var response = await Client.SendAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized, $"GET {url} should require auth");
    }

    [Fact]
    public async Task UnauthenticatedPost_Items_Returns401()
    {
        var response = await Client.PostAsJsonAsync("/v1/items", new { description = "hack" });
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task UnauthenticatedPost_Tags_Returns401()
    {
        var response = await Client.PostAsJsonAsync("/v1/tags", new { itemId = Guid.NewGuid() });
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // ── Cross-account isolation ───────────────────────────────────────────────

    [Fact]
    public async Task GetItem_OtherAccountsItem_Returns404()
    {
        var owner = await Factory.CreateAuthenticatedClientAsync("item-owner@security.test");
        var attacker = await Factory.CreateAuthenticatedClientAsync("item-attacker@security.test");

        var createResp = await owner.PostAsJsonAsync("/v1/items", new { description = "Owner's secret item" });
        var created = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        var itemId = created.GetProperty("id").GetString();

        var response = await attacker.GetAsync($"/v1/items/{itemId}");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound, "cross-account item access should return 404");
    }

    [Fact]
    public async Task UpdateItem_OtherAccountsItem_Returns404()
    {
        var owner = await Factory.CreateAuthenticatedClientAsync("item-owner2@security.test");
        var attacker = await Factory.CreateAuthenticatedClientAsync("item-attacker2@security.test");

        var createResp = await owner.PostAsJsonAsync("/v1/items", new { description = "Private item" });
        var created = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        var itemId = created.GetProperty("id").GetString();

        var response = await attacker.PatchAsJsonAsync($"/v1/items/{itemId}", new { description = "Hacked!" });
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeleteItem_OtherAccountsItem_Returns404()
    {
        var owner = await Factory.CreateAuthenticatedClientAsync("item-del-owner@security.test");
        var attacker = await Factory.CreateAuthenticatedClientAsync("item-del-attacker@security.test");

        var createResp = await owner.PostAsJsonAsync("/v1/items", new { description = "To be deleted" });
        var created = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        var itemId = created.GetProperty("id").GetString();

        var response = await attacker.DeleteAsync($"/v1/items/{itemId}");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        // Original owner can still access it
        var ownerGet = await owner.GetAsync($"/v1/items/{itemId}");
        ownerGet.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetTag_OtherAccountsTag_Returns404()
    {
        var owner = await Factory.CreateAuthenticatedClientAsync("tag-owner@security.test");
        var attacker = await Factory.CreateAuthenticatedClientAsync("tag-attacker@security.test");

        var createResp = await owner.PostAsJsonAsync("/v1/items", new { description = "Tagged item" });
        var created = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        var tagId = created.GetProperty("tagId").GetString();

        var response = await attacker.GetAsync($"/v1/tags/{tagId}");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetFamilyMember_OtherAccountsMember_Returns404()
    {
        var owner = await Factory.CreateAuthenticatedClientAsync("fm-owner@security.test");
        var attacker = await Factory.CreateAuthenticatedClientAsync("fm-attacker@security.test");

        var createResp = await owner.PostAsJsonAsync("/v1/family-members", new
        {
            name = "Private Child",
            relationship = "Child"
        });
        createResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        var memberId = created.GetProperty("id").GetString();

        var response = await attacker.GetAsync($"/v1/family-members/{memberId}");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetItems_ReturnsOnlyOwnItems_NoCrossLeak()
    {
        var user1 = await Factory.CreateAuthenticatedClientAsync("list-isolation-1@security.test");
        var user2 = await Factory.CreateAuthenticatedClientAsync("list-isolation-2@security.test");

        await user1.PostAsJsonAsync("/v1/items", new { description = "User1 item A" });
        await user1.PostAsJsonAsync("/v1/items", new { description = "User1 item B" });
        await user2.PostAsJsonAsync("/v1/items", new { description = "User2 item X" });

        var resp1 = await user1.GetAsync("/v1/items");
        var items1 = await resp1.Content.ReadFromJsonAsync<JsonElement>();

        items1.EnumerateArray()
            .Should().OnlyContain(i => i.GetProperty("description").GetString()!.StartsWith("User1"),
                "user1 should only see their own items");

        var resp2 = await user2.GetAsync("/v1/items");
        var items2 = await resp2.Content.ReadFromJsonAsync<JsonElement>();

        items2.EnumerateArray()
            .Should().OnlyContain(i => i.GetProperty("description").GetString()!.StartsWith("User2"),
                "user2 should only see their own items");
    }

    // ── Admin endpoint protection ─────────────────────────────────────────────

    [Theory]
    [InlineData("/v1/admin/pre-print-batches")]
    [InlineData("/v1/admin/print-products")]
    [InlineData("/v1/admin/print-templates")]
    [InlineData("/v1/admin/credit-bundles")]
    public async Task AdminEndpoint_RegularUser_Returns403(string url)
    {
        var regularUser = await Factory.CreateAuthenticatedClientAsync($"regular-{Guid.NewGuid():N}@security.test");
        var response = await regularUser.GetAsync(url);
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden,
            $"non-admin access to {url} should return 403");
    }

    [Theory]
    [InlineData("/v1/admin/pre-print-batches")]
    [InlineData("/v1/admin/print-products")]
    [InlineData("/v1/admin/print-templates")]
    [InlineData("/v1/admin/credit-bundles")]
    public async Task AdminEndpoint_Unauthenticated_Returns401(string url)
    {
        var response = await Client.GetAsync(url);
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized,
            $"unauthenticated access to {url} should return 401");
    }

    // ── Notification isolation ────────────────────────────────────────────────

    [Fact]
    public async Task GetNotifications_ReturnsOnlyOwnNotifications()
    {
        var user1 = await Factory.CreateAuthenticatedClientAsync("notif-user1@security.test");
        var user2 = await Factory.CreateAuthenticatedClientAsync("notif-user2@security.test");

        // Both users request their notifications — should each get an empty (or own-only) list
        var resp1 = await user1.GetAsync("/v1/notifications");
        resp1.StatusCode.Should().Be(HttpStatusCode.OK);

        var resp2 = await user2.GetAsync("/v1/notifications");
        resp2.StatusCode.Should().Be(HttpStatusCode.OK);

        var notifications1 = await resp1.Content.ReadFromJsonAsync<JsonElement>();
        var notifications2 = await resp2.Content.ReadFromJsonAsync<JsonElement>();

        // Neither list should contain items from the other user (both start empty)
        notifications1.GetArrayLength().Should().Be(0);
        notifications2.GetArrayLength().Should().Be(0);
    }
}
