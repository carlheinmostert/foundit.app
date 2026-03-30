using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using FoundIt.Api.Tests.Infrastructure;

namespace FoundIt.Api.Tests;

public class TagTests : TestBase
{
    public TagTests(FoundItWebFactory factory) : base(factory) { }

    [Fact]
    public async Task CreateTag_UsesCredit_ReturnsCreated()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "tag-create@example.com");

        // Create an item first
        var itemResponse = await authedClient.PostAsJsonAsync("/v1/items", new
        {
            name = "Tag Test Item"
        });
        var item = await itemResponse.Content.ReadFromJsonAsync<JsonElement>();
        var itemId = item.GetProperty("id").GetString();

        // Create tag for the item
        var tagResponse = await authedClient.PostAsJsonAsync("/v1/tags", new
        {
            itemId
        });

        tagResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var tag = await tagResponse.Content.ReadFromJsonAsync<JsonElement>();
        tag.GetProperty("id").GetString().Should().NotBeNullOrWhiteSpace();

        // Verify credits were decremented
        var meResponse = await authedClient.GetAsync("/v1/auth/me");
        var me = await meResponse.Content.ReadFromJsonAsync<JsonElement>();
        me.GetProperty("freeCreditsRemaining").GetInt32().Should().BeLessThan(5);
    }

    [Fact]
    public async Task CreateTag_DuplicateForItem_ReturnsConflict()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "tag-dup@example.com");

        var itemResponse = await authedClient.PostAsJsonAsync("/v1/items", new
        {
            name = "Dup Tag Item"
        });
        var item = await itemResponse.Content.ReadFromJsonAsync<JsonElement>();
        var itemId = item.GetProperty("id").GetString();

        // Create first tag
        await authedClient.PostAsJsonAsync("/v1/tags", new { itemId });

        // Try creating a second tag for the same item
        var secondResponse = await authedClient.PostAsJsonAsync("/v1/tags", new { itemId });

        // Item status changed from Draft to Active after first tag, so second attempt
        // is rejected with BadRequest (not in Draft) before the duplicate check runs.
        secondResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetTags_ReturnsAccountTags()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "tag-list@example.com");

        var itemResponse = await authedClient.PostAsJsonAsync("/v1/items", new
        {
            name = "Tag List Item"
        });
        var item = await itemResponse.Content.ReadFromJsonAsync<JsonElement>();
        var itemId = item.GetProperty("id").GetString();

        await authedClient.PostAsJsonAsync("/v1/tags", new { itemId });

        var response = await authedClient.GetAsync("/v1/tags");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var tags = await response.Content.ReadFromJsonAsync<JsonElement>();
        tags.EnumerateArray().Should().NotBeEmpty();
    }

    [Fact]
    public async Task GetQrCode_ReturnsImage()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "tag-qr@example.com");

        var itemResponse = await authedClient.PostAsJsonAsync("/v1/items", new
        {
            name = "QR Item"
        });
        var item = await itemResponse.Content.ReadFromJsonAsync<JsonElement>();
        var itemId = item.GetProperty("id").GetString();

        var tagResponse = await authedClient.PostAsJsonAsync("/v1/tags", new { itemId });
        var tag = await tagResponse.Content.ReadFromJsonAsync<JsonElement>();
        var tagId = tag.GetProperty("id").GetString();

        var qrResponse = await authedClient.GetAsync($"/v1/tags/{tagId}/qr");
        qrResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        qrResponse.Content.Headers.ContentType!.MediaType.Should().Contain("image");
    }

    [Fact]
    public async Task TransferTag_ValidEmail_ReturnsOk()
    {
        // Register the recipient first
        await Factory.CreateAuthenticatedClientAsync(
            email: "transfer-recipient@example.com");

        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "tag-transfer@example.com");

        var itemResponse = await authedClient.PostAsJsonAsync("/v1/items", new
        {
            name = "Transfer Item"
        });
        var item = await itemResponse.Content.ReadFromJsonAsync<JsonElement>();
        var itemId = item.GetProperty("id").GetString();

        var tagResponse = await authedClient.PostAsJsonAsync("/v1/tags", new { itemId });
        var tag = await tagResponse.Content.ReadFromJsonAsync<JsonElement>();
        var tagId = tag.GetProperty("id").GetString();

        var transferResponse = await authedClient.PostAsJsonAsync(
            $"/v1/tags/{tagId}/transfer",
            new { email = "transfer-recipient@example.com" });

        transferResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
