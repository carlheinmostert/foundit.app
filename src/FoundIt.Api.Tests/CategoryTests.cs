using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using FoundIt.Api.Tests.Infrastructure;

namespace FoundIt.Api.Tests;

[Collection("Database")]
public class CategoryTests : TestBase
{
    public CategoryTests(FoundItWebFactory factory) : base(factory) { }

    [Fact]
    public async Task GetCategories_Authenticated_ReturnsSeededData()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "cat-list@example.com");

        var response = await authedClient.GetAsync("/v1/categories");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var categories = await response.Content.ReadFromJsonAsync<JsonElement>();
        categories.EnumerateArray().Should().NotBeEmpty(
            "system categories should be seeded on startup");
    }

    [Fact]
    public async Task GetCategories_Unauthenticated_ReturnsUnauthorized()
    {
        var response = await Client.GetAsync("/v1/categories");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateCategory_ValidRequest_ReturnsCreated()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "cat-create@example.com");

        var response = await authedClient.PostAsJsonAsync("/v1/categories", new
        {
            name = "Custom Category"
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("name").GetString().Should().Be("Custom Category");
    }

    [Fact]
    public async Task CreateCategory_DuplicateName_ReturnsConflict()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "cat-dup@example.com");

        var payload = new { name = "Duplicate Cat" };

        await authedClient.PostAsJsonAsync("/v1/categories", payload);
        var second = await authedClient.PostAsJsonAsync("/v1/categories", payload);

        second.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task DeleteCategory_OwnCustomCategory_ReturnsNoContent()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "cat-delete@example.com");

        var createResponse = await authedClient.PostAsJsonAsync("/v1/categories", new
        {
            name = "Delete Me Category"
        });
        var created = await createResponse.Content.ReadFromJsonAsync<JsonElement>();
        var categoryId = created.GetProperty("id").GetString();

        var deleteResponse = await authedClient.DeleteAsync($"/v1/categories/{categoryId}");
        deleteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    // --- System Categories (Chunk 2) ---

    [Fact]
    public async Task GetSystemCategories_Anonymous_ReturnsOk()
    {
        var response = await Client.GetAsync("/v1/system-categories");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var categories = await response.Content.ReadFromJsonAsync<JsonElement>();
        categories.EnumerateArray().Should().NotBeEmpty(
            "seeded system categories should be returned");
    }

    [Fact]
    public async Task GetSystemCategories_ReturnsHierarchicalStructure()
    {
        var response = await Client.GetAsync("/v1/system-categories");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var categories = await response.Content.ReadFromJsonAsync<JsonElement>();
        var firstL1 = categories.EnumerateArray().First();

        firstL1.TryGetProperty("id", out _).Should().BeTrue();
        firstL1.TryGetProperty("name", out _).Should().BeTrue();
        firstL1.TryGetProperty("children", out var children).Should().BeTrue();

        // L1 categories should have no parentId (may be null or absent)
        if (firstL1.TryGetProperty("parentId", out var parentId))
        {
            parentId.ValueKind.Should().Be(JsonValueKind.Null);
        }
    }

    [Fact]
    public async Task GetSystemCategories_L2CategoriesHaveParentId()
    {
        var response = await Client.GetAsync("/v1/system-categories");
        var categories = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Find an L1 that has children
        var l1WithChildren = categories.EnumerateArray()
            .FirstOrDefault(c => c.GetProperty("children").GetArrayLength() > 0);

        if (l1WithChildren.ValueKind != JsonValueKind.Undefined)
        {
            var l1Id = l1WithChildren.GetProperty("id").GetString();
            var firstChild = l1WithChildren.GetProperty("children").EnumerateArray().First();

            firstChild.GetProperty("parentId").GetString().Should().Be(l1Id);
            firstChild.GetProperty("name").GetString().Should().NotBeNullOrEmpty();
        }
    }
}
