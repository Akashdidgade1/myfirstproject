using System.Security.Claims;
using CafeFlow.Database;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CafeFlow.Api.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public sealed class RestaurantsController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public RestaurantsController(ApplicationDbContext db) => _db = db;

    [HttpGet("restaurants")]
    [Authorize(Policy = "Operations")]
    public async Task<IActionResult> GetRestaurants()
    {
        if (User.IsInRole("Owner"))
            return Ok(await _db.Restaurants.ToListAsync());

        if (!Guid.TryParse(User.FindFirstValue("restaurantId"), out var restaurantId))
            return Forbid();

        return Ok(await _db.Restaurants.Where(restaurant => restaurant.Id == restaurantId).ToListAsync());
    }

    [HttpGet("restaurants/{id:guid}")]
    [Authorize(Policy = "Operations")]
    public async Task<IActionResult> GetRestaurant(Guid id)
    {
        var restaurant = await _db.Restaurants.FindAsync(id);
        return restaurant is null ? NotFound() : Ok(restaurant);
    }

    [HttpGet("restaurants/{restaurantId:guid}/waiters")]
    [Authorize(Policy = "Operations")]
    public async Task<IActionResult> GetWaiters(Guid restaurantId)
    {
        var waiters = await _db.Users
            .Where(u => u.RestaurantId == restaurantId && u.IsActive &&
                        (u.Role == CafeFlow.Database.Models.UserRole.Waiter ||
                         u.Role == CafeFlow.Database.Models.UserRole.Owner))
            .Select(u => new { u.Id, u.Name, role = u.Role.ToString() })
            .ToListAsync();
        return Ok(waiters);
    }

    [HttpGet("restaurants/{restaurantId:guid}/tables")]
    [Authorize(Policy = "Operations")]
    public async Task<IActionResult> GetTables(Guid restaurantId) =>
        Ok(await _db.Tables.Where(t => t.RestaurantId == restaurantId)
            .OrderBy(t => t.TableNumber).ToListAsync());

    [HttpGet("tables/{id:guid}")]
    [Authorize(Policy = "Operations")]
    public async Task<IActionResult> GetTable(Guid id)
    {
        var table = await _db.Tables.FindAsync(id);
        return table is null ? NotFound() : Ok(table);
    }

    [HttpGet("restaurants/{restaurantId:guid}/menu")]
    [AllowAnonymous]
    public async Task<IActionResult> GetMenu(Guid restaurantId)
    {
        var categories = await _db.MenuCategories
            .Where(c => c.RestaurantId == restaurantId && c.IsActive)
            .Include(c => c.Items.Where(i => i.IsAvailable))
            .OrderBy(c => c.SortOrder)
            .ToListAsync();
        return Ok(new
        {
            categories = categories.Select(c => new
            {
                c.Id,
                c.Name,
                c.Description,
                items = c.Items.Select(i => new
                {
                    i.Id,
                    i.Name,
                    i.Description,
                    i.Price,
                    i.ImageUrl,
                    i.IsAvailable,
                    i.PreparationTime
                })
            })
        });
    }
}
