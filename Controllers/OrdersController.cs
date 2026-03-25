using System.Security.Claims;
using inventory.Models;
using inventory.Repositories;
using inventory.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace inventory.Controllers;

[Authorize]
public class OrdersController : Controller
{
    private readonly IRepository<Order> _orders;

    public OrdersController(IRepository<Order> orders)
    {
        _orders = orders;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null) return Unauthorized();

        var orders = await _orders.Query()
            .AsNoTracking()
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();

        return View(orders);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null) return Unauthorized();

        var order = await _orders.Query()
            .AsNoTracking()
            .Include(o => o.ShippingAddress)
            .Include(o => o.Items)
            .ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(o => o.Id == id && o.UserId == userId);

        if (order is null) return NotFound();

        var vm = new OrderDetailsVM
        {
            Order = order,
            ShippingAddressText = order.ShippingAddress is null
                ? string.Empty
                : $"{order.ShippingAddress.FullName}, {order.ShippingAddress.Street}, {order.ShippingAddress.City}, {order.ShippingAddress.PostalCode}, {order.ShippingAddress.Country}",
            Items = order.Items
                .OrderBy(i => i.Id)
                .Select(i => new OrderLineVM
                {
                    ProductId = i.ProductId,
                    Name = i.Product?.Name ?? string.Empty,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice
                })
                .ToList()
        };

        return View(vm);
    }
}

