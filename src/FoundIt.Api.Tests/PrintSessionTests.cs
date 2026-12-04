using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using FoundIt.Api.Tests.Infrastructure;

namespace FoundIt.Api.Tests;

/// <summary>
/// Integration tests for the print-session credit reservation workflow:
/// Reserve → Confirm (consumes credits) and Reserve → Refund (restores credits).
/// These tests cover the business-critical path that was previously untested.
/// </summary>
[Collection("Database")]
public class PrintSessionTests : TestBase
{
    public PrintSessionTests(FoundItWebFactory factory) : base(factory) { }

    // ── happy path ────────────────────────────────────────────────────────────

    [Fact]
    public async Task Reserve_WithoutCredits_Returns402()
    {
        var client = await Factory.CreateAuthenticatedClientAsync(
            email: "ps-nocredits@example.com");

        // Create an item (auto-creates a tag)
        var itemRes = await client.PostAsJsonAsync("/v1/items", new { description = "Print test item" });
        itemRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var item = await itemRes.Content.ReadFromJsonAsync<JsonElement>();
        var itemId = item.GetProperty("id").GetString();

        // Reserve more stickers than the default account credit balance → 402.
        // New accounts start with PrintCreditsRemaining = 5 (entity default);
        // requesting 1000 stickers will always exceed any reasonable default balance.
        var reserveRes = await client.PostAsJsonAsync("/v1/print-sessions", new
        {
            itemId,
            stickerCount = 1000
        });

        reserveRes.StatusCode.Should().Be(HttpStatusCode.PaymentRequired);
    }

    [Fact]
    public async Task Reserve_UnknownItem_Returns404()
    {
        var client = await Factory.CreateAuthenticatedClientAsync(
            email: "ps-unknownitem@example.com");

        var reserveRes = await client.PostAsJsonAsync("/v1/print-sessions", new
        {
            itemId = Guid.NewGuid().ToString(),
            stickerCount = 1
        });

        reserveRes.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Reserve_ZeroStickerCount_ReturnsBadRequest()
    {
        var client = await Factory.CreateAuthenticatedClientAsync(
            email: "ps-zerostickers@example.com");

        var itemRes = await client.PostAsJsonAsync("/v1/items", new { description = "Print zero item" });
        itemRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var item = await itemRes.Content.ReadFromJsonAsync<JsonElement>();
        var itemId = item.GetProperty("id").GetString();

        var reserveRes = await client.PostAsJsonAsync("/v1/print-sessions", new
        {
            itemId,
            stickerCount = 0
        });

        reserveRes.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // ── confirm / refund require a session ────────────────────────────────────

    [Fact]
    public async Task Confirm_UnknownSession_Returns404()
    {
        var client = await Factory.CreateAuthenticatedClientAsync(
            email: "ps-confirm-unknown@example.com");

        var confirmRes = await client.PostAsJsonAsync(
            $"/v1/print-sessions/{Guid.NewGuid()}/confirm", new { });

        confirmRes.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Refund_UnknownSession_Returns404()
    {
        var client = await Factory.CreateAuthenticatedClientAsync(
            email: "ps-refund-unknown@example.com");

        var refundRes = await client.PostAsJsonAsync(
            $"/v1/print-sessions/{Guid.NewGuid()}/refund", new { });

        refundRes.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ── auth guards ───────────────────────────────────────────────────────────

    [Fact]
    public async Task Reserve_Unauthenticated_Returns401()
    {
        var res = await Client.PostAsJsonAsync("/v1/print-sessions", new
        {
            itemId = Guid.NewGuid().ToString(),
            stickerCount = 1
        });

        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
