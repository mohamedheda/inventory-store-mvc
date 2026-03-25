using inventory.Models;
using inventory.Repositories;
using inventory.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace inventory.Controllers;

public class CatalogController : Controller
{
    private readonly IRepository<Product> _products;
    private readonly IRepository<Category> _categories;

    public CatalogController(IRepository<Product> products, IRepository<Category> categories)
    {
        _products = products;
        _categories = categories;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? categoryId, string? q, string? sort, int page = 1)
    {
        var selectedSort = string.IsNullOrWhiteSpace(sort) ? "new" : sort;
        var pageSize = 6;
        var currentPage = Math.Max(1, page);

        var categories = await _categories.Query()
            .OrderBy(c => c.Name)
            .AsNoTracking()
            .ToListAsync();

        var query = _products.Query()
            .Include(p => p.Category)
            .Where(p => p.IsDisplayed)
            .AsQueryable();

        if (categoryId.HasValue)
        {
            query = query.Where(p => p.CategoryId == categoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var queryText = q.Trim();
            query = query.Where(p =>
                p.Name.Contains(queryText) ||
                (p.Description != null && p.Description.Contains(queryText)));
        }

        query = selectedSort switch
        {
            "priceAsc" => query.OrderBy(p => p.Price),
            "priceDesc" => query.OrderByDescending(p => p.Price),
            "name" => query.OrderBy(p => p.Name),
            _ => query.OrderByDescending(p => p.Id)
        };

        var totalCount = await query.CountAsync();
        var items = await query
            .Skip((currentPage - 1) * pageSize)
            .Take(pageSize)
            .AsNoTracking()
            .ToListAsync();

        var vm = new ProductListVM
        {
            Items = items,
            Categories = categories,
            SelectedCategoryId = categoryId,
            SearchQuery = q,
            Sort = selectedSort,
            Page = currentPage,
            PageSize = pageSize,
            TotalCount = totalCount
        };

        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var product = await _products.Query()
            .Include(p => p.Category)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id && p.IsDisplayed);

        if (product is null)
        {
            return NotFound();
        }

        var vm = new ProductDetailsVM
        {
            Product = product,
            CategoryName = product.Category?.Name ?? string.Empty
        };

        return View(vm);
    }
}

