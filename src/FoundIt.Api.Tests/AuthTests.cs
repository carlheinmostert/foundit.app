using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using FoundIt.Api.Tests.Infrastructure;

namespace FoundIt.Api.Tests;

[Collection("Database")]
public class AuthTests : TestBase
{
    public AuthTests(FoundItWebFactory factory) : base(factory) { }

    [Fact]
    public async Task Register_ValidRequest_ReturnsCreatedWithToken()
    {
        var response = await Client.PostAsJsonAsync("/v1/auth/register", new
        {
            email = "register-test@example.com",
            password = "SecurePass1!",
            displayName = "Register Tester",
            acceptTerms = true,
            acceptPrivacy = true
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("accessToken").GetString().Should().NotBeNullOrWhiteSpace();
        json.GetProperty("account").GetProperty("email").GetString()
            .Should().Be("register-test@example.com");
    }

    [Fact]
    public async Task Register_DuplicateEmail_ReturnsValidationProblem()
    {
        var payload = new
        {
            email = "duplicate@example.com",
            password = "SecurePass1!",
            displayName = "First",
            acceptTerms = true,
            acceptPrivacy = true
        };

        await Client.PostAsJsonAsync("/v1/auth/register", payload);
        var second = await Client.PostAsJsonAsync("/v1/auth/register", payload);

        second.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Register_MissingTermsAcceptance_ReturnsBadRequest()
    {
        var response = await Client.PostAsJsonAsync("/v1/auth/register", new
        {
            email = "noterms@example.com",
            password = "SecurePass1!",
            displayName = "No Terms",
            acceptTerms = false,
            acceptPrivacy = true
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Login_ValidCredentials_ReturnsToken()
    {
        // Arrange: register first
        await Client.PostAsJsonAsync("/v1/auth/register", new
        {
            email = "login-test@example.com",
            password = "SecurePass1!",
            displayName = "Login Tester",
            acceptTerms = true,
            acceptPrivacy = true
        });

        // Act
        var response = await Client.PostAsJsonAsync("/v1/auth/login", new
        {
            email = "login-test@example.com",
            password = "SecurePass1!"
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("accessToken").GetString().Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Login_InvalidPassword_ReturnsUnauthorized()
    {
        await Client.PostAsJsonAsync("/v1/auth/register", new
        {
            email = "badpass@example.com",
            password = "SecurePass1!",
            displayName = "Bad Pass",
            acceptTerms = true,
            acceptPrivacy = true
        });

        var response = await Client.PostAsJsonAsync("/v1/auth/login", new
        {
            email = "badpass@example.com",
            password = "WrongPassword1!"
        });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Me_Authenticated_ReturnsAccountInfo()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "me-test@example.com",
            password: "SecurePass1!",
            displayName: "Me Tester");

        var response = await authedClient.GetAsync("/v1/auth/me");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("email").GetString().Should().Be("me-test@example.com");
        json.GetProperty("displayName").GetString().Should().Be("Me Tester");
    }

    [Fact]
    public async Task Me_Unauthenticated_ReturnsUnauthorized()
    {
        var response = await Client.GetAsync("/v1/auth/me");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task UpdateMe_ChangesDisplayName()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "update-me@example.com",
            password: "SecurePass1!",
            displayName: "Original Name");

        var response = await authedClient.PatchAsJsonAsync("/v1/auth/me", new
        {
            displayName = "Updated Name"
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("displayName").GetString().Should().Be("Updated Name");
    }

    [Fact]
    public async Task DeleteMe_ReturnsNoContent()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "delete-me@example.com",
            password: "SecurePass1!",
            displayName: "Delete Me");

        var response = await authedClient.DeleteAsync("/v1/auth/me");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Subsequent login should fail
        var loginResponse = await Client.PostAsJsonAsync("/v1/auth/login", new
        {
            email = "delete-me@example.com",
            password = "SecurePass1!"
        });

        loginResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
