using GoodBad.Web.Models;

namespace GoodBad.Web.ViewModels;

public class ProfileViewModel
{
    public ApplicationUser User { get; set; } = null!;
    public List<ProductList> Lists { get; set; } = new();
    public List<ProductList> WishLists => Lists.Where(l => ListIntents.IsWishIntent(l.Intent)).ToList();
    public List<ProductList> ShoppingLists => Lists.Where(l => l.Intent == ListIntent.General).ToList();
    public int ReviewCount { get; set; }
    public bool IsOwnProfile { get; set; }
}
