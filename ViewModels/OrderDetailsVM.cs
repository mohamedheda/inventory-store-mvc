using inventory.Models;

namespace inventory.ViewModels;

public class OrderDetailsVM
{
    public Order Order { get; set; } = default!;
    public string ShippingAddressText { get; set; } = string.Empty;
    public IReadOnlyList<OrderLineVM> Items { get; set; } = Array.Empty<OrderLineVM>();

    /// <summary>Set on admin order details to show which customer placed the order.</summary>
    public string? CustomerEmail { get; set; }
}

