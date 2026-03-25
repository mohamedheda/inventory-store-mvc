using System.Security.Claims;
using inventory.Models;
using inventory.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace inventory.Controllers;

[Authorize]
public class AddressesController : Controller
{
    private readonly IRepository<Address> _addresses;

    public AddressesController(IRepository<Address> addresses)
    {
        _addresses = addresses;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null) return Unauthorized();

        var list = await _addresses.Query()
            .AsNoTracking()
            .Where(a => a.UserId == userId)
            .OrderBy(a => a.FullName)
            .ToListAsync();

        return View(list);
    }

    [HttpGet]
    public IActionResult Create() => View(new Address());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Address model)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null) return Unauthorized();

        model.UserId = userId;

        if (!ModelState.IsValid) return View(model);

        await _addresses.AddAsync(model);
        await _addresses.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null) return Unauthorized();

        var address = await _addresses.Query()
            .FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId);

        if (address is null) return NotFound();

        _addresses.Remove(address);
        await _addresses.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}

