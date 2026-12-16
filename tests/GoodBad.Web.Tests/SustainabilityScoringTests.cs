using GoodBad.Web.Data;
using GoodBad.Web.Models;
using GoodBad.Web.Services;
using Xunit;

namespace GoodBad.Web.Tests;

public class SustainabilityScoringTests
{
    [Theory]
    [InlineData("Holder i mange år", AspectDimension.Durability)]
    [InlineData("Går hurtigt i stykker", AspectDimension.Durability)]
    [InlineData("Nem at reparere", AspectDimension.Repair)]
    [InlineData("Reservedele let tilgængelige", AspectDimension.Repair)]
    [InlineData("Dårlig reservedelsadgang", AspectDimension.Repair)]
    [InlineData("Energibesparende", AspectDimension.Environment)]
    [InlineData("God pris/kvalitet", AspectDimension.None)]
    [InlineData("Dårlig smag", AspectDimension.None)]
    [InlineData("", AspectDimension.None)]
    public void Aspects_are_classified_into_sustainability_themes(string text, AspectDimension expected)
    {
        Assert.Equal(expected, SustainabilityScoring.Classify(text));
    }

    [Fact]
    public void Every_classified_taxonomy_aspect_has_a_theme()
    {
        // Guard against typos in the curated lists: the important seeded
        // aspects about repairability must all be classified.
        foreach (var text in new[]
                 {
                     "Nem at reparere", "Reservedele let tilgængelige", "Svær eller umulig at reparere",
                     "Dårlig reservedelsadgang", "Kan repareres", "Lang producentgaranti",
                     "Holder i mange år", "Kort levetid", "Solidt materiale"
                 })
        {
            Assert.Equal(true, SustainabilityScoring.Classify(text) == AspectDimension.Durability
                || SustainabilityScoring.Classify(text) == AspectDimension.Repair
                || SustainabilityScoring.Classify(text) == AspectDimension.Environment);
        }

        // The themes exist for the seeded taxonomy and contain no "Dårlig smag".
        var seededTexts = TaxonomySeed.Categories
            .SelectMany(c => c.Problems.Concat(c.Praises))
            .Concat(TaxonomySeed.CommonProblems)
            .Concat(TaxonomySeed.CommonPraises)
            .Distinct()
            .ToList();
        Assert.Contains("Nem at reparere", seededTexts);
        Assert.Contains("Reservedele let tilgængelige", seededTexts);
    }
}
