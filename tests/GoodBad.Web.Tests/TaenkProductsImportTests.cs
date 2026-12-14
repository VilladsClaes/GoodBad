using GoodBad.Web.Data;
using GoodBad.Web.Services;
using Xunit;

namespace GoodBad.Web.Tests;

/// <summary>
/// The Tænk import also skips an entry with an unknown category, so the harvested
/// data is checked here instead of at runtime.
/// </summary>
public class TaenkProductsImportTests
{
    private static HashSet<string> KnownCategorySlugs() =>
        TaxonomySeed.Categories
            .SelectMany(c => c.Children.Append(c.Name))
            .Select(SlugHelper.Slugify)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

    [Fact]
    public void The_harvest_has_products()
    {
        Assert.True(TaenkProductsImport.LoadEntries().Count > 200,
            $"Kun {TaenkProductsImport.LoadEntries().Count} produkter i taenk-products.csv.");
    }

    [Fact]
    public void Every_imported_product_uses_an_existing_category()
    {
        var known = KnownCategorySlugs();
        var unknown = TaenkProductsImport.LoadEntries()
            .Where(e => !known.Contains(e.CategorySlug))
            .Select(e => e.CategorySlug)
            .Distinct()
            .ToList();

        Assert.Empty(unknown);
    }

    [Fact]
    public void Every_product_has_a_name_and_a_test_link()
    {
        var broken = TaenkProductsImport.LoadEntries()
            .Where(e => (e.Brand.Length == 0 && e.Model.Length == 0) || !e.TestUrl.StartsWith("https://taenk.dk/test/", StringComparison.Ordinal))
            .ToList();

        Assert.Empty(broken);
    }

    [Fact]
    public void Almost_every_product_gets_its_own_slug()
    {
        var entries = TaenkProductsImport.LoadEntries();
        var unique = entries
            .Select(e => SlugHelper.Slugify((e.Brand + " " + e.Model).Trim()))
            .Where(slug => slug.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count();

        // Tænk writes the brand in two ways on some pages ("Salling" + "FRI ..."
        // and "Salling Fri" + "..."), which gives the same product the same slug.
        // The importer keeps the first one and skips the rest, so allow a few.
        Assert.True(unique >= (int)(entries.Count * 0.99),
            $"Kun {unique} unikke slugs til {entries.Count} produkter.");
    }
}
