using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using FoundIt.Api.Tests.Infrastructure;

namespace FoundIt.Api.Tests;

public class ItemTests : TestBase
{
    public ItemTests(FoundItWebFactory factory) : base(factory) { }

    [Fact]
    public async Task CreateItem_ValidRequest_ReturnsCreated()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "item-create@example.com");

        var response = await authedClient.PostAsJsonAsync("/v1/items", new
        {
            name = "School Bag",
            description = "Blue backpack with dinosaur print",
            showNameOnTag = true,
            showNameOnFinder = true
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("name").GetString().Should().Be("School Bag");
        json.GetProperty("description").GetString().Should().Be("Blue backpack with dinosaur print");
    }

    [Fact]
    public async Task GetItems_ReturnsOwnItemsOnly()
    {
        var client1 = await Factory.CreateAuthenticatedClientAsync(
            email: "item-list1@example.com");
        var client2 = await Factory.CreateAuthenticatedClientAsync(
            email: "item-list2@example.com");

        await client1.PostAsJsonAsync("/v1/items", new { name = "Client1 Item" });
        await client2.PostAsJsonAsync("/v1/items", new { name = "Client2 Item" });

        var response = await client1.GetAsync("/v1/items");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var items = await response.Content.ReadFromJsonAsync<JsonElement>();
        items.EnumerateArray().Should().OnlyContain(
            i => i.GetProperty("name").GetString()!.StartsWith("Client1"));
    }

    [Fact]
    public async Task GetItems_Unauthenticated_ReturnsUnauthorized()
    {
        var response = await Client.GetAsync("/v1/items");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task UpdateItem_ChangesName()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "item-update@example.com");

        var createResponse = await authedClient.PostAsJsonAsync("/v1/items", new
        {
            name = "Original Name"
        });
        var created = await createResponse.Content.ReadFromJsonAsync<JsonElement>();
        var itemId = created.GetProperty("id").GetString();

        var updateResponse = await authedClient.PatchAsJsonAsync($"/v1/items/{itemId}", new
        {
            name = "Updated Name"
        });

        updateResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var updated = await updateResponse.Content.ReadFromJsonAsync<JsonElement>();
        updated.GetProperty("name").GetString().Should().Be("Updated Name");
    }

    [Fact]
    public async Task UpdateItem_PrivacyToggles()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "item-privacy@example.com");

        var createResponse = await authedClient.PostAsJsonAsync("/v1/items", new
        {
            name = "Privacy Test Item",
            showNameOnTag = true,
            showNameOnFinder = true
        });
        var created = await createResponse.Content.ReadFromJsonAsync<JsonElement>();
        var itemId = created.GetProperty("id").GetString();

        var updateResponse = await authedClient.PatchAsJsonAsync($"/v1/items/{itemId}", new
        {
            showNameOnTag = false,
            showNameOnFinder = false
        });

        updateResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var updated = await updateResponse.Content.ReadFromJsonAsync<JsonElement>();
        updated.GetProperty("showNameOnTag").GetBoolean().Should().BeFalse();
        updated.GetProperty("showNameOnFinder").GetBoolean().Should().BeFalse();
    }

    [Fact]
    public async Task DeleteItem_ReturnsNoContent()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "item-delete@example.com");

        var createResponse = await authedClient.PostAsJsonAsync("/v1/items", new
        {
            name = "Delete Me"
        });
        var created = await createResponse.Content.ReadFromJsonAsync<JsonElement>();
        var itemId = created.GetProperty("id").GetString();

        var deleteResponse = await authedClient.DeleteAsync($"/v1/items/{itemId}");
        deleteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify it is gone
        var getResponse = await authedClient.GetAsync($"/v1/items/{itemId}");
        getResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeleteItem_NonexistentId_ReturnsNotFound()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "item-delete-404@example.com");

        var response = await authedClient.DeleteAsync($"/v1/items/{Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task MarkAsLost_ThenFound_UpdatesStatus()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "item-lost-found@example.com");

        var createResponse = await authedClient.PostAsJsonAsync("/v1/items", new
        {
            name = "Lunchbox"
        });
        var created = await createResponse.Content.ReadFromJsonAsync<JsonElement>();
        var itemId = created.GetProperty("id").GetString();

        // Mark as lost
        var lostResponse = await authedClient.PostAsJsonAsync($"/v1/items/{itemId}/lost", new
        {
            rewardAmount = 50.00m,
            rewardCurrency = "ZAR"
        });
        lostResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var lostItem = await lostResponse.Content.ReadFromJsonAsync<JsonElement>();
        lostItem.GetProperty("status").GetString().Should().Be("Lost");

        // Mark as found
        var foundResponse = await authedClient.PostAsync($"/v1/items/{itemId}/found", null);
        foundResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var foundItem = await foundResponse.Content.ReadFromJsonAsync<JsonElement>();
        foundItem.GetProperty("status").GetString().Should().Be("Active");
    }
}
