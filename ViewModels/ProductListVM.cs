using inventory.Models;

namespace inventory.ViewModels;

public class ProductListVM
{
    public IReadOnlyList<Product> Items { get; set; } = Array.Empty<Product>();
    public IReadOnlyList<Category> Categories { get; set; } = Array.Empty<Category>();

    public int? SelectedCategoryId { get; set; }
    public string? SearchQuery { get; set; }
    public string Sort { get; set; } = "new";

    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 6;

    public int TotalCount { get; set; }
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}

