using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace inventory.Models;

public class Product
{
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Price { get; set; }

    public int StockQuantity { get; set; }

    [MaxLength(500)]
    public string? ImageUrl { get; set; }

    public int CategoryId { get; set; }
    public virtual Category? Category { get; set; }

    /// <summary>When false, the product is hidden from the public catalog (still manageable in admin and kept for past orders).</summary>
    [Display(Name = "Show in catalog")]
    public bool IsDisplayed { get; set; } = true;
}

