using inventory.Models;

namespace inventory.ViewModels;

public class ProductDetailsVM
{
    public Product Product { get; set; } = default!;
    public string CategoryName { get; set; } = string.Empty;
}

