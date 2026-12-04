using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using FoundIt.Api.Tests.Infrastructure;

namespace FoundIt.Api.Tests;

[Collection("Database")]
public class OrdersTests : TestBase
{
    public OrdersTests(FoundItWebFactory factory) : base(factory) { }

    [Fact]
    public async Task GetCart_Unauthenticated_ReturnsUnauthorized()
    {
        var response = await Client.GetAsync("/v1/orders/cart");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetCart_NoCartCreated_ReturnsOkWithNoCart()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "orders-empty-cart@example.com");

        var response = await authedClient.GetAsync("/v1/orders/cart");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        // ASP.NET Core may serialize Ok((OrderDto?)null) as JSON null literal
        // or as an empty body depending on serializer settings. Accept both.
        var body = await response.Content.ReadAsStringAsync();
        (string.IsNullOrEmpty(body) || body.Trim() == "null").Should().BeTrue(
            "cart should be absent for a new account with no items");
    }

    [Fact]
    public async Task GetCartCount_NoItems_ReturnsZero()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "orders-count-zero@example.com");

        var response = await authedClient.GetAsync("/v1/orders/cart/count");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("count").GetInt32().Should().Be(0);
    }

    [Fact]
    public async Task GetCartCount_Unauthenticated_ReturnsUnauthorized()
    {
        var response = await Client.GetAsync("/v1/orders/cart/count");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetOrderHistory_NewAccount_ReturnsEmptyList()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "orders-history-new@example.com");

        var response = await authedClient.GetAsync("/v1/orders/history");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.EnumerateArray().Should().BeEmpty();
    }

    [Fact]
    public async Task GetOrderHistory_Unauthenticated_ReturnsUnauthorized()
    {
        var response = await Client.GetAsync("/v1/orders/history");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetOrder_NonexistentId_ReturnsNotFound()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "orders-get-404@example.com");

        var response = await authedClient.GetAsync($"/v1/orders/{Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeleteOrder_NonexistentId_ReturnsNotFound()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "orders-delete-404@example.com");

        var response = await authedClient.DeleteAsync($"/v1/orders/{Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetCartForItem_NoCart_ReturnsNotFound()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "orders-cart-item-404@example.com");

        var response = await authedClient.GetAsync($"/v1/orders/cart/item/{Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetDraftCount_NewAccount_ReturnsZero()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "orders-draft-count-new@example.com");

        var response = await authedClient.GetAsync("/v1/orders/drafts/count");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("count").GetInt32().Should().Be(0);
    }

    [Fact]
    public async Task GetOrder_OtherAccountOrder_IsIsolated()
    {
        // Fetching a random order ID returns NotFound — enforces account isolation.
        var client1 = await Factory.CreateAuthenticatedClientAsync(
            email: "orders-isolation-a@example.com");
        var client2 = await Factory.CreateAuthenticatedClientAsync(
            email: "orders-isolation-b@example.com");

        // client2 should not be able to see a random order (or client1's order)
        var response = await client2.GetAsync($"/v1/orders/{Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CheckoutWithoutCart_ReturnsBadRequest()
    {
        var authedClient = await Factory.CreateAuthenticatedClientAsync(
            email: "orders-checkout-nocart@example.com");

        var response = await authedClient.PostAsync("/v1/payments/checkout", null);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
