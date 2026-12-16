using System.ComponentModel.DataAnnotations;

namespace GoodBad.Web.Models;

/// <summary>What a list is for: an ordinary shopping list or a personal wish list.</summary>
public enum ListIntent
{
    [Display(Name = "Almindelig liste")]
    General = 0,
    [Display(Name = "Ønskeliste")]
    Wish = 1,
    [Display(Name = "Vil låne")]
    Borrow = 2,
    [Display(Name = "Vil prøve")]
    Try = 3,
    [Display(Name = "Låner gerne ud")]
    LendOut = 4,
    [Display(Name = "Vil leje ud")]
    RentOut = 5,
    [Display(Name = "Vil give væk")]
    GiveAway = 6
}

/// <summary>Presentation text for the list intents (Danish labels, emoji and colours).</summary>
public static class ListIntents
{
    public static readonly ListIntent[] All = Enum.GetValues<ListIntent>();

    /// <summary>Intents that make a list a personal wish list shown on the owner's profile.</summary>
    public static readonly ListIntent[] WishIntents = All.Where(i => i != ListIntent.General).ToArray();

    public static bool IsWishIntent(ListIntent intent) => intent != ListIntent.General;

    public static string Label(ListIntent intent) => intent switch
    {
        ListIntent.Wish => "Ønskeliste",
        ListIntent.Borrow => "Vil låne",
        ListIntent.Try => "Vil prøve",
        ListIntent.LendOut => "Låner gerne ud",
        ListIntent.RentOut => "Vil leje ud",
        ListIntent.GiveAway => "Vil give væk",
        _ => "Almindelig liste"
    };

    public static string Emoji(ListIntent intent) => intent switch
    {
        ListIntent.Wish => "🎁",
        ListIntent.Borrow => "🤝",
        ListIntent.Try => "🔎",
        ListIntent.LendOut => "📤",
        ListIntent.RentOut => "🔁",
        ListIntent.GiveAway => "📦",
        _ => "📋"
    };

    public static string Description(ListIntent intent) => intent switch
    {
        ListIntent.Wish => "Ønsker – fx i julegave eller til fødselsdag.",
        ListIntent.Borrow => "Vil gerne låne af nogen i nærheden.",
        ListIntent.Try => "Vil prøve produktet, før de køber det.",
        ListIntent.LendOut => "Har produktet – eller vil have det – og låner gerne ud.",
        ListIntent.RentOut => "Vil gerne leje produktet ud.",
        ListIntent.GiveAway => "Vil gerne give produktet væk til en anden.",
        _ => "En delt indkøbsliste eller anbefalingsliste."
    };

    public static string CssClass(ListIntent intent) => intent switch
    {
        ListIntent.Wish => "intent-wish",
        ListIntent.Borrow => "intent-borrow",
        ListIntent.Try => "intent-try",
        ListIntent.LendOut => "intent-lend",
        ListIntent.RentOut => "intent-rent",
        ListIntent.GiveAway => "intent-give",
        _ => "intent-general"
    };
}

/// <summary>
/// A curated, peer-reviewed shopping list such as "Værktøj til hobbyværkstedet"
/// or "Regntøj til børn". A list owned by a user can also be a personal wish list.
/// </summary>
public class ProductList
{
    public int Id { get; set; }

    [Required, MaxLength(160)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(180)]
    public string Slug { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; set; }

    public int? CategoryId { get; set; }
    public Category? Category { get; set; }

    [MaxLength(450)]
    public string? OwnerUserId { get; set; }
    public ApplicationUser? Owner { get; set; }

    /// <summary>True for GoodBad editorial lists, false for community lists.</summary>
    public bool IsEditorial { get; set; }

    /// <summary>What the list is for. Wish-list intents are shown on the owner's profile.</summary>
    public ListIntent Intent { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Hidden by a moderator. Hidden lists are excluded from all public views.</summary>
    public bool IsHidden { get; set; }

    public ICollection<ProductListItem> Items { get; set; } = new List<ProductListItem>();
}

public class ProductListItem
{
    public int Id { get; set; }

    public int ProductListId { get; set; }
    public ProductList ProductList { get; set; } = null!;

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    [MaxLength(600)]
    public string? Note { get; set; }

    public int SortOrder { get; set; }
}

/// <summary>
/// "Du skulle have købt dette i stedet" pairing between a bad product and a
/// durable alternative (and the mirror image on good products).
/// </summary>
public class ProductRecommendation
{
    public int Id { get; set; }

    public int SourceProductId { get; set; }
    public Product SourceProduct { get; set; } = null!;

    public int AlternativeProductId { get; set; }
    public Product AlternativeProduct { get; set; } = null!;

    [MaxLength(600)]
    public string? Reason { get; set; }
}
