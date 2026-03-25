using inventory.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace inventory.Data;

public class SeedData
{
    private readonly InventoryDbContext _db;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IConfiguration _configuration;

    public SeedData(
        InventoryDbContext db,
        RoleManager<IdentityRole> roleManager,
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration)
    {
        _db = db;
        _roleManager = roleManager;
        _userManager = userManager;
        _configuration = configuration;
    }

    public async Task SeedAsync()
    {
        await _db.Database.MigrateAsync();

        const string adminRoleName = "Admin";
        if (!await _roleManager.RoleExistsAsync(adminRoleName))
        {
            await _roleManager.CreateAsync(new IdentityRole(adminRoleName));
        }

        // Optional: create an admin user in dev environments.
        // If you don't want this behavior, just clear AdminSeed in appsettings.json.
        var adminEmail = _configuration["AdminSeed:Email"];
        var adminPassword = _configuration["AdminSeed:Password"];
        if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
        {
            var adminUser = await _userManager.FindByEmailAsync(adminEmail);
            if (adminUser is null)
            {
                adminUser = new ApplicationUser
                {
                    Email = adminEmail,
                    UserName = adminEmail
                };

                var createResult = await _userManager.CreateAsync(adminUser, adminPassword);
                if (createResult.Succeeded)
                {
                    await _userManager.AddToRoleAsync(adminUser, adminRoleName);
                }
            }
            else if (!await _userManager.IsInRoleAsync(adminUser, adminRoleName))
            {
                await _userManager.AddToRoleAsync(adminUser, adminRoleName);
            }
        }

        if (!await _db.Categories.AnyAsync())
        {
            var categories = new[]
            {
                new Category { Name = "Electronics" },
                new Category { Name = "Home" },
                new Category { Name = "Books" }
            };
            _db.Categories.AddRange(categories);
            await _db.SaveChangesAsync();
        }

        if (!await _db.Products.AnyAsync())
        {
            var categories = await _db.Categories.ToListAsync();
            var electronics = categories.First(c => c.Name == "Electronics");
            var home = categories.First(c => c.Name == "Home");
            var books = categories.First(c => c.Name == "Books");

            var products = new[]
            {
                new Product { Name = "Wireless Mouse", Description = "2.4G wireless mouse", Price = 19.99m, StockQuantity = 40, CategoryId = electronics.Id, ImageUrl = "" },
                new Product { Name = "Mechanical Keyboard", Description = "Tactile mechanical keyboard", Price = 69.50m, StockQuantity = 25, CategoryId = electronics.Id, ImageUrl = "" },
                new Product { Name = "LED Desk Lamp", Description = "Adjustable LED lamp", Price = 24.00m, StockQuantity = 30, CategoryId = home.Id, ImageUrl = "" },
                new Product { Name = "Cookbook", Description = "Healthy recipes for daily life", Price = 17.25m, StockQuantity = 55, CategoryId = books.Id, ImageUrl = "" }
            };

            _db.Products.AddRange(products);
            await _db.SaveChangesAsync();
        }
    }
}

