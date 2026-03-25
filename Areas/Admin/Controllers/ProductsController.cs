using inventory.Models;
using inventory.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace inventory.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = "AdminOnly")]
public class ProductsController : Controller
{
    private readonly IRepository<Product> _products;
    private readonly IRepository<Category> _categories;
    private readonly IRepository<OrderItem> _orderItems;

    public ProductsController(
        IRepository<Product> products,
        IRepository<Category> categories,
        IRepository<OrderItem> orderItems)
    {
        _products = products;
        _categories = categories;
        _orderItems = orderItems;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var items = await _products.Query()
            .Include(p => p.Category)
            .AsNoTracking()
            .OrderByDescending(p => p.Id)
            .ToListAsync();

        return View(items);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await LoadCategoriesAsync();
        return View(new Product());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Product model)
    {
        if (!ModelState.IsValid)
        {
            await LoadCategoriesAsync();
            return View(model);
        }

        await _products.AddAsync(model);
        await _products.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var product = await _products.Query().FirstOrDefaultAsync(p => p.Id == id);
        if (product is null) return NotFound();

        await LoadCategoriesAsync();
        return View(product);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Product model)
    {
        if (id != model.Id) model.Id = id;

        var existing = await _products.GetByIdAsync(id);
        if (existing is null) return NotFound();

        if (!ModelState.IsValid)
        {
            await LoadCategoriesAsync();
            return View(model);
        }

        existing.Name = model.Name;
        existing.Description = model.Description;
        existing.Price = model.Price;
        existing.StockQuantity = model.StockQuantity;
        existing.ImageUrl = model.ImageUrl;
        existing.CategoryId = model.CategoryId;
        existing.IsDisplayed = model.IsDisplayed;

        _products.Update(existing);
        await _products.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var hasOrderItems = await _orderItems.Query().AnyAsync(oi => oi.ProductId == id);
        if (hasOrderItems)
        {
            TempData["Error"] = "Cannot delete product because it is used in existing orders.";
            return RedirectToAction(nameof(Index));
        }

        var product = await _products.GetByIdAsync(id);
        if (product is null) return NotFound();

        try
        {
            _products.Remove(product);
            await _products.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "Cannot delete this product because it is referenced by existing orders.";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task LoadCategoriesAsync()
    {
        ViewBag.Categories = await _categories.Query()
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ToListAsync();
    }
}

