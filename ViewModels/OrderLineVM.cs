using inventory.Models;

namespace inventory.ViewModels;

public class OrderLineVM
{
    public int ProductId { get; set; }
    public string Name { get; set; } = string.Empty;

    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal => UnitPrice * Quantity;
}

