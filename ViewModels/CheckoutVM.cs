using inventory.Models;

namespace inventory.ViewModels;

public class CheckoutVM
{
    public int SelectedAddressId { get; set; }
    public IReadOnlyList<Address> Addresses { get; set; } = Array.Empty<Address>();

    public IReadOnlyList<CartLineVM> Items { get; set; } = Array.Empty<CartLineVM>();

    public decimal Subtotal { get; set; }
    public decimal Tax { get; set; }
    public decimal Total { get; set; }
}

