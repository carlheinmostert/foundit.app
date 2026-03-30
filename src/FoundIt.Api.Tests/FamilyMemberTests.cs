using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using FoundIt.Api.Tests.Infrastructure;

namespace FoundIt.Api.Tests;

public class FamilyMemberTests : TestBase
{
    public FamilyMemberTests(FoundItWebFactory factory) : base(factory) { }

    [Fact]
    public async Task CreateFamilyMember_ValidRequest_ReturnsCreated()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "fm-create@example.com");

        var response = await authedClient.PostAsJsonAsync("/v1/family-members", new
        {
            name = "Emma",
            displayName = "Emma Smith"
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("name").GetString().Should().Be("Emma");
        json.GetProperty("displayName").GetString().Should().Be("Emma Smith");
    }

    [Fact]
    public async Task GetFamilyMembers_ReturnsOwnMembersOnly()
    {
        var client1 = await Factory.CreateAuthenticatedClientAsync(
            email: "fm-list1@example.com");
        var client2 = await Factory.CreateAuthenticatedClientAsync(
            email: "fm-list2@example.com");

        await client1.PostAsJsonAsync("/v1/family-members", new
        {
            name = "Child1",
            displayName = "Child One"
        });
        await client2.PostAsJsonAsync("/v1/family-members", new
        {
            name = "Child2",
            displayName = "Child Two"
        });

        var response = await client1.GetAsync("/v1/family-members");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var members = await response.Content.ReadFromJsonAsync<JsonElement>();
        members.EnumerateArray().Should().OnlyContain(
            m => m.GetProperty("name").GetString() == "Child1");
    }

    [Fact]
    public async Task UpdateFamilyMember_ChangesDisplayName()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "fm-update@example.com");

        var createResponse = await authedClient.PostAsJsonAsync("/v1/family-members", new
        {
            name = "Jake",
            displayName = "Jake Original"
        });
        var created = await createResponse.Content.ReadFromJsonAsync<JsonElement>();
        var memberId = created.GetProperty("id").GetString();

        var updateResponse = await authedClient.PatchAsJsonAsync(
            $"/v1/family-members/{memberId}",
            new { displayName = "Jake Updated" });

        updateResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var updated = await updateResponse.Content.ReadFromJsonAsync<JsonElement>();
        updated.GetProperty("displayName").GetString().Should().Be("Jake Updated");
    }

    [Fact]
    public async Task DeleteFamilyMember_ReturnsNoContent()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "fm-delete@example.com");

        var createResponse = await authedClient.PostAsJsonAsync("/v1/family-members", new
        {
            name = "ToDelete",
            displayName = "To Delete"
        });
        var created = await createResponse.Content.ReadFromJsonAsync<JsonElement>();
        var memberId = created.GetProperty("id").GetString();

        var deleteResponse = await authedClient.DeleteAsync($"/v1/family-members/{memberId}");
        deleteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify it is gone
        var getResponse = await authedClient.GetAsync($"/v1/family-members/{memberId}");
        getResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeleteFamilyMember_NonexistentId_ReturnsNotFound()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "fm-delete-404@example.com");

        var response = await authedClient.DeleteAsync($"/v1/family-members/{Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
