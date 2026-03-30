using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using FoundIt.Api.Tests.Infrastructure;

namespace FoundIt.Api.Tests;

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
}
