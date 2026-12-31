using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Collections.Concurrent;
using System.Text.Json.Serialization;
using CafeFlow.Database;
using CafeFlow.Database.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDatabaseServices(builder.Configuration);
builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
});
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
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(accessToken) &&
                    context.HttpContext.Request.Path.StartsWithSegments("/notificationHub"))
                {
                    context.Token = accessToken;
                }

                return Task.CompletedTask;
            }
        };
    });
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("OwnerOnly", policy => policy.RequireRole("Owner"));
    options.AddPolicy("ManagerOrOwner", policy => policy.RequireRole("Owner", "Manager"));
    options.AddPolicy("Operations", policy => policy.RequireRole("Owner", "Manager", "Waiter", "Kitchen", "Cashier"));
});
var allowedOrigins = builder.Configuration
    .GetSection("AllowedOrigins")
    .GetChildren()
    .Select(section => section.Value)
    .Where(value => !string.IsNullOrWhiteSpace(value))
    .SelectMany(value => value!.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
    .Select(origin => origin.TrimEnd('/'))
    .Where(origin => !string.IsNullOrWhiteSpace(origin))
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();

if (allowedOrigins.Contains("*"))
    throw new InvalidOperationException("Wildcard origin '*' cannot be used with AllowCredentials. Configure explicit origins under AllowedOrigins.");

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        if (allowedOrigins.Length == 0)
            return;

        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

var app = builder.Build();

app.UseCors();
app.UseSwagger();
app.UseSwaggerUI();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHub<NotificationHub>("/notificationHub");

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    if (db.Database.IsInMemory())
    {
        await db.Database.EnsureCreatedAsync();
    }

    await SeedAsync(db);
}

app.Run();

static async Task SeedAsync(ApplicationDbContext db)
{
    var restaurant = await db.Restaurants.FirstOrDefaultAsync(r => r.Name == "CafeFlow Demo");
    if (restaurant is null)
    {
        if (await db.Restaurants.AnyAsync()) return;

        restaurant = new Restaurant { Name = "CafeFlow Demo", Address = "1 Main Street", Timezone = "UTC" };
        db.Restaurants.Add(restaurant);
        var hasher = new PasswordHasher<User>();
        var owner = new User { Restaurant = restaurant, Name = "Demo Owner", Email = "owner@cafeflow.local", Role = UserRole.Owner };
        owner.PasswordHash = hasher.HashPassword(owner, "CafeFlow123!");
        db.Users.Add(owner);
        var waiter = new User { Restaurant = restaurant, Name = "Demo Waiter", Email = "waiter@cafeflow.local", Role = UserRole.Waiter };
        waiter.PasswordHash = hasher.HashPassword(waiter, "CafeFlow123!");
        db.Users.Add(waiter);
        var kitchen = new User { Restaurant = restaurant, Name = "Demo Kitchen", Email = "kitchen@cafeflow.local", Role = UserRole.Kitchen };
        kitchen.PasswordHash = hasher.HashPassword(kitchen, "CafeFlow123!");
        db.Users.Add(kitchen);
        var cashier = new User { Restaurant = restaurant, Name = "Demo Cashier", Email = "cashier@cafeflow.local", Role = UserRole.Cashier };
        cashier.PasswordHash = hasher.HashPassword(cashier, "CafeFlow123!");
        db.Users.Add(cashier);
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

    await SeedIndianMenuAsync(db, restaurant);
}

static async Task SeedIndianMenuAsync(ApplicationDbContext db, Restaurant restaurant)
{
    var station = await db.KitchenStations
        .Where(s => s.RestaurantId == restaurant.Id && s.IsActive)
        .OrderBy(s => s.SortOrder)
        .FirstOrDefaultAsync();
    if (station is null)
    {
        station = new KitchenStation
        {
            RestaurantId = restaurant.Id,
            Name = "Indian Kitchen",
            DisplayName = "Indian Kitchen"
        };
        db.KitchenStations.Add(station);
        await db.SaveChangesAsync();
    }

    var category = await db.MenuCategories
        .FirstOrDefaultAsync(c => c.RestaurantId == restaurant.Id && c.Name == "Indian Favorites");
    if (category is null)
    {
        category = new MenuCategory
        {
            RestaurantId = restaurant.Id,
            Name = "Indian Favorites",
            Description = "Popular Indian snacks, mains, breads, and tea",
            SortOrder = 2
        };
        db.MenuCategories.Add(category);
        await db.SaveChangesAsync();
    }

    var menuItems = new[]
    {
        (Name: "Masala Chai", Description: "Indian black tea simmered with milk and warming spices.", Price: 2.50m, PreparationTime: 5),
        (Name: "Vegetable Samosa (2 pcs)", Description: "Crisp pastry filled with spiced potato and peas.", Price: 4.00m, PreparationTime: 8),
        (Name: "Paneer Tikka", Description: "Yogurt-marinated paneer and peppers, grilled with spices.", Price: 9.50m, PreparationTime: 15),
        (Name: "Vegetable Biryani", Description: "Fragrant basmati rice layered with vegetables and biryani spices.", Price: 11.00m, PreparationTime: 18),
        (Name: "Butter Chicken", Description: "Tandoori chicken in a creamy tomato and butter sauce.", Price: 14.00m, PreparationTime: 20),
        (Name: "Garlic Naan", Description: "Soft tandoor-baked flatbread finished with garlic.", Price: 3.00m, PreparationTime: 7)
    };

    foreach (var item in menuItems)
    {
        if (await db.MenuItems.AnyAsync(existing =>
                existing.RestaurantId == restaurant.Id && existing.Name == item.Name))
            continue;

        db.MenuItems.Add(new MenuItem
        {
            RestaurantId = restaurant.Id,
            CategoryId = category.Id,
            StationId = station.Id,
            Name = item.Name,
            Description = item.Description,
            Price = item.Price,
            PreparationTime = item.PreparationTime
        });
    }

    await db.SaveChangesAsync();
}

[Authorize]
public sealed class NotificationHub : Hub
{
    public override async Task OnConnectedAsync()
    {
        var restaurantId = Context.User?.FindFirst("restaurantId")?.Value;
        if (!string.IsNullOrEmpty(restaurantId))
            await Groups.AddToGroupAsync(Context.ConnectionId, $"restaurant:{restaurantId}");

        await base.OnConnectedAsync();
    }
}
public static class CafeFlowSequences
{
    private static readonly SemaphoreSlim OrderLock = new(1, 1);
    private static readonly SemaphoreSlim InvoiceLock = new(1, 1);
    private static readonly SemaphoreSlim PaymentLock = new(1, 1);

    public static Task<string> NextOrderNumber(ApplicationDbContext db) =>
        NextNumber(db, "ORD", OrderLock, db.Orders.Select(order => order.OrderNumber));

    public static Task<string> NextInvoiceNumber(ApplicationDbContext db) =>
        NextNumber(db, "INV", InvoiceLock, db.Invoices.Select(invoice => invoice.InvoiceNumber));

    public static Task<string> NextPaymentNumber(ApplicationDbContext db) =>
        NextNumber(db, "PAY", PaymentLock, db.Payments.Select(payment => payment.PaymentNumber));

    private static async Task<string> NextNumber(
        ApplicationDbContext db,
        string prefix,
        SemaphoreSlim gate,
        IQueryable<string> numbers)
    {
        await gate.WaitAsync();
        try
        {
            var datePrefix = $"{prefix}-{DateTime.UtcNow:yyyyMMdd}-";
            var existing = await numbers
                .Where(number => number.StartsWith(datePrefix))
                .ToListAsync();
            var next = existing
                .Select(number => number.Length > datePrefix.Length &&
                                  int.TryParse(number.Substring(datePrefix.Length), out var value)
                    ? value
                    : 0)
                .DefaultIfEmpty(0)
                .Max() + 1;
            return $"{datePrefix}{next:D4}";
        }
        finally
        {
            gate.Release();
        }
    }
}

public static class CafeFlowConcurrency
{
    private static readonly ConcurrentDictionary<Guid, SemaphoreSlim> InvoiceLocks = new();
    private static readonly ConcurrentDictionary<Guid, SemaphoreSlim> SessionLocks = new();

    public static SemaphoreSlim ForInvoice(Guid invoiceId) =>
        InvoiceLocks.GetOrAdd(invoiceId, _ => new SemaphoreSlim(1, 1));

    public static SemaphoreSlim ForSession(Guid sessionId) =>
        SessionLocks.GetOrAdd(sessionId, _ => new SemaphoreSlim(1, 1));
}
public sealed record LoginRequest(string Email, string Password);
public sealed record CreateSessionRequest(Guid TableId, Guid WaiterId);
public sealed record OrderItemRequest(Guid MenuItemId, int Quantity, string? SpecialInstructions);
public sealed record CreateOrderRequest(Guid SessionId, OrderSource Source, List<OrderItemRequest> Items, string? SpecialInstructions);
public sealed record ReadyRequest(List<Guid> ItemIds, bool MarkAllReady);
public sealed record DiscountRequest(string Code, decimal Amount);
public sealed record CreateInvoiceRequest(Guid SessionId, List<DiscountRequest> Discounts);
public sealed record CreatePaymentRequest(Guid InvoiceId, PaymentMethod Method, decimal Amount, string? ReferenceNumber, string? CardLastFour, string? UpiTransactionId);
public sealed record CreateRefundRequest(decimal Amount, string Reason);
public sealed record CancelOrderRequest(string Reason);

public partial class Program;
