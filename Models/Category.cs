using System.ComponentModel.DataAnnotations;

namespace inventory.Models;

public class Category
{
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    public virtual ICollection<Product> Products { get; set; } = new List<Product>();
}

