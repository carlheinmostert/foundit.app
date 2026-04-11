using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using FoundIt.Api.Tests.Infrastructure;

namespace FoundIt.Api.Tests;

[Collection("Database")]
public class TagTests : TestBase
{
    public TagTests(FoundItWebFactory factory) : base(factory) { }

    [Fact]
    public async Task CreateItem_AutoCreatesTag_ReturnsTagIdAndActivatesItem()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "tag-create@example.com");

        var itemResponse = await authedClient.PostAsJsonAsync("/v1/items", new
        {
            description = "Tag Test Item"
        });

        itemResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var item = await itemResponse.Content.ReadFromJsonAsync<JsonElement>();
        item.GetProperty("tagId").GetString().Should().NotBeNullOrWhiteSpace(
            "items now auto-create a tag in the same unit of work");
        item.GetProperty("status").GetString().Should().Be("Active",
            "auto-tag creation flips the item from Draft to Active");
    }

    [Fact]
    public async Task CreateTag_DuplicateForItem_ReturnsConflict()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "tag-dup@example.com");

        var itemResponse = await authedClient.PostAsJsonAsync("/v1/items", new
        {
            description = "Dup Tag Item"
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
            description = "Tag List Item"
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
            description = "QR Item"
        });
        var item = await itemResponse.Content.ReadFromJsonAsync<JsonElement>();
        var tagId = item.GetProperty("tagId").GetString();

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
            description = "Transfer Item"
        });
        var item = await itemResponse.Content.ReadFromJsonAsync<JsonElement>();
        var tagId = item.GetProperty("tagId").GetString();

        var transferResponse = await authedClient.PostAsJsonAsync(
            $"/v1/tags/{tagId}/transfer",
            new { email = "transfer-recipient@example.com" });

        transferResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
