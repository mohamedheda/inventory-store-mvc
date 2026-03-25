using Microsoft.AspNetCore.Identity;

namespace inventory.Models;

public class ApplicationUser : IdentityUser
{
    public virtual ICollection<Address> Addresses { get; set; } = new List<Address>();
}

