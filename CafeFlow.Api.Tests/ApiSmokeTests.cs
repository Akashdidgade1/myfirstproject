using System.Net;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using System.Text.Json;
using CafeFlow.Database;
using CafeFlow.Database.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CafeFlow.Api.Tests;

public class ApiSmokeTests : IClassFixture<WebApplicationFactory<Program>>, IDisposable
{
    private const string TestJwtKey = "CafeFlow-API-tests-only-signing-key-do-not-use-in-production";
    private readonly WebApplicationFactory<Program> _factory;
    private readonly string? _previousJwtKey;

    public ApiSmokeTests(WebApplicationFactory<Program> factory)
    {
        _previousJwtKey = Environment.GetEnvironmentVariable("Jwt__Key");
        Environment.SetEnvironmentVariable("Jwt__Key", TestJwtKey);
        _factory = factory.WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, configuration) =>
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["UseInMemoryDatabase"] = "true",
                    ["InMemoryDatabaseName"] = $"CafeFlowTests-{Guid.NewGuid():N}"
                })));
    }

    public void Dispose() => Environment.SetEnvironmentVariable("Jwt__Key", _previousJwtKey);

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
    public async Task DemoSeed_AddsIndianMenuItemsWithoutReplacingExistingItems()
    {
        using var client = _factory.CreateClient();
        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "owner@cafeflow.local",
            password = "CafeFlow123!"
        });
        var login = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", login.GetProperty("token").GetString());

        var restaurants = await client.GetFromJsonAsync<JsonElement>("/api/restaurants");
        var restaurantId = restaurants.EnumerateArray().Single().GetProperty("id").GetGuid();
        var menu = await client.GetFromJsonAsync<JsonElement>(
            $"/api/restaurants/{restaurantId}/menu");
        var categories = menu.GetProperty("categories").EnumerateArray().ToArray();
        var indianCategory = categories.Single(category =>
            category.GetProperty("name").GetString() == "Indian Favorites");
        var indianItems = indianCategory.GetProperty("items").EnumerateArray().ToArray();
        var indianNames = indianItems.Select(item => item.GetProperty("name").GetString()).ToArray();

        Assert.Equal(6, indianItems.Length);
        Assert.Contains("Masala Chai", indianNames);
        Assert.Contains("Butter Chicken", indianNames);
        Assert.Contains("Cappuccino", categories.SelectMany(category =>
            category.GetProperty("items").EnumerateArray())
            .Select(item => item.GetProperty("name").GetString()));
        Assert.Contains("Club Sandwich", categories.SelectMany(category =>
            category.GetProperty("items").EnumerateArray())
            .Select(item => item.GetProperty("name").GetString()));
    }

    [Fact]
    public async Task ProtectedEndpoint_WithoutToken_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/restaurants");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task MenuManagement_UpdatesAvailabilityAndRestrictsAccess()
    {
        using var client = _factory.CreateClient();
        var ownerLoginResponse = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "owner@cafeflow.local",
            password = "CafeFlow123!"
        });
        var ownerLogin = await ownerLoginResponse.Content.ReadFromJsonAsync<JsonElement>();
        var ownerToken = ownerLogin.GetProperty("token").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ownerToken);

        var restaurants = await client.GetFromJsonAsync<JsonElement>("/api/restaurants");
        var restaurantId = restaurants.EnumerateArray().First().GetProperty("id").GetGuid();
        var managementMenu = await client.GetFromJsonAsync<JsonElement>(
            $"/api/management/menu?restaurantId={restaurantId}");
        var menuItem = managementMenu.GetProperty("categories").EnumerateArray()
            .SelectMany(category => category.GetProperty("items").EnumerateArray())
            .First();
        var menuItemId = menuItem.GetProperty("id").GetGuid();
        var originalAvailability = menuItem.GetProperty("isAvailable").GetBoolean();

        var invalidUpdate = await client.PutAsJsonAsync($"/api/management/menu/items/{menuItemId}", new
        {
            name = menuItem.GetProperty("name").GetString(),
            description = menuItem.GetProperty("description").ValueKind == JsonValueKind.Null
                ? null
                : menuItem.GetProperty("description").GetString(),
            price = -1,
            isAvailable = false,
            preparationTime = menuItem.GetProperty("preparationTime").GetInt32()
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalidUpdate.StatusCode);

        try
        {
            var update = await client.PutAsJsonAsync($"/api/management/menu/items/{menuItemId}", new
            {
                name = menuItem.GetProperty("name").GetString(),
                description = menuItem.GetProperty("description").ValueKind == JsonValueKind.Null
                    ? null
                    : menuItem.GetProperty("description").GetString(),
                price = menuItem.GetProperty("price").GetDecimal(),
                isAvailable = false,
                preparationTime = menuItem.GetProperty("preparationTime").GetInt32()
            });
            Assert.Equal(HttpStatusCode.OK, update.StatusCode);

            var updatedMenu = await client.GetFromJsonAsync<JsonElement>(
                $"/api/management/menu?restaurantId={restaurantId}");
            var updatedItem = updatedMenu.GetProperty("categories").EnumerateArray()
                .SelectMany(category => category.GetProperty("items").EnumerateArray())
                .Single(item => item.GetProperty("id").GetGuid() == menuItemId);
            Assert.False(updatedItem.GetProperty("isAvailable").GetBoolean());

            client.DefaultRequestHeaders.Authorization = null;
            var publicMenu = await client.GetFromJsonAsync<JsonElement>(
                $"/api/restaurants/{restaurantId}/menu");
            Assert.DoesNotContain(publicMenu.GetProperty("categories").EnumerateArray()
                .SelectMany(category => category.GetProperty("items").EnumerateArray()),
                item => item.GetProperty("id").GetGuid() == menuItemId);
        }
        finally
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ownerToken);
            var restore = await client.PutAsJsonAsync($"/api/management/menu/items/{menuItemId}", new
            {
                name = menuItem.GetProperty("name").GetString(),
                description = menuItem.GetProperty("description").ValueKind == JsonValueKind.Null
                    ? null
                    : menuItem.GetProperty("description").GetString(),
                price = menuItem.GetProperty("price").GetDecimal(),
                isAvailable = originalAvailability,
                preparationTime = menuItem.GetProperty("preparationTime").GetInt32()
            });
            Assert.Equal(HttpStatusCode.OK, restore.StatusCode);
        }

        client.DefaultRequestHeaders.Authorization = null;
        var anonymousGet = await client.GetAsync($"/api/management/menu?restaurantId={restaurantId}");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousGet.StatusCode);

        var waiterLoginResponse = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "waiter@cafeflow.local",
            password = "CafeFlow123!"
        });
        var waiterLogin = await waiterLoginResponse.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", waiterLogin.GetProperty("token").GetString());
        var waiterGet = await client.GetAsync($"/api/management/menu?restaurantId={restaurantId}");
        var waiterUpdate = await client.PutAsJsonAsync($"/api/management/menu/items/{menuItemId}", new
        {
            name = menuItem.GetProperty("name").GetString(),
            description = menuItem.GetProperty("description").ValueKind == JsonValueKind.Null
                ? null
                : menuItem.GetProperty("description").GetString(),
            price = menuItem.GetProperty("price").GetDecimal(),
            isAvailable = false,
            preparationTime = menuItem.GetProperty("preparationTime").GetInt32()
        });
        Assert.Equal(HttpStatusCode.Forbidden, waiterGet.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, waiterUpdate.StatusCode);
    }

    [Fact]
    public async Task SessionAndOrderCreation_EnforceRestaurantAndWaiterScope()
    {
        using var client = _factory.CreateClient();
        var ownerLoginResponse = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "owner@cafeflow.local",
            password = "CafeFlow123!"
        });
        var ownerLogin = await ownerLoginResponse.Content.ReadFromJsonAsync<JsonElement>();
        var ownerToken = ownerLogin.GetProperty("token").GetString();
        var ownerId = ownerLogin.GetProperty("user").GetProperty("id").GetGuid();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ownerToken);

        var restaurants = await client.GetFromJsonAsync<JsonElement>("/api/restaurants");
        var restaurantId = restaurants.EnumerateArray().Single().GetProperty("id").GetGuid();
        var tables = await client.GetFromJsonAsync<JsonElement>($"/api/restaurants/{restaurantId}/tables");
        var tableId = tables.EnumerateArray().First().GetProperty("id").GetGuid();
        var waiters = await client.GetFromJsonAsync<JsonElement>($"/api/restaurants/{restaurantId}/waiters");
        var waiterId = waiters.EnumerateArray()
            .First(user => user.GetProperty("role").GetString() == "Waiter")
            .GetProperty("id").GetGuid();
        var menu = await client.GetFromJsonAsync<JsonElement>($"/api/restaurants/{restaurantId}/menu");
        var localMenuItemId = menu.GetProperty("categories").EnumerateArray()
            .SelectMany(category => category.GetProperty("items").EnumerateArray())
            .First().GetProperty("id").GetGuid();

        Guid foreignTableId;
        Guid foreignWaiterId;
        Guid foreignMenuItemId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var foreignRestaurant = new Restaurant
            {
                Name = $"Cross-scope test {Guid.NewGuid():N}",
                Address = "Test address",
                Timezone = "UTC"
            };
            var foreignTable = new Table
            {
                Restaurant = foreignRestaurant,
                TableNumber = 1,
                Capacity = 2,
                Location = "Test"
            };
            var foreignWaiter = new User
            {
                Restaurant = foreignRestaurant,
                Name = "Cross-scope Waiter",
                Email = $"cross-scope-{Guid.NewGuid():N}@cafeflow.test",
                PasswordHash = "not-used",
                Role = UserRole.Waiter
            };
            var foreignStation = new KitchenStation
            {
                Restaurant = foreignRestaurant,
                Name = "Test Kitchen",
                DisplayName = "Test Kitchen"
            };
            var foreignCategory = new MenuCategory
            {
                Restaurant = foreignRestaurant,
                Name = "Test Menu"
            };
            db.AddRange(foreignRestaurant, foreignTable, foreignWaiter, foreignStation, foreignCategory);
            await db.SaveChangesAsync();

            var foreignMenuItem = new MenuItem
            {
                RestaurantId = foreignRestaurant.Id,
                CategoryId = foreignCategory.Id,
                StationId = foreignStation.Id,
                Name = "Cross-scope Test Item",
                Price = 1.00m
            };
            db.MenuItems.Add(foreignMenuItem);
            await db.SaveChangesAsync();

            foreignTableId = foreignTable.Id;
            foreignWaiterId = foreignWaiter.Id;
            foreignMenuItemId = foreignMenuItem.Id;
        }

        var waiterLoginResponse = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "waiter@cafeflow.local",
            password = "CafeFlow123!"
        });
        var waiterLogin = await waiterLoginResponse.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", waiterLogin.GetProperty("token").GetString());

        var assignOtherWaiter = await client.PostAsJsonAsync("/api/sessions", new
        {
            tableId,
            waiterId = ownerId
        });
        Assert.Equal(HttpStatusCode.Forbidden, assignOtherWaiter.StatusCode);

        var openForeignRestaurantTable = await client.PostAsJsonAsync("/api/sessions", new
        {
            tableId = foreignTableId,
            waiterId = foreignWaiterId
        });
        Assert.Equal(HttpStatusCode.Forbidden, openForeignRestaurantTable.StatusCode);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ownerToken);
        var mismatchedWaiter = await client.PostAsJsonAsync("/api/sessions", new
        {
            tableId,
            waiterId = foreignWaiterId
        });
        Assert.Equal(HttpStatusCode.BadRequest, mismatchedWaiter.StatusCode);

        var openSessionResponse = await client.PostAsJsonAsync("/api/sessions", new
        {
            tableId = foreignTableId,
            waiterId = foreignWaiterId
        });
        Assert.Equal(HttpStatusCode.OK, openSessionResponse.StatusCode);
        var foreignSession = await openSessionResponse.Content.ReadFromJsonAsync<JsonElement>();
        var foreignSessionId = foreignSession.GetProperty("id").GetGuid();

        var duplicateSessionResponse = await client.PostAsJsonAsync("/api/sessions", new
        {
            tableId = foreignTableId,
            waiterId = foreignWaiterId
        });
        Assert.Equal(HttpStatusCode.Conflict, duplicateSessionResponse.StatusCode);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", waiterLogin.GetProperty("token").GetString());
        var orderOnForeignSession = await client.PostAsJsonAsync("/api/orders", new
        {
            sessionId = foreignSessionId,
            source = "Waiter",
            items = new[] { new { menuItemId = foreignMenuItemId, quantity = 1 } },
            specialInstructions = (string?)null
        });
        Assert.Equal(HttpStatusCode.Forbidden, orderOnForeignSession.StatusCode);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ownerToken);
        var crossRestaurantMenuItem = await client.PostAsJsonAsync("/api/orders", new
        {
            sessionId = foreignSessionId,
            source = "Waiter",
            items = new[] { new { menuItemId = localMenuItemId, quantity = 1 } },
            specialInstructions = (string?)null
        });
        Assert.Equal(HttpStatusCode.NotFound, crossRestaurantMenuItem.StatusCode);

        var matchingRestaurantMenuItem = await client.PostAsJsonAsync("/api/orders", new
        {
            sessionId = foreignSessionId,
            source = "Waiter",
            items = new[] { new { menuItemId = foreignMenuItemId, quantity = 1 } },
            specialInstructions = (string?)null
        });
        Assert.Equal(HttpStatusCode.OK, matchingRestaurantMenuItem.StatusCode);
    }

    [Fact]
    public async Task NotificationHub_RequiresAuthentication()
    {
        using var client = _factory.CreateClient();
        var path = "/notificationHub/negotiate?negotiateVersion=1";
        var anonymousResponse = await client.PostAsync(path, new StringContent(""));
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousResponse.StatusCode);

        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "owner@cafeflow.local",
            password = "CafeFlow123!"
        });
        var login = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", login.GetProperty("token").GetString());

        var authenticatedResponse = await client.PostAsync(path, new StringContent(""));
        Assert.Equal(HttpStatusCode.OK, authenticatedResponse.StatusCode);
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
        var selectedTable = tables.EnumerateArray().First();
        var tableId = selectedTable.GetProperty("id").GetGuid();
        var tableNumber = selectedTable.GetProperty("tableNumber").GetInt32();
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

        var orderDetailsResponse = await client.GetAsync($"/api/orders/{orderId}");
        Assert.Equal(HttpStatusCode.OK, orderDetailsResponse.StatusCode);
        var orderDetails = await orderDetailsResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(orderId, orderDetails.GetProperty("id").GetGuid());
        Assert.Equal("Submitted", orderDetails.GetProperty("status").GetString());
        var orderItem = orderDetails.GetProperty("items").EnumerateArray().Single();
        Assert.Equal(menuItemId, orderItem.GetProperty("menuItemId").GetGuid());
        Assert.Equal(1, orderItem.GetProperty("quantity").GetInt32());

        var kitchenLoginResponse = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "kitchen@cafeflow.local",
            password = "CafeFlow123!"
        });
        Assert.Equal(HttpStatusCode.OK, kitchenLoginResponse.StatusCode);
        var kitchenLogin = await kitchenLoginResponse.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", kitchenLogin.GetProperty("token").GetString());

        var kitchenTickets = await client.GetFromJsonAsync<JsonElement>("/api/kitchen/tickets");
        var ticket = kitchenTickets.EnumerateArray()
            .Single(item => item.GetProperty("ticketId").GetGuid() == orderId);
        var itemIds = ticket.GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("itemId").GetGuid())
            .ToArray();
        var readyResponse = await client.PutAsJsonAsync($"/api/kitchen/tickets/{orderId}/ready", new
        {
            itemIds,
            markAllReady = false
        });
        Assert.Equal(HttpStatusCode.OK, readyResponse.StatusCode);
        var remainingTickets = await client.GetFromJsonAsync<JsonElement>("/api/kitchen/tickets");
        Assert.DoesNotContain(remainingTickets.EnumerateArray(),
            item => item.GetProperty("ticketId").GetGuid() == orderId);

        var cashierLoginResponse = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "cashier@cafeflow.local",
            password = "CafeFlow123!"
        });
        Assert.Equal(HttpStatusCode.OK, cashierLoginResponse.StatusCode);
        var cashierLogin = await cashierLoginResponse.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", cashierLogin.GetProperty("token").GetString());

        var billableSessions = await client.GetFromJsonAsync<JsonElement>("/api/billing/sessions");
        var billableSession = billableSessions.EnumerateArray()
            .Single(item => item.GetProperty("id").GetGuid() == sessionId);
        Assert.Equal(tableNumber, billableSession.GetProperty("tableNumber").GetInt32());
        Assert.Equal(JsonValueKind.Null, billableSession.GetProperty("invoice").ValueKind);

        var invoiceResponse = await client.PostAsJsonAsync("/api/billing/invoice", new
        {
            sessionId,
            discounts = Array.Empty<object>()
        });
        Assert.Equal(HttpStatusCode.OK, invoiceResponse.StatusCode);
        var invoice = await invoiceResponse.Content.ReadFromJsonAsync<JsonElement>();
        var invoiceId = invoice.GetProperty("invoiceId").GetGuid();
        var total = invoice.GetProperty("total").GetDecimal();
        billableSessions = await client.GetFromJsonAsync<JsonElement>("/api/billing/sessions");
        billableSession = billableSessions.EnumerateArray()
            .Single(item => item.GetProperty("id").GetGuid() == sessionId);
        Assert.Equal(invoiceId, billableSession.GetProperty("invoice").GetProperty("invoiceId").GetGuid());
        Assert.Equal("Generated", billableSession.GetProperty("invoice").GetProperty("status").GetString());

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

    [Fact]
    public async Task QrCustomer_CanOrderRequestBillAndUseRevokedTokenIsDenied()
    {
        using var client = _factory.CreateClient();
        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "owner@cafeflow.local",
            password = "CafeFlow123!"
        });
        var login = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();
        var ownerToken = login.GetProperty("token").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ownerToken);

        var restaurants = await client.GetFromJsonAsync<JsonElement>("/api/restaurants");
        var restaurantId = restaurants.EnumerateArray().First().GetProperty("id").GetGuid();
        var tables = await client.GetFromJsonAsync<JsonElement>($"/api/restaurants/{restaurantId}/tables");
        var table = tables.EnumerateArray().Last();
        var tableId = table.GetProperty("id").GetGuid();
        var waiters = await client.GetFromJsonAsync<JsonElement>($"/api/restaurants/{restaurantId}/waiters");
        var waiterId = waiters.EnumerateArray().First().GetProperty("id").GetGuid();

        var sessionResponse = await client.PostAsJsonAsync("/api/sessions", new { tableId, waiterId });
        Assert.Equal(HttpStatusCode.OK, sessionResponse.StatusCode);
        var session = await sessionResponse.Content.ReadFromJsonAsync<JsonElement>();
        var sessionId = session.GetProperty("id").GetGuid();

        client.DefaultRequestHeaders.Authorization = null;
        var noTokenResponse = await client.GetAsync("/api/qr/menu");
        Assert.Equal(HttpStatusCode.Unauthorized, noTokenResponse.StatusCode);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ownerToken);
        var tokenResponse = await client.PostAsJsonAsync($"/api/qr/tables/{tableId}/session-token", new { });
        Assert.Equal(HttpStatusCode.OK, tokenResponse.StatusCode);
        var tokenResult = await tokenResponse.Content.ReadFromJsonAsync<JsonElement>();
        var qrToken = tokenResult.GetProperty("token").GetString()
            ?? throw new InvalidOperationException("QR token was not returned");

        client.DefaultRequestHeaders.Authorization = null;
        client.DefaultRequestHeaders.Add("X-QR-Token", qrToken);
        var menu = await client.GetFromJsonAsync<JsonElement>("/api/qr/menu");
        Assert.Equal(table.GetProperty("tableNumber").GetInt32(), menu.GetProperty("tableNumber").GetInt32());
        var menuItem = menu.GetProperty("categories").EnumerateArray()
            .First().GetProperty("items").EnumerateArray().First();
        var menuItemId = menuItem.GetProperty("id").GetGuid();
        var menuItemPrice = menuItem.GetProperty("price").GetDecimal();

        var orderResponse = await client.PostAsJsonAsync("/api/qr/orders", new
        {
            items = new[] { new { menuItemId, quantity = 2, specialInstructions = "No sugar" } },
            specialInstructions = (string?)null
        });
        Assert.Equal(HttpStatusCode.OK, orderResponse.StatusCode);
        var order = await orderResponse.Content.ReadFromJsonAsync<JsonElement>();
        var orderId = order.GetProperty("id").GetGuid();
        Assert.Equal("Submitted", order.GetProperty("status").GetString());
        Assert.Equal(menuItemPrice * 2, order.GetProperty("subtotal").GetDecimal());

        var orderStatus = await client.GetFromJsonAsync<JsonElement>($"/api/qr/orders/{orderId}");
        Assert.Equal("Submitted", orderStatus.GetProperty("status").GetString());
        var qrSession = await client.GetFromJsonAsync<JsonElement>("/api/qr/session");
        Assert.Equal("Occupied", qrSession.GetProperty("status").GetString());
        Assert.Single(qrSession.GetProperty("orders").EnumerateArray());

        var billRequest = await client.PostAsJsonAsync("/api/qr/bill-request", new { });
        Assert.Equal(HttpStatusCode.OK, billRequest.StatusCode);
        Assert.Equal("BillingRequested",
            (await billRequest.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetString());
        qrSession = await client.GetFromJsonAsync<JsonElement>("/api/qr/session");
        Assert.Equal("BillingRequested", qrSession.GetProperty("status").GetString());

        client.DefaultRequestHeaders.Remove("X-QR-Token");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ownerToken);
        var invoiceResponse = await client.PostAsJsonAsync("/api/billing/invoice", new
        {
            sessionId,
            discounts = Array.Empty<object>()
        });
        Assert.Equal(HttpStatusCode.OK, invoiceResponse.StatusCode);
        var invoice = await invoiceResponse.Content.ReadFromJsonAsync<JsonElement>();
        var paymentResponse = await client.PostAsJsonAsync("/api/payments", new
        {
            invoiceId = invoice.GetProperty("invoiceId").GetGuid(),
            method = "Cash",
            amount = invoice.GetProperty("total").GetDecimal(),
            referenceNumber = (string?)null,
            cardLastFour = (string?)null,
            upiTransactionId = (string?)null
        });
        Assert.Equal(HttpStatusCode.OK, paymentResponse.StatusCode);

        var closeResponse = await client.PutAsJsonAsync($"/api/sessions/{sessionId}/close", new { });
        Assert.Equal(HttpStatusCode.OK, closeResponse.StatusCode);
        client.DefaultRequestHeaders.Authorization = null;
        client.DefaultRequestHeaders.Add("X-QR-Token", qrToken);
        var revokedTokenResponse = await client.GetAsync("/api/qr/menu");
        Assert.Equal(HttpStatusCode.Unauthorized, revokedTokenResponse.StatusCode);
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
