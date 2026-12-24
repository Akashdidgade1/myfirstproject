using System.Net;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace CafeFlow.Api.Tests;

public class ApiSmokeTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public ApiSmokeTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(_ => { });
    }

    [Fact]
    public async Task Login_WithValidDemoCredentials_Succeeds()
    {
        using var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "owner@cafeflow.local",
            password = "CafeFlow123!"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<LoginResult>();
        Assert.False(string.IsNullOrWhiteSpace(body?.Token));
        Assert.Equal("Owner", body?.User?.Role);
    }

    [Fact]
    public async Task Login_WithInvalidCredentials_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "owner@cafeflow.local",
            password = "wrong-password"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithoutToken_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/restaurants");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CoreWorkflow_FromSessionThroughPaidSession_Succeeds()
    {
        using var client = _factory.CreateClient();
        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "owner@cafeflow.local",
            password = "CafeFlow123!"
        });
        var login = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();
        var token = login.GetProperty("token").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var restaurants = await client.GetFromJsonAsync<JsonElement>("/api/restaurants");
        var restaurantId = restaurants.EnumerateArray().First().GetProperty("id").GetGuid();
        var tables = await client.GetFromJsonAsync<JsonElement>($"/api/restaurants/{restaurantId}/tables");
        var tableId = tables.EnumerateArray().First().GetProperty("id").GetGuid();
        var waiters = await client.GetFromJsonAsync<JsonElement>($"/api/restaurants/{restaurantId}/waiters");
        var waiterId = waiters.EnumerateArray().First().GetProperty("id").GetGuid();
        var menu = await client.GetFromJsonAsync<JsonElement>($"/api/restaurants/{restaurantId}/menu");
        var menuItemId = menu.GetProperty("categories").EnumerateArray()
            .First().GetProperty("items").EnumerateArray().First().GetProperty("id").GetGuid();

        var sessionResponse = await client.PostAsJsonAsync("/api/sessions", new { tableId, waiterId });
        Assert.Equal(HttpStatusCode.OK, sessionResponse.StatusCode);
        var session = await sessionResponse.Content.ReadFromJsonAsync<JsonElement>();
        var sessionId = session.GetProperty("id").GetGuid();

        var orderResponse = await client.PostAsJsonAsync("/api/orders", new
        {
            sessionId,
            source = "Waiter",
            items = new[] { new { menuItemId, quantity = 1, specialInstructions = (string?)null } },
            specialInstructions = (string?)null
        });
        Assert.True(orderResponse.StatusCode == HttpStatusCode.OK,
            await orderResponse.Content.ReadAsStringAsync());
        var order = await orderResponse.Content.ReadFromJsonAsync<JsonElement>();
        var orderId = order.GetProperty("id").GetGuid();

        var submitResponse = await client.PutAsJsonAsync($"/api/orders/{orderId}/submit", new { });
        Assert.Equal(HttpStatusCode.OK, submitResponse.StatusCode);

        var invoiceResponse = await client.PostAsJsonAsync("/api/billing/invoice", new
        {
            sessionId,
            discounts = Array.Empty<object>()
        });
        Assert.Equal(HttpStatusCode.OK, invoiceResponse.StatusCode);
        var invoice = await invoiceResponse.Content.ReadFromJsonAsync<JsonElement>();
        var invoiceId = invoice.GetProperty("invoiceId").GetGuid();
        var total = invoice.GetProperty("total").GetDecimal();

        var paymentResponse = await client.PostAsJsonAsync("/api/payments", new
        {
            invoiceId,
            method = "Cash",
            amount = total,
            referenceNumber = (string?)null,
            cardLastFour = (string?)null,
            upiTransactionId = (string?)null
        });
        Assert.Equal(HttpStatusCode.OK, paymentResponse.StatusCode);

        var closeResponse = await client.PutAsJsonAsync($"/api/sessions/{sessionId}/close", new { });
        Assert.Equal(HttpStatusCode.OK, closeResponse.StatusCode);
    }

    private sealed class LoginResult
    {
        public string Token { get; set; } = "";
        public LoginUser? User { get; set; }
    }

    private sealed class LoginUser
    {
        public string Role { get; set; } = "";
    }
}
