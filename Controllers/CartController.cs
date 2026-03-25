using System.Text.Json;
using inventory.Models;
using inventory.Repositories;
using inventory.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace inventory.Controllers;

public class CartController : Controller
{
    private readonly IRepository<Product> _products;

    public CartController(IRepository<Product> products)
    {
        _products = products;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var cart = await GetCartLinesAsync();
        return View(cart);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int productId, int quantity = 1)
    {
        if (quantity <= 0) quantity = 1;

        var product = await _products.Query()
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == productId);

        if (product is null) return NotFound();

        if (!product.IsDisplayed)
        {
            TempData["CartError"] = "This product is not available in the catalog.";
            return RedirectToAction("Index", "Catalog");
        }

        var cart = await GetCartAsync();
        var line = cart.FirstOrDefault(x => x.ProductId == productId);
        if (line is null)
        {
            cart.Add(new CartItemDto { ProductId = productId, Quantity = Math.Min(quantity, product.StockQuantity) });
        }
        else
        {
            line.Quantity = Math.Min(line.Quantity + quantity, product.StockQuantity);
        }

        await SaveCartAsync(cart);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int productId, int quantity)
    {
        var cart = await GetCartAsync();

        var existing = cart.FirstOrDefault(x => x.ProductId == productId);
        if (existing is null) return RedirectToAction(nameof(Index));

        if (quantity <= 0)
        {
            cart.Remove(existing);
        }
        else
        {
            var product = await _products.Query().AsNoTracking().FirstOrDefaultAsync(p => p.Id == productId);
            if (product is null) return NotFound();

            if (!product.IsDisplayed)
            {
                cart.Remove(existing);
                await SaveCartAsync(cart);
                TempData["CartError"] = "An item was removed because it is no longer available in the catalog.";
                return RedirectToAction(nameof(Index));
            }

            existing.Quantity = Math.Min(quantity, product.StockQuantity);
        }

        await SaveCartAsync(cart);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int productId)
    {
        var cart = await GetCartAsync();
        cart.RemoveAll(x => x.ProductId == productId);
        await SaveCartAsync(cart);
        return RedirectToAction(nameof(Index));
    }

    private async Task<List<CartItemDto>> GetCartAsync()
    {
        var key = CartSessionKeys.GetCartKey(User);
        var json = HttpContext.Session.GetString(key);

        // After login, move items from the anonymous bucket into this user's cart once.
        if (string.IsNullOrWhiteSpace(json) && User.Identity?.IsAuthenticated == true)
        {
            var anonJson = HttpContext.Session.GetString(CartSessionKeys.AnonymousCartKey);
            if (!string.IsNullOrWhiteSpace(anonJson))
            {
                try
                {
                    var migrated = JsonSerializer.Deserialize<List<CartItemDto>>(anonJson) ?? new List<CartItemDto>();
                    HttpContext.Session.Remove(CartSessionKeys.AnonymousCartKey);
                    if (migrated.Count > 0)
                        await SaveCartAsync(migrated);
                    return migrated;
                }
                catch
                {
                    HttpContext.Session.Remove(CartSessionKeys.AnonymousCartKey);
                }
            }
        }

        if (string.IsNullOrWhiteSpace(json)) return new List<CartItemDto>();

        try
        {
            return JsonSerializer.Deserialize<List<CartItemDto>>(json) ?? new List<CartItemDto>();
        }
        catch
        {
            return new List<CartItemDto>();
        }
    }

    private Task SaveCartAsync(List<CartItemDto> cart)
    {
        var key = CartSessionKeys.GetCartKey(User);
        HttpContext.Session.SetString(key, JsonSerializer.Serialize(cart));
        return Task.CompletedTask;
    }

    private async Task<CartVM> GetCartLinesAsync()
    {
        var cart = await GetCartAsync();
        if (cart.Count == 0)
        {
            return new CartVM();
        }

        var productIds = cart.Select(x => x.ProductId).Distinct().ToArray();
        var products = await _products.Query()
            .AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .ToListAsync();

        var beforeCount = cart.Count;
        cart.RemoveAll(c =>
        {
            var p = products.FirstOrDefault(x => x.Id == c.ProductId);
            return p is null || !p.IsDisplayed;
        });
        if (cart.Count < beforeCount)
        {
            await SaveCartAsync(cart);
            TempData["CartError"] = "Some items were removed because they are no longer available in the catalog.";
        }

        var lines = cart
            .Select(c =>
            {
                var p = products.FirstOrDefault(x => x.Id == c.ProductId);
                if (p is null || !p.IsDisplayed) return null;

                var qty = Math.Min(c.Quantity, p.StockQuantity);
                return new CartLineVM
                {
                    ProductId = p.Id,
                    Name = p.Name,
                    ImageUrl = p.ImageUrl,
                    UnitPrice = p.Price,
                    StockQuantity = p.StockQuantity,
                    Quantity = qty
                };
            })
            .Where(x => x is not null)
            .ToList()!;

        var subtotal = lines.Sum(l => l!.UnitPrice * l!.Quantity);
        var tax = 0m;

        return new CartVM
        {
            Lines = lines!,
            Subtotal = subtotal,
            Tax = tax,
            Total = subtotal + tax
        };
    }
}

