using System.Net;
using System.Net.Http.Json;
using System.Text;
using FluentAssertions;
using FoundIt.Api.Tests.Infrastructure;

namespace FoundIt.Api.Tests;

/// <summary>
/// Integration tests for payment flows. PayFast ITN processing requires a
/// valid signature so most tests verify guard conditions (idempotency, bad
/// requests, authentication) rather than full end-to-end PayFast interaction.
/// </summary>
[Collection("Database")]
public class PaymentTests : TestBase
{
    public PaymentTests(FoundItWebFactory factory) : base(factory) { }

    // ── checkout ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task Checkout_Unauthenticated_Returns401()
    {
        var response = await Client.PostAsync("/v1/payments/checkout", null);
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Checkout_EmptyCart_ReturnsBadRequest()
    {
        var client = await Factory.CreateAuthenticatedClientAsync(
            email: "payment-emptycart@example.com");

        // Account has no cart → checkout should fail with 400
        var response = await client.PostAsync("/v1/payments/checkout", null);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // ── ITN webhook ────────────────────────────────────────────────────────────

    [Fact]
    public async Task Notify_EmptyBody_Returns200()
    {
        // PayFast expects 200 regardless; our endpoint must not throw on empty body.
        var content = new StringContent(string.Empty, Encoding.UTF8, "application/x-www-form-urlencoded");
        var response = await Client.PostAsync("/v1/payments/notify", content);

        // The ITN handler catches errors internally and always returns 200 per PayFast spec.
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Notify_MalformedBody_Returns200()
    {
        // Even malformed body must return 200 (PayFast retries on non-200).
        var content = new StringContent("not=valid&payfast=data", Encoding.UTF8, "application/x-www-form-urlencoded");
        var response = await Client.PostAsync("/v1/payments/notify", content);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    // ── cancel ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Cancel_UnknownPayment_ReturnsNotFound()
    {
        var response = await Client.PostAsync($"/v1/payments/{Guid.NewGuid()}/cancel", null);
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ── order cart ────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetCart_Unauthenticated_Returns401()
    {
        var response = await Client.GetAsync("/v1/orders/cart");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetCart_EmptyCart_ReturnsNullOk()
    {
        var client = await Factory.CreateAuthenticatedClientAsync(
            email: "payment-cart@example.com");

        var response = await client.GetAsync("/v1/orders/cart");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
