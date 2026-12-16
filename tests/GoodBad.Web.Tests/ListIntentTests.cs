using GoodBad.Web.Models;
using Xunit;

namespace GoodBad.Web.Tests;

public class ListIntentTests
{
    public static IEnumerable<object[]> AllIntents => ListIntents.All.Select(i => new object[] { i });

    [Theory]
    [MemberData(nameof(AllIntents))]
    public void Every_intent_has_a_label_emoji_description_and_css_class(ListIntent intent)
    {
        Assert.False(string.IsNullOrWhiteSpace(ListIntents.Label(intent)));
        Assert.False(string.IsNullOrWhiteSpace(ListIntents.Emoji(intent)));
        Assert.False(string.IsNullOrWhiteSpace(ListIntents.Description(intent)));
        Assert.False(string.IsNullOrWhiteSpace(ListIntents.CssClass(intent)));
        Assert.DoesNotContain("&ndash;", ListIntents.Description(intent));
    }

    [Fact]
    public void All_intents_have_distinct_labels_and_css_classes()
    {
        Assert.Equal(ListIntents.All.Length, ListIntents.All.Select(ListIntents.Label).Distinct().Count());
        Assert.Equal(ListIntents.All.Length, ListIntents.All.Select(ListIntents.CssClass).Distinct().Count());
    }

    [Fact]
    public void General_is_a_shopping_list_and_the_rest_are_wish_lists()
    {
        Assert.False(ListIntents.IsWishIntent(ListIntent.General));
        Assert.All(ListIntents.WishIntents, i => Assert.True(ListIntents.IsWishIntent(i)));
        Assert.DoesNotContain(ListIntent.General, ListIntents.WishIntents);
        Assert.Equal(ListIntents.All.Length - 1, ListIntents.WishIntents.Length);
    }

    [Fact]
    public void Wish_list_intents_cover_the_requested_use_cases()
    {
        Assert.Contains(ListIntent.Wish, ListIntents.WishIntents);      // ønsker sig
        Assert.Contains(ListIntent.Borrow, ListIntents.WishIntents);    // vil låne
        Assert.Contains(ListIntent.Try, ListIntents.WishIntents);       // vil prøve
        Assert.Contains(ListIntent.LendOut, ListIntents.WishIntents);   // låner gerne ud
        Assert.Contains(ListIntent.RentOut, ListIntents.WishIntents);   // vil leje ud
        Assert.Contains(ListIntent.GiveAway, ListIntents.WishIntents);  // vil give væk
    }
}
