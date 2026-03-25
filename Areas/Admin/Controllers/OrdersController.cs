using System.Collections.Generic;
using System.Linq;
using inventory.Data;
using inventory.Models;
using inventory.Repositories;
using inventory.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace inventory.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = "AdminOnly")]
public class OrdersController : Controller
{
    private readonly InventoryDbContext _db;
    private readonly IRepository<Order> _orders;

    public OrdersController(InventoryDbContext db, IRepository<Order> orders)
    {
        _db = db;
        _orders = orders;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var orders = await _orders.Query()
            .Include(o => o.Items)
            .AsNoTracking()
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();

        var userIds = orders.Select(o => o.UserId).Distinct().ToArray();

        var users = new Dictionary<string, string>();
        if (userIds.Length > 0)
        {
            users = await _db.Users.AsNoTracking()
                .Where(u => userIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.Email ?? u.UserName ?? u.Id);
        }

        ViewBag.Users = users;
        return View(orders);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var order = await _orders.Query()
            .AsNoTracking()
            .Include(o => o.ShippingAddress)
            .Include(o => o.Items)
            .ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order is null) return NotFound();

        var customerEmail = await _db.Users.AsNoTracking()
            .Where(u => u.Id == order.UserId)
            .Select(u => u.Email ?? u.UserName)
            .FirstOrDefaultAsync();

        var vm = new OrderDetailsVM
        {
            Order = order,
            CustomerEmail = customerEmail ?? order.UserId,
            ShippingAddressText = order.ShippingAddress is null
                ? string.Empty
                : $"{order.ShippingAddress.FullName}, {order.ShippingAddress.Street}, {order.ShippingAddress.City}, {order.ShippingAddress.PostalCode}, {order.ShippingAddress.Country}",
            Items = order.Items
                .OrderBy(i => i.Id)
                .Select(i => new OrderLineVM
                {
                    ProductId = i.ProductId,
                    Name = i.Product?.Name ?? $"Product #{i.ProductId}",
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice
                })
                .ToList()
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, OrderStatus status)
    {
        var order = await _orders.GetByIdAsync(id);
        if (order is null) return NotFound();

        order.Status = status;
        _orders.Update(order);
        await _orders.SaveChangesAsync();

        return RedirectToAction(nameof(Details), new { id });
    }
}

