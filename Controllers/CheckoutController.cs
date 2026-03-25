using System.Data;
using System.Security.Claims;
using inventory.Data;
using inventory.Models;
using inventory.Repositories;
using inventory.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace inventory.Controllers;

[Authorize]
public class CheckoutController : Controller
{
    private readonly InventoryDbContext _db;
    private readonly IRepository<Address> _addresses;
    private readonly IRepository<Product> _products;

    public CheckoutController(
        InventoryDbContext db,
        IRepository<Address> addresses,
        IRepository<Product> products)
    {
        _db = db;
        _addresses = addresses;
        _products = products;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null) return Unauthorized();

        var cart = await GetCartAsync();
        if (cart.Count == 0) return RedirectToAction("Index", "Cart");

        var addressEntities = await _addresses.Query()
            .AsNoTracking()
            .Where(a => a.UserId == userId)
            .OrderBy(a => a.FullName)
            .ToListAsync();

        var productIds = cart.Select(x => x.ProductId).Distinct().ToArray();
        var products = await _products.Query()
            .AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .ToListAsync();

        var items = cart
            .Select(c =>
            {
                var p = products.FirstOrDefault(x => x.Id == c.ProductId);
                if (p is null) return null;
                if (!p.IsDisplayed) return null;
                if (p.StockQuantity <= 0) return null;

                var qty = Math.Min(c.Quantity, p.StockQuantity);
                if (qty <= 0) return null;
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

        if (items.Count == 0) return RedirectToAction("Index", "Cart");

        var subtotal = items.Sum(l => l!.UnitPrice * l!.Quantity);
        var tax = 0m;

        var vm = new CheckoutVM
        {
            Addresses = addressEntities,
            Items = items!,
            Subtotal = subtotal,
            Tax = tax,
            Total = subtotal + tax
        };

        if (vm.Addresses.Count > 0)
        {
            vm.SelectedAddressId = vm.Addresses[0].Id;
        }

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(CheckoutVM vm)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null) return Unauthorized();

        var cart = await GetCartAsync();
        if (cart.Count == 0) return RedirectToAction("Index", "Cart");

        if (vm.SelectedAddressId <= 0)
        {
            ModelState.AddModelError(string.Empty, "Select a shipping address.");
        }

        var address = await _db.Addresses
            .FirstOrDefaultAsync(a => a.Id == vm.SelectedAddressId && a.UserId == userId);

        if (address is null)
        {
            ModelState.AddModelError(string.Empty, "Selected address is invalid.");
        }

        var productIds = cart.Select(x => x.ProductId).Distinct().ToArray();
        var products = await _products.Query()
            .Where(p => productIds.Contains(p.Id))
            .ToListAsync();

        foreach (var c in cart)
        {
            var product = products.FirstOrDefault(p => p.Id == c.ProductId);
            if (product is null)
            {
                ModelState.AddModelError(string.Empty, "One or more products are no longer available. Please review your cart.");
                var vmError = await BuildCheckoutVMAsync(userId, cart, vm.SelectedAddressId);
                return View(vmError);
            }

            if (!product.IsDisplayed)
            {
                ModelState.AddModelError(string.Empty, $"'{product.Name}' is no longer available in the catalog. Please update your cart.");
                var vmError = await BuildCheckoutVMAsync(userId, cart, vm.SelectedAddressId);
                return View(vmError);
            }

            if (product.StockQuantity <= 0)
            {
                ModelState.AddModelError(string.Empty, $"'{product.Name}' is out of stock now. Please update your cart.");
                var vmError = await BuildCheckoutVMAsync(userId, cart, vm.SelectedAddressId);
                return View(vmError);
            }

            if (product.StockQuantity < c.Quantity)
            {
                ModelState.AddModelError(string.Empty, $"Only {product.StockQuantity} item(s) left for '{product.Name}'. Please update your cart quantity.");
                var vmError = await BuildCheckoutVMAsync(userId, cart, vm.SelectedAddressId);
                return View(vmError);
            }
        }

        if (!ModelState.IsValid)
        {
            // Simple re-render; recalculations will happen inside GET in this project style.
            return await Index();
        }

        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            // Recheck stock inside the transaction to handle concurrent checkouts safely.
            var txProducts = await _db.Products
                .Where(p => productIds.Contains(p.Id))
                .ToListAsync();

            foreach (var c in cart)
            {
                var product = txProducts.FirstOrDefault(p => p.Id == c.ProductId);
                if (product is null)
                {
                    await tx.RollbackAsync();
                    ModelState.AddModelError(string.Empty, "One or more products are no longer available. Please review your cart.");
                    var vmError = await BuildCheckoutVMAsync(userId, cart, vm.SelectedAddressId);
                    return View(vmError);
                }

                if (!product.IsDisplayed)
                {
                    await tx.RollbackAsync();
                    ModelState.AddModelError(string.Empty, $"'{product.Name}' is no longer available in the catalog. Please update your cart.");
                    var vmError = await BuildCheckoutVMAsync(userId, cart, vm.SelectedAddressId);
                    return View(vmError);
                }

                if (product.StockQuantity <= 0)
                {
                    await tx.RollbackAsync();
                    ModelState.AddModelError(string.Empty, $"'{product.Name}' is out of stock now. Please update your cart.");
                    var vmError = await BuildCheckoutVMAsync(userId, cart, vm.SelectedAddressId);
                    return View(vmError);
                }

                if (product.StockQuantity < c.Quantity)
                {
                    await tx.RollbackAsync();
                    ModelState.AddModelError(string.Empty, $"Only {product.StockQuantity} item(s) left for '{product.Name}'. Please update your cart quantity.");
                    var vmError = await BuildCheckoutVMAsync(userId, cart, vm.SelectedAddressId);
                    return View(vmError);
                }
            }

            var subtotal = cart.Sum(c => txProducts.First(p => p.Id == c.ProductId).Price * c.Quantity);
            var tax = 0m;
            var total = subtotal + tax;

            var order = new Order
            {
                UserId = userId,
                ShippingAddressId = address!.Id,
                CreatedAt = DateTime.UtcNow,
                Status = OrderStatus.Pending,
                SubtotalAmount = subtotal,
                TaxAmount = tax,
                TotalAmount = total
            };

            _db.Orders.Add(order);

            foreach (var c in cart)
            {
                var product = txProducts.First(p => p.Id == c.ProductId);

                var lineTotal = product.Price * c.Quantity;
                order.Items.Add(new OrderItem
                {
                    ProductId = product.Id,
                    Quantity = c.Quantity,
                    UnitPrice = product.Price,
                    LineTotal = lineTotal
                });

                product.StockQuantity -= c.Quantity;
            }

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            HttpContext.Session.Remove(CartSessionKeys.GetCartKey(User));

            return RedirectToAction("Details", "Orders", new { id = order.Id });
        }
        catch
        {
            await tx.RollbackAsync();
            ModelState.AddModelError(string.Empty, "Checkout failed. Please try again.");
            return await Index();
        }
    }

    private async Task<List<CartItemDto>> GetCartAsync()
    {
        var key = CartSessionKeys.GetCartKey(User);
        var json = HttpContext.Session.GetString(key);

        if (string.IsNullOrWhiteSpace(json))
        {
            var anonJson = HttpContext.Session.GetString(CartSessionKeys.AnonymousCartKey);
            if (!string.IsNullOrWhiteSpace(anonJson))
            {
                try
                {
                    var migrated = System.Text.Json.JsonSerializer.Deserialize<List<CartItemDto>>(anonJson) ?? new List<CartItemDto>();
                    HttpContext.Session.Remove(CartSessionKeys.AnonymousCartKey);
                    if (migrated.Count > 0)
                    {
                        HttpContext.Session.SetString(key, System.Text.Json.JsonSerializer.Serialize(migrated));
                        return migrated;
                    }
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
            return System.Text.Json.JsonSerializer.Deserialize<List<CartItemDto>>(json) ?? new List<CartItemDto>();
        }
        catch
        {
            return new List<CartItemDto>();
        }
    }

    private async Task<CheckoutVM> BuildCheckoutVMAsync(string userId, List<CartItemDto> cart, int selectedAddressId)
    {
        var addressEntities = await _db.Addresses
            .AsNoTracking()
            .Where(a => a.UserId == userId)
            .OrderBy(a => a.FullName)
            .ToListAsync();

        var productIds = cart.Select(x => x.ProductId).Distinct().ToArray();
        var products = await _products.Query()
            .AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .ToListAsync();

        // Keep lines even if stock is now 0; UI will show quantity 0 and the validation message will explain.
        var items = cart
            .Select(c =>
            {
                var p = products.FirstOrDefault(x => x.Id == c.ProductId);
                if (p is null) return null;
                if (!p.IsDisplayed) return null;

                var qty = Math.Min(c.Quantity, p.StockQuantity);
                if (qty < 0) qty = 0;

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
            .Select(x => x!)
            .ToList();

        var subtotal = items.Sum(l => l!.UnitPrice * l!.Quantity);
        var tax = 0m;
        var total = subtotal + tax;

        var vm = new CheckoutVM
        {
            Addresses = addressEntities,
            Items = items,
            SelectedAddressId = selectedAddressId,
            Subtotal = subtotal,
            Tax = tax,
            Total = total
        };

        if (vm.SelectedAddressId <= 0 && vm.Addresses.Count > 0)
        {
            vm.SelectedAddressId = vm.Addresses[0].Id;
        }

        return vm;
    }
}

