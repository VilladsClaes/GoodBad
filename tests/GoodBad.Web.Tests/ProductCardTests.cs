using GoodBad.Web.ViewModels;
using Xunit;

namespace GoodBad.Web.Tests;

public class ProductCardTests
{
    private static ProductCard Card(
        int good, int bad, decimal? price = null,
        int sustainPraise = 0, int sustainProblem = 0, int fixes = 0,
        int shareBase = 30, int rarely = 0, int monthly = 0, int weekly = 0, int daily = 0) => new(
        1, "Test", "test", null, null, null, null, null, "Kategori", "kategori",
        false, good + bad, good, bad, price, good + bad, sustainPraise, sustainProblem, fixes,
        shareBase, rarely, monthly, weekly, daily);

    [Fact]
    public void A_product_without_reviews_has_no_score()
    {
        var card = Card(0, 0);
        Assert.Equal(0, card.Score);
        Assert.Null(card.PriceText);
        Assert.Null(card.SustainabilityScore);
        Assert.Equal("Ikke vurderet", card.SustainabilityLabel);
    }

    [Fact]
    public void Many_good_reviews_give_a_higher_score_than_a_single_one()
    {
        Assert.True(Card(20, 1).Score > Card(1, 0).Score);
    }

    [Fact]
    public void Price_is_formatted_for_danish_readers()
    {
        Assert.Equal("1.299 kr.", Card(0, 0, 1299m).PriceText);
        Assert.Equal("49,60 kr.", Card(0, 0, 49.60m).PriceText);
    }

    [Fact]
    public void Sustainability_signals_raise_and_lower_the_sustainability_score()
    {
        var plain = Card(1, 0);
        var repairable = Card(1, 0, sustainPraise: 2);
        var fragile = Card(1, 0, sustainProblem: 3);

        Assert.Equal(57.1, plain.SustainabilityScore);
        Assert.True(repairable.SustainabilityScore > plain.SustainabilityScore);
        Assert.True(fragile.SustainabilityScore < plain.SustainabilityScore);
        Assert.Equal("Bæredygtig", repairable.SustainabilityLabel);
        Assert.Equal("Skrøbelig", fragile.SustainabilityLabel);
    }

    [Fact]
    public void Sustainability_score_is_clamped_between_0_and_100()
    {
        Assert.Equal(100, Card(10, 0, sustainPraise: 20).SustainabilityScore);
        Assert.Equal(0, Card(10, 0, sustainProblem: 20).SustainabilityScore);
    }

    [Fact]
    public void An_expensive_rarely_used_tool_should_be_borrowed()
    {
        // Værktøj base 72 + price 1299 kr (22) = 94.
        var drill = Card(0, 0, price: 1299m, shareBase: 72);
        Assert.Equal(94, drill.ShareScore);
        Assert.Equal("Lån den først", drill.SharingLabel);
    }

    [Fact]
    public void A_cheap_personal_item_should_be_owned()
    {
        var socks = Card(0, 0, price: 49m, shareBase: 12);
        Assert.Equal("Køb selv", socks.SharingLabel);
    }

    [Fact]
    public void Reported_daily_use_lowers_the_sharing_score()
    {
        var rare = Card(0, 0, price: 500m, shareBase: 50, rarely: 1);   // 50 + 14 + 18 = 82
        var daily = Card(0, 0, price: 500m, shareBase: 50, daily: 1);   // 50 + 14 - 12 = 52

        Assert.Equal(82, rare.ShareScore);
        Assert.Equal(52, daily.ShareScore);
        Assert.Equal("Lån den først", rare.SharingLabel);
        Assert.Equal("Kan deles", daily.SharingLabel);
    }
}
