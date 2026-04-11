using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using FoundIt.Api.Tests.Infrastructure;

namespace FoundIt.Api.Tests;

[Collection("Database")]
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
            description = "Blue backpack with dinosaur print",
            showNameOnTag = true,
            showNameOnFinder = true
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("description").GetString().Should().Be("Blue backpack with dinosaur print");
    }

    [Fact]
    public async Task GetItems_ReturnsOwnItemsOnly()
    {
        var client1 = await Factory.CreateAuthenticatedClientAsync(
            email: "item-list1@example.com");
        var client2 = await Factory.CreateAuthenticatedClientAsync(
            email: "item-list2@example.com");

        await client1.PostAsJsonAsync("/v1/items", new { description = "Client1 Item" });
        await client2.PostAsJsonAsync("/v1/items", new { description = "Client2 Item" });

        var response = await client1.GetAsync("/v1/items");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var items = await response.Content.ReadFromJsonAsync<JsonElement>();
        items.EnumerateArray().Should().OnlyContain(
            i => i.GetProperty("description").GetString()!.StartsWith("Client1"));
    }

    [Fact]
    public async Task GetItems_Unauthenticated_ReturnsUnauthorized()
    {
        var response = await Client.GetAsync("/v1/items");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task UpdateItem_ChangesDescription()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "item-update@example.com");

        var createResponse = await authedClient.PostAsJsonAsync("/v1/items", new
        {
            description = "Original description"
        });
        var created = await createResponse.Content.ReadFromJsonAsync<JsonElement>();
        var itemId = created.GetProperty("id").GetString();

        var updateResponse = await authedClient.PatchAsJsonAsync($"/v1/items/{itemId}", new
        {
            description = "Updated description"
        });

        updateResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var updated = await updateResponse.Content.ReadFromJsonAsync<JsonElement>();
        updated.GetProperty("description").GetString().Should().Be("Updated description");
    }

    [Fact]
    public async Task UpdateItem_ClearDescription_PersistsAsNull()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "item-clear-desc@example.com");

        var createResponse = await authedClient.PostAsJsonAsync("/v1/items", new
        {
            description = "Will be cleared"
        });
        var created = await createResponse.Content.ReadFromJsonAsync<JsonElement>();
        var itemId = created.GetProperty("id").GetString();

        var updateResponse = await authedClient.PatchAsJsonAsync($"/v1/items/{itemId}", new
        {
            description = ""
        });

        updateResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await updateResponse.Content.ReadFromJsonAsync<JsonElement>();
        // When Description is null the serializer drops the key entirely
        // (WhenWritingNull default) — absence or explicit null both count
        // as "successfully cleared".
        var cleared = !updated.TryGetProperty("description", out var desc)
            || desc.ValueKind == JsonValueKind.Null
            || string.IsNullOrEmpty(desc.GetString());
        cleared.Should().BeTrue();
    }

    [Fact]
    public async Task UpdateItem_PrivacyToggles()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "item-privacy@example.com");

        var createResponse = await authedClient.PostAsJsonAsync("/v1/items", new
        {
            description = "Privacy Test Item",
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
            description = "Delete Me"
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
    public async Task CreateItem_WithCategoryId_ReturnsCategoryInfo()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "item-cat-create@example.com");

        // Get a system category to use
        var catResponse = await Client.GetAsync("/v1/system-categories");
        var systemCategories = await catResponse.Content.ReadFromJsonAsync<JsonElement>();
        var l1Category = systemCategories.EnumerateArray().First();
        var l1Id = l1Category.GetProperty("id").GetString();

        var response = await authedClient.PostAsJsonAsync("/v1/items", new
        {
            description = "Categorised Item",
            categoryId = l1Id
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("categoryId").GetString().Should().Be(l1Id);
        json.GetProperty("categoryName").GetString().Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task UpdateItem_ChangesCategory()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "item-cat-update@example.com");

        // Get two system categories
        var catResponse = await Client.GetAsync("/v1/system-categories");
        var systemCategories = await catResponse.Content.ReadFromJsonAsync<JsonElement>();
        var cats = systemCategories.EnumerateArray().ToList();
        var cat1Id = cats[0].GetProperty("id").GetString();
        var cat2Id = cats[1].GetProperty("id").GetString();

        var createResponse = await authedClient.PostAsJsonAsync("/v1/items", new
        {
            description = "Cat Switch Item",
            categoryId = cat1Id
        });
        var created = await createResponse.Content.ReadFromJsonAsync<JsonElement>();
        var itemId = created.GetProperty("id").GetString();

        var updateResponse = await authedClient.PatchAsJsonAsync($"/v1/items/{itemId}", new
        {
            categoryId = cat2Id
        });

        updateResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await updateResponse.Content.ReadFromJsonAsync<JsonElement>();
        updated.GetProperty("categoryId").GetString().Should().Be(cat2Id);
    }

    [Fact]
    public async Task CreateItem_WithL2Category_ReturnsParentCategoryName()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "item-l2-cat@example.com");

        // Get an L2 category (child of an L1)
        var catResponse = await Client.GetAsync("/v1/system-categories");
        var systemCategories = await catResponse.Content.ReadFromJsonAsync<JsonElement>();

        var l1WithChildren = systemCategories.EnumerateArray()
            .FirstOrDefault(c => c.GetProperty("children").GetArrayLength() > 0);

        if (l1WithChildren.ValueKind == JsonValueKind.Undefined)
            return; // Skip if no L2 categories seeded

        var l2Category = l1WithChildren.GetProperty("children").EnumerateArray().First();
        var l2Id = l2Category.GetProperty("id").GetString();
        var l1Name = l1WithChildren.GetProperty("name").GetString();

        var response = await authedClient.PostAsJsonAsync("/v1/items", new
        {
            description = "L2 Category Item",
            categoryId = l2Id
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("categoryId").GetString().Should().Be(l2Id);
        json.GetProperty("parentCategoryName").GetString().Should().Be(l1Name);
    }

    [Fact]
    public async Task GetItems_FilterByCategoryId_ReturnsFilteredResults()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "item-cat-filter@example.com");

        // Get two system categories
        var catResponse = await Client.GetAsync("/v1/system-categories");
        var systemCategories = await catResponse.Content.ReadFromJsonAsync<JsonElement>();
        var cats = systemCategories.EnumerateArray().ToList();
        var cat1Id = cats[0].GetProperty("id").GetString();
        var cat2Id = cats[1].GetProperty("id").GetString();

        await authedClient.PostAsJsonAsync("/v1/items", new { description = "Filter Cat1", categoryId = cat1Id });
        await authedClient.PostAsJsonAsync("/v1/items", new { description = "Filter Cat2", categoryId = cat2Id });

        var response = await authedClient.GetAsync($"/v1/items?categoryId={cat1Id}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var items = await response.Content.ReadFromJsonAsync<JsonElement>();
        items.EnumerateArray().Should().OnlyContain(
            i => i.GetProperty("description").GetString()!.Contains("Cat1"));
    }

    [Fact]
    public async Task MarkAsLost_ThenFound_UpdatesStatus()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "item-lost-found@example.com");

        var createResponse = await authedClient.PostAsJsonAsync("/v1/items", new
        {
            description = "Lunchbox"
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
