using System.Security.Claims;

namespace inventory;

/// <summary>
/// Session key for cart data. Anonymous carts use a fixed key; authenticated users get a per-user key
/// so different accounts on the same browser do not share a cart.
/// </summary>
public static class CartSessionKeys
{
    public const string AnonymousCartKey = "cart";

    public static string GetCartKey(ClaimsPrincipal? user)
    {
        var id = user?.FindFirstValue(ClaimTypes.NameIdentifier);
        return string.IsNullOrEmpty(id) ? AnonymousCartKey : $"{AnonymousCartKey}:{id}";
    }
}
