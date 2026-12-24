using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using CafeFlow.Database;
using CafeFlow.Database.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDatabaseServices(builder.Configuration);
builder.Services.AddSignalR();
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "CafeFlow API", Version = "v1" });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        In = ParameterLocation.Header,
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        [new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } }] = Array.Empty<string>()
    });
});

var jwtKey = builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("Jwt:Key is required");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy
        .WithOrigins("http://localhost:4200")
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials());
});

var app = builder.Build();

app.UseCors();
app.UseSwagger();
app.UseSwaggerUI();
app.UseAuthentication();
app.UseAuthorization();

app.MapHub<NotificationHub>("/notificationHub");

var auth = app.MapGroup("/api/auth");
auth.MapPost("/login", async (LoginRequest request, ApplicationDbContext db, IConfiguration config) =>
{
    var user = await db.Users.FirstOrDefaultAsync(u => u.Email == request.Email && u.IsActive);
    if (user is null)
        return Results.Json(new { error = new { code = "AUTH_001", message = "Invalid credentials" } }, statusCode: 401);

    var passwordMatches = new PasswordHasher<User>().VerifyHashedPassword(user, user.PasswordHash, request.Password)
        != PasswordVerificationResult.Failed;
    if (!passwordMatches)
        return Results.Json(new { error = new { code = "AUTH_001", message = "Invalid credentials" } }, statusCode: 401);

    user.LastLoginAt = DateTime.UtcNow;
    await db.SaveChangesAsync();
    var expires = DateTime.UtcNow.AddMinutes(config.GetValue("Jwt:ExpiresInMinutes", 60));
    var claims = new[]
    {
        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new Claim(ClaimTypes.Name, user.Name),
        new Claim(ClaimTypes.Email, user.Email ?? ""),
        new Claim(ClaimTypes.Role, user.Role.ToString()),
        new Claim("restaurantId", user.RestaurantId.ToString())
    };
    var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
    var token = new JwtSecurityToken(
        config["Jwt:Issuer"],
        config["Jwt:Audience"],
        claims,
        expires: expires,
        signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

    return Results.Ok(new
    {
        token = new JwtSecurityTokenHandler().WriteToken(token),
        expiresAt = expires,
        user = new { id = user.Id, name = user.Name, role = user.Role.ToString() }
    });
}).AllowAnonymous();

var api = app.MapGroup("/api").RequireAuthorization();

api.MapGet("/restaurants", async (ApplicationDbContext db) =>
    Results.Ok(await db.Restaurants.ToListAsync()));

api.MapGet("/restaurants/{id:guid}", async (Guid id, ApplicationDbContext db) =>
    await db.Restaurants.FindAsync(id) is { } restaurant ? Results.Ok(restaurant) : Results.NotFound());

api.MapGet("/restaurants/{restaurantId:guid}/waiters", async (Guid restaurantId, ApplicationDbContext db) =>
    Results.Ok(await db.Users
        .Where(u => u.RestaurantId == restaurantId && u.IsActive && (u.Role == UserRole.Waiter || u.Role == UserRole.Owner))
        .Select(u => new { u.Id, u.Name, role = u.Role.ToString() })
        .ToListAsync()));

api.MapGet("/restaurants/{restaurantId:guid}/tables", async (Guid restaurantId, ApplicationDbContext db) =>
    Results.Ok(await db.Tables.Where(t => t.RestaurantId == restaurantId).OrderBy(t => t.TableNumber).ToListAsync()));

api.MapGet("/tables/{id:guid}", async (Guid id, ApplicationDbContext db) =>
    await db.Tables.FindAsync(id) is { } table ? Results.Ok(table) : Results.NotFound());

api.MapPost("/sessions", async (CreateSessionRequest request, ApplicationDbContext db, IHubContext<NotificationHub> hub) =>
{
    var table = await db.Tables.FindAsync(request.TableId);
    var waiter = await db.Users.FindAsync(request.WaiterId);
    if (table is null || waiter is null)
        return Results.Json(new { error = new { code = "NOT_FOUND_001", message = "Table or waiter not found" } }, statusCode: 404);
    if (await db.DiningSessions.AnyAsync(s => s.TableId == table.Id && s.Status != SessionStatus.Closed))
        return Results.Json(new { error = new { code = "CONFLICT_001", message = "Table already has an active session" } }, statusCode: 409);

    var session = new DiningSession
    {
        RestaurantId = table.RestaurantId,
        TableId = table.Id,
        WaiterId = waiter.Id,
        Status = SessionStatus.Occupied
    };
    table.Status = TableStatus.Occupied;
    db.DiningSessions.Add(session);
    await db.SaveChangesAsync();
    await hub.Clients.All.SendAsync("TableStatusChanged", new
    {
        tableId = table.Id,
        tableNumber = table.TableNumber,
        oldStatus = "Available",
        newStatus = "Occupied",
        timestamp = DateTime.UtcNow
    });
    return Results.Ok(new { id = session.Id, tableId = session.TableId, waiterId = session.WaiterId, status = session.Status.ToString(), startedAt = session.StartedAt });
});

api.MapGet("/sessions/{id:guid}", async (Guid id, ApplicationDbContext db) =>
    await db.DiningSessions.FindAsync(id) is { } session ? Results.Ok(session) : Results.NotFound());

api.MapPut("/sessions/{id:guid}/close", async (Guid id, ApplicationDbContext db) =>
{
    var session = await db.DiningSessions.Include(s => s.Table).Include(s => s.Invoices).FirstOrDefaultAsync(s => s.Id == id);
    if (session is null) return Results.NotFound();
    if (!session.Invoices.Any(i => i.Status == "Paid"))
        return Results.Json(new { error = new { code = "BUSINESS_007", message = "Session can only close after payment is complete" } }, statusCode: 422);
    session.Status = SessionStatus.Closed;
    session.ClosedAt = DateTime.UtcNow;
    session.Table.Status = TableStatus.Available;
    await db.SaveChangesAsync();
    return Results.Ok(new { success = true, sessionId = session.Id });
});

api.MapGet("/restaurants/{restaurantId:guid}/menu", async (Guid restaurantId, ApplicationDbContext db) =>
{
    var categories = await db.MenuCategories
        .Where(c => c.RestaurantId == restaurantId && c.IsActive)
        .Include(c => c.Items.Where(i => i.IsAvailable))
        .OrderBy(c => c.SortOrder)
        .ToListAsync();
    return Results.Ok(new
    {
        categories = categories.Select(c => new
        {
            c.Id,
            c.Name,
            c.Description,
            items = c.Items.Select(i => new { i.Id, i.Name, i.Description, i.Price, i.ImageUrl, i.IsAvailable, i.PreparationTime })
        })
    });
});

api.MapPost("/orders", async (CreateOrderRequest request, ClaimsPrincipal principal, ApplicationDbContext db, IHubContext<NotificationHub> hub) =>
{
    var session = await db.DiningSessions.Include(s => s.Table).FirstOrDefaultAsync(s => s.Id == request.SessionId);
    if (session is null || session.Status != SessionStatus.Occupied)
        return Results.Json(new { error = new { code = "BUSINESS_001", message = "Dining session is not active" } }, statusCode: 422);
    if (request.Items.Count == 0)
        return Results.Json(new { error = new { code = "VALIDATION_001", message = "Order must contain at least one item" } }, statusCode: 400);

    var creatorId = Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);
    var order = new Order
    {
        OrderNumber = $"ORD-{DateTime.UtcNow:yyyyMMdd}-{Interlocked.Increment(ref CafeFlowSequences.Order):D4}",
        RestaurantId = session.RestaurantId,
        SessionId = session.Id,
        CreatedById = creatorId,
        Source = request.Source,
        Status = OrderStatus.Draft,
        SpecialInstructions = request.SpecialInstructions
    };
    foreach (var itemRequest in request.Items)
    {
        var menuItem = await db.MenuItems.Include(m => m.Station).FirstOrDefaultAsync(m => m.Id == itemRequest.MenuItemId);
        if (menuItem is null || !menuItem.IsAvailable)
            return Results.Json(new { error = new { code = "NOT_FOUND_001", message = "Menu item unavailable" } }, statusCode: 404);
        if (itemRequest.Quantity < 1)
            return Results.Json(new { error = new { code = "VALIDATION_001", message = "Quantity must be at least one" } }, statusCode: 400);
        var item = new OrderItem
        {
            MenuItemId = menuItem.Id,
            StationId = menuItem.StationId,
            Quantity = itemRequest.Quantity,
            UnitPrice = menuItem.Price,
            TotalPrice = menuItem.Price * itemRequest.Quantity,
            SpecialInstructions = itemRequest.SpecialInstructions
        };
        order.Items.Add(item);
    }
    order.Subtotal = order.Items.Sum(i => i.TotalPrice);
    order.TaxTotal = Math.Round(order.Subtotal * 0.05m, 2);
    order.Total = order.Subtotal + order.TaxTotal - order.DiscountTotal;
    db.Orders.Add(order);
    await db.SaveChangesAsync();
    await hub.Clients.All.SendAsync("OrderCreated", new
    {
        orderId = order.Id,
        orderNumber = order.OrderNumber,
        sessionId = order.SessionId,
        tableId = session.TableId,
        items = order.Items.Select(i => new { itemId = i.Id, menuItemId = i.MenuItemId, quantity = i.Quantity, stationId = i.StationId }),
        timestamp = DateTime.UtcNow
    });
    return Results.Ok(new { id = order.Id, orderNumber = order.OrderNumber, sessionId = order.SessionId, source = order.Source.ToString(), status = order.Status.ToString(), subtotal = order.Subtotal, taxTotal = order.TaxTotal, total = order.Total });
});

api.MapGet("/orders/{id:guid}", async (Guid id, ApplicationDbContext db) =>
{
    var order = await db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id);
    return order is null ? Results.NotFound() : Results.Ok(order);
});

api.MapPut("/orders/{id:guid}/submit", async (Guid id, ApplicationDbContext db) =>
{
    var order = await db.Orders.FindAsync(id);
    if (order is null) return Results.NotFound();
    if (order.Status != OrderStatus.Draft) return Results.Json(new { error = new { code = "BUSINESS_005", message = "Only draft orders can be submitted" } }, statusCode: 422);
    order.Status = OrderStatus.Submitted;
    await db.SaveChangesAsync();
    return Results.Ok(new { success = true, orderId = order.Id });
});

api.MapGet("/kitchen/tickets", async (ApplicationDbContext db) =>
{
    var tickets = await db.OrderItems
        .Include(i => i.Order)
        .Where(i => i.Order.Status == OrderStatus.Submitted || i.Order.Status == OrderStatus.Accepted || i.Order.Status == OrderStatus.Preparing)
        .ToListAsync();
    var grouped = tickets.GroupBy(i => i.StationId).Select(g => new
    {
        ticketId = g.Min(i => i.OrderId),
        stationId = g.Key,
        receivedAt = g.Min(i => i.CreatedAt),
        items = g.Select(i => new { itemId = i.Id, i.MenuItemId, i.Quantity, i.SpecialInstructions, status = i.Status.ToString() })
    });
    return Results.Ok(grouped);
});

api.MapPut("/kitchen/tickets/{id:guid}/ready", async (Guid id, ReadyRequest request, ApplicationDbContext db, IHubContext<NotificationHub> hub) =>
{
    var items = await db.OrderItems.Include(i => i.Order).Where(i => i.OrderId == id && (request.MarkAllReady || request.ItemIds.Contains(i.Id))).ToListAsync();
    if (items.Count == 0) return Results.NotFound();
    foreach (var item in items) item.Status = KitchenItemStatus.Ready;
    if (items.All(i => i.Status == KitchenItemStatus.Ready))
    {
        var order = items.First().Order;
        order.Status = OrderStatus.Ready;
    }
    await db.SaveChangesAsync();
    await hub.Clients.All.SendAsync("ItemReady", new { orderId = id, itemIds = items.Select(i => i.Id), timestamp = DateTime.UtcNow });
    return Results.Ok(new { success = true, orderId = id });
});

api.MapPost("/billing/invoice", async (CreateInvoiceRequest request, ClaimsPrincipal principal, ApplicationDbContext db) =>
{
    var session = await db.DiningSessions.Include(s => s.Orders).ThenInclude(o => o.Items).FirstOrDefaultAsync(s => s.Id == request.SessionId);
    if (session is null) return Results.NotFound();
    if (!session.Orders.Any(o => o.Status != OrderStatus.Cancelled))
        return Results.Json(new { error = new { code = "BUSINESS_013", message = "Session has no billable orders" } }, statusCode: 422);
    if (await db.Invoices.AnyAsync(i => i.SessionId == session.Id))
        return Results.Json(new { error = new { code = "CONFLICT_001", message = "Invoice already exists for this session" } }, statusCode: 409);

    var subtotal = session.Orders.Where(o => o.Status != OrderStatus.Cancelled).Sum(o => o.Subtotal);
    var tax = session.Orders.Where(o => o.Status != OrderStatus.Cancelled).Sum(o => o.TaxTotal);
    var discount = request.Discounts.Sum(d => d.Amount);
    if (discount > subtotal)
        return Results.Json(new { error = new { code = "BUSINESS_018", message = "Discount cannot exceed subtotal" } }, statusCode: 422);
    var invoice = new Invoice
    {
        SessionId = session.Id,
        InvoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMdd}-{Interlocked.Increment(ref CafeFlowSequences.Invoice):D4}",
        Subtotal = subtotal,
        TaxTotal = tax,
        DiscountTotal = discount,
        Total = subtotal + tax - discount,
        Status = "Generated",
        GeneratedById = Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!)
    };
    session.Status = SessionStatus.BillingRequested;
    db.Invoices.Add(invoice);
    await db.SaveChangesAsync();
    return Results.Ok(new { invoiceId = invoice.Id, invoiceNumber = invoice.InvoiceNumber, invoice.Subtotal, invoice.TaxTotal, invoice.DiscountTotal, invoice.Total });
});

api.MapPost("/payments", async (CreatePaymentRequest request, ClaimsPrincipal principal, ApplicationDbContext db) =>
{
    var invoice = await db.Invoices.FindAsync(request.InvoiceId);
    if (invoice is null) return Results.NotFound();
    var paid = await db.Payments.Where(p => p.InvoiceId == invoice.Id && p.Status == PaymentStatus.Completed).SumAsync(p => p.Amount);
    if (paid + request.Amount > invoice.Total)
        return Results.Json(new { error = new { code = "BUSINESS_008", message = "Payment amount exceeds invoice balance" } }, statusCode: 422);

    var payment = new Payment
    {
        InvoiceId = invoice.Id,
        PaymentNumber = $"PAY-{DateTime.UtcNow:yyyyMMdd}-{Interlocked.Increment(ref CafeFlowSequences.Payment):D4}",
        Method = request.Method,
        Status = PaymentStatus.Completed,
        Amount = request.Amount,
        ReferenceNumber = request.ReferenceNumber,
        CardLastFour = request.CardLastFour,
        UpiTransactionId = request.UpiTransactionId,
        ProcessedById = Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!),
        VerifiedAt = DateTime.UtcNow,
        VerifiedById = Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!)
    };
    db.Payments.Add(payment);
    await db.SaveChangesAsync();

    var totalPaid = await db.Payments.Where(p => p.InvoiceId == invoice.Id && p.Status == PaymentStatus.Completed).SumAsync(p => p.Amount);
    if (totalPaid >= invoice.Total)
    {
        invoice.Status = "Paid";
        var session = await db.DiningSessions.FindAsync(invoice.SessionId);
        if (session is not null) session.Status = SessionStatus.PaymentPending;
        await db.SaveChangesAsync();
    }
    return Results.Ok(new { paymentId = payment.Id, paymentNumber = payment.PaymentNumber, status = payment.Status.ToString(), amount = payment.Amount });
});

api.MapGet("/reports/daily-sales", async (DateOnly? date, ApplicationDbContext db) =>
{
    var reportDate = date ?? DateOnly.FromDateTime(DateTime.UtcNow);
    var start = reportDate.ToDateTime(TimeOnly.MinValue);
    var end = start.AddDays(1);
    var payments = await db.Payments.Where(p => p.ProcessedAt >= start && p.ProcessedAt < end && p.Status == PaymentStatus.Completed).ToListAsync();
    return Results.Ok(new
    {
        date = reportDate,
        totalSales = payments.Sum(p => p.Amount),
        totalOrders = payments.Count,
        averageOrderValue = payments.Count == 0 ? 0 : payments.Average(p => p.Amount),
        paymentBreakdown = payments.GroupBy(p => p.Method).Select(g => new { method = g.Key.ToString(), amount = g.Sum(p => p.Amount), count = g.Count() })
    });
});

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.EnsureCreatedAsync();
    await SeedAsync(db);
}

app.Run();

static async Task SeedAsync(ApplicationDbContext db)
{
    if (await db.Restaurants.AnyAsync()) return;
    var restaurant = new Restaurant { Name = "CafeFlow Demo", Address = "1 Main Street", Timezone = "UTC" };
    db.Restaurants.Add(restaurant);
    var hasher = new PasswordHasher<User>();
    var owner = new User { Restaurant = restaurant, Name = "Demo Owner", Email = "owner@cafeflow.local", Role = UserRole.Owner };
    owner.PasswordHash = hasher.HashPassword(owner, "CafeFlow123!");
    db.Users.Add(owner);
    var waiter = new User { Restaurant = restaurant, Name = "Demo Waiter", Email = "waiter@cafeflow.local", Role = UserRole.Waiter };
    waiter.PasswordHash = hasher.HashPassword(waiter, "CafeFlow123!");
    db.Users.Add(waiter);
    var station = new KitchenStation { Restaurant = restaurant, Name = "Hot Kitchen", DisplayName = "Hot Kitchen" };
    db.KitchenStations.Add(station);
    var category = new MenuCategory { Restaurant = restaurant, Name = "Coffee", SortOrder = 1 };
    db.MenuCategories.Add(category);
    for (var number = 1; number <= 6; number++)
        db.Tables.Add(new Table { Restaurant = restaurant, TableNumber = number, Capacity = number % 2 == 0 ? 4 : 2, Location = "Main Hall" });
    await db.SaveChangesAsync();
    db.MenuItems.Add(new MenuItem { RestaurantId = restaurant.Id, CategoryId = category.Id, StationId = station.Id, Name = "Cappuccino", Description = "Espresso with steamed milk", Price = 4.50m, PreparationTime = 5 });
    db.MenuItems.Add(new MenuItem { RestaurantId = restaurant.Id, CategoryId = category.Id, StationId = station.Id, Name = "Club Sandwich", Description = "Toasted sandwich", Price = 8.50m, PreparationTime = 10 });
    await db.SaveChangesAsync();
}

public sealed class NotificationHub : Hub;
public static class CafeFlowSequences
{
    public static int Order;
    public static int Invoice;
    public static int Payment;
}
public sealed record LoginRequest(string Email, string Password);
public sealed record CreateSessionRequest(Guid TableId, Guid WaiterId);
public sealed record OrderItemRequest(Guid MenuItemId, int Quantity, string? SpecialInstructions);
public sealed record CreateOrderRequest(Guid SessionId, OrderSource Source, List<OrderItemRequest> Items, string? SpecialInstructions);
public sealed record ReadyRequest(List<Guid> ItemIds, bool MarkAllReady);
public sealed record DiscountRequest(string Code, decimal Amount);
public sealed record CreateInvoiceRequest(Guid SessionId, List<DiscountRequest> Discounts);
public sealed record CreatePaymentRequest(Guid InvoiceId, PaymentMethod Method, decimal Amount, string? ReferenceNumber, string? CardLastFour, string? UpiTransactionId);

public partial class Program;
