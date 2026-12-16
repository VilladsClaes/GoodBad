using GoodBad.Web.Data;
using GoodBad.Web.Services;
using Xunit;

namespace GoodBad.Web.Tests;

public class SharingScoringTests
{
    [Theory]
    [InlineData("Værktøj & gør-det-selv", null, 68)]
    [InlineData("Elværktøj", "Værktøj & gør-det-selv", 72)]
    [InlineData("Camping & vandring", "Sport, fitness & outdoor", 78)]
    [InlineData("Regntøj", "Tøj, sko & accessories", 12)]
    [InlineData("Ukendt kategori", "Ukendt forælder", 35)]
    public void Category_base_uses_exact_name_then_parent_then_default(string name, string? parent, int expected)
    {
        Assert.Equal(expected, SharingScoring.BaseForCategory(name, parent));
    }

    [Fact]
    public void Every_seeded_category_gets_a_shareability_base()
    {
        foreach (var category in TaxonomySeed.Categories)
        {
            var parentBase = SharingScoring.BaseForCategory(category.Name);
            Assert.InRange(parentBase, 1, 100);
            foreach (var child in category.Children)
            {
                Assert.InRange(SharingScoring.BaseForCategory(child, category.Name), 1, 100);
            }
        }
    }

    [Theory]
    [InlineData(null, 0)]
    [InlineData(49, 0)]
    [InlineData(100, 6)]
    [InlineData(299, 6)]
    [InlineData(300, 14)]
    [InlineData(699, 14)]
    [InlineData(700, 22)]
    [InlineData(1499, 22)]
    [InlineData(1500, 30)]
    public void More_expensive_products_get_a_larger_price_bonus(int? price, int expected)
    {
        Assert.Equal(expected, SharingScoring.PriceBonus(price));
    }

    [Fact]
    public void Rare_use_pulls_up_and_daily_use_pulls_down()
    {
        Assert.Equal(18, SharingScoring.UsageAdjustment(1, 0, 0, 0));
        Assert.Equal(8, SharingScoring.UsageAdjustment(0, 1, 0, 0));
        Assert.Equal(-6, SharingScoring.UsageAdjustment(0, 0, 1, 0));
        Assert.Equal(-12, SharingScoring.UsageAdjustment(0, 0, 0, 1));
        Assert.Equal(0, SharingScoring.UsageAdjustment(0, 0, 0, 0));
        Assert.Equal(3, SharingScoring.UsageAdjustment(1, 0, 0, 1));
    }

    [Theory]
    [InlineData(65, "Lån den først", "share-borrow")]
    [InlineData(64, "Kan deles", "share-maybe")]
    [InlineData(40, "Kan deles", "share-maybe")]
    [InlineData(39, "Køb selv", "share-own")]
    public void Labels_follow_the_thresholds(double score, string label, string cssClass)
    {
        Assert.Equal(label, SharingScoring.Label(score));
        Assert.Equal(cssClass, SharingScoring.CssClass(score));
    }

    [Fact]
    public void Score_is_clamped_between_0_and_100()
    {
        Assert.Equal(100, SharingScoring.Score(90, 5000m, 1, 0, 0, 0));
        Assert.Equal(0, SharingScoring.Score(5, null, 0, 0, 0, 5));
    }
}
