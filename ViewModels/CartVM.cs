namespace inventory.ViewModels;

public class CartVM
{
    public IReadOnlyList<CartLineVM> Lines { get; set; } = Array.Empty<CartLineVM>();

    public decimal Subtotal { get; set; }
    public decimal Tax { get; set; }
    public decimal Total { get; set; }
}

