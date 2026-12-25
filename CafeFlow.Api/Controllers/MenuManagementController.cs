using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using CafeFlow.Database;
using CafeFlow.Database.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace CafeFlow.Api.Controllers;

[ApiController]
[Authorize(Roles = "Owner,Manager")]
[Route("api/management/menu")]
public sealed class MenuManagementController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IHubContext<NotificationHub> _hub;

    public MenuManagementController(ApplicationDbContext db, IHubContext<NotificationHub> hub)
    {
        _db = db;
        _hub = hub;
    }

    [HttpGet]
    public async Task<IActionResult> GetMenu([FromQuery] Guid restaurantId)
    {
        if (!CanAccessRestaurant(restaurantId)) return Forbid();
        if (!await _db.Restaurants.AnyAsync(r => r.Id == restaurantId)) return NotFound();

        var categories = await _db.MenuCategories.AsNoTracking()
            .Where(category => category.RestaurantId == restaurantId && category.IsActive)
            .Include(category => category.Items.Where(item => item.RestaurantId == restaurantId))
            .OrderBy(category => category.SortOrder)
            .ToListAsync();

        return Ok(new
        {
            categories = categories.Select(category => new
            {
                category.Id,
                category.Name,
                category.Description,
                items = category.Items.Select(item => new
                {
                    item.Id,
                    item.Name,
                    item.Description,
                    item.Price,
                    item.ImageUrl,
                    item.IsAvailable,
                    item.PreparationTime
                })
            })
        });
    }

    [HttpPut("items/{id:guid}")]
    public async Task<IActionResult> UpdateMenuItem(Guid id, UpdateMenuItemRequest request)
    {
        var item = await _db.MenuItems.FirstOrDefaultAsync(menuItem => menuItem.Id == id);
        if (item is null) return NotFound();
        if (!CanAccessRestaurant(item.RestaurantId)) return Forbid();
        if (string.IsNullOrWhiteSpace(request.Name) || request.Price < 0 || request.PreparationTime < 0)
            return BadRequest(Error("VALIDATION_001", "Name, price, and preparation time must be valid"));

        var name = request.Name.Trim();
        if (await _db.MenuItems.AnyAsync(existing =>
                existing.RestaurantId == item.RestaurantId && existing.Id != item.Id && existing.Name == name))
            return Conflict(Error("CONFLICT_001", "A menu item with this name already exists"));

        item.Name = name;
        item.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        item.Price = request.Price;
        item.IsAvailable = request.IsAvailable;
        item.PreparationTime = request.PreparationTime;
        item.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _hub.Clients.Group($"restaurant:{item.RestaurantId}").SendAsync("MenuItemUpdated", new
        {
            itemId = item.Id,
            restaurantId = item.RestaurantId,
            isAvailable = item.IsAvailable,
            timestamp = item.UpdatedAt
        });

        return Ok(new
        {
            item.Id,
            item.Name,
            item.Description,
            item.Price,
            item.ImageUrl,
            item.IsAvailable,
            item.PreparationTime
        });
    }

    private bool CanAccessRestaurant(Guid restaurantId)
    {
        if (User.IsInRole("Owner")) return true;
        return Guid.TryParse(User.FindFirstValue("restaurantId"), out var userRestaurantId) &&
               userRestaurantId == restaurantId;
    }

    private static object Error(string code, string message) =>
        new { error = new { code, message } };
}

public sealed record UpdateMenuItemRequest(
    [Required, StringLength(100)] string Name,
    [StringLength(1000)] string? Description,
    [Range(typeof(decimal), "0", "99999999.99")] decimal Price,
    bool IsAvailable,
    [Range(0, int.MaxValue)] int PreparationTime);
