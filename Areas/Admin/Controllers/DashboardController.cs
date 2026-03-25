using inventory.Models;
using inventory.Repositories;
using inventory.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace inventory.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = "AdminOnly")]
public class DashboardController : Controller
{
    private readonly IRepository<Category> _categories;
    private readonly IRepository<Product> _products;
    private readonly IRepository<Order> _orders;

    public DashboardController(
        IRepository<Category> categories,
        IRepository<Product> products,
        IRepository<Order> orders)
    {
        _categories = categories;
        _products = products;
        _orders = orders;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var totalCategories = await _categories.Query().CountAsync();
        var totalProducts = await _products.Query().CountAsync();
        var totalOrders = await _orders.Query().CountAsync();

        var totalRevenue = await _orders.Query()
            .Where(o => o.Status != OrderStatus.Cancelled)
            .SumAsync(o => o.TotalAmount);

        var vm = new AdminDashboardStatsVM
        {
            TotalCategories = totalCategories,
            TotalProducts = totalProducts,
            TotalOrders = totalOrders,
            TotalRevenue = totalRevenue
        };

        return View(vm);
    }
}

