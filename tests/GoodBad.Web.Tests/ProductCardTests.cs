using GoodBad.Web.ViewModels;
using Xunit;

namespace GoodBad.Web.Tests;

public class ProductCardTests
{
    private static ProductCard Card(int good, int bad, decimal? price = null) => new(
        1, "Test", "test", null, null, null, null, null, "Kategori", "kategori",
        false, good + bad, good, bad, price, good + bad);

    [Fact]
    public void A_product_without_reviews_has_no_score()
    {
        var card = Card(0, 0);
        Assert.Equal(0, card.Score);
        Assert.Null(card.PriceText);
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
}
