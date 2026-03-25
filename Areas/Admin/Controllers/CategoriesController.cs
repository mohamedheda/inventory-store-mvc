using inventory.Models;
using inventory.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace inventory.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = "AdminOnly")]
public class CategoriesController : Controller
{
    private readonly IRepository<Category> _categories;
    private readonly IRepository<Product> _products;

    public CategoriesController(IRepository<Category> categories, IRepository<Product> products)
    {
        _categories = categories;
        _products = products;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var categories = await _categories.Query()
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ToListAsync();

        return View(categories);
    }

    [HttpGet]
    public IActionResult Create() => View(new Category());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Category model)
    {
        if (!ModelState.IsValid) return View(model);

        await _categories.AddAsync(model);
        await _categories.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var category = await _categories.GetByIdAsync(id);
        if (category is null) return NotFound();
        return View(category);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Category model)
    {
        if (id != model.Id) model.Id = id;

        var existing = await _categories.GetByIdAsync(id);
        if (existing is null) return NotFound();

        if (!ModelState.IsValid) return View(model);

        existing.Name = model.Name;
        _categories.Update(existing);
        await _categories.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var usedInProducts = await _products.Query().AnyAsync(p => p.CategoryId == id);
        if (usedInProducts)
        {
            TempData["Error"] = "Cannot delete category because it is used by products.";
            return RedirectToAction(nameof(Index));
        }

        var category = await _categories.GetByIdAsync(id);
        if (category is null) return NotFound();

        _categories.Remove(category);
        await _categories.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}

