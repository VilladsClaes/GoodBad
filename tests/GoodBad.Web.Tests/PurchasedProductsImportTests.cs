using GoodBad.Web.Data;
using GoodBad.Web.Services;
using Xunit;

namespace GoodBad.Web.Tests;

/// <summary>
/// The import silently skips an entry with an unknown category or a duplicate slug,
/// so the data is checked here instead of at runtime.
/// </summary>
public class PurchasedProductsImportTests
{
    private static HashSet<string> KnownCategorySlugs() =>
        TaxonomySeed.Categories
            .SelectMany(c => c.Children.Append(c.Name))
            .Select(SlugHelper.Slugify)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

    [Fact]
    public void Every_imported_product_uses_an_existing_category()
    {
        var known = KnownCategorySlugs();
        var unknown = PurchasedProductsImport.Entries
            .Where(e => !known.Contains(e.CategorySlug))
            .Select(e => $"{e.Slug} -> {e.CategorySlug}")
            .ToList();

        Assert.Empty(unknown);
    }

    [Fact]
    public void Slugs_are_unique()
    {
        var duplicates = PurchasedProductsImport.Entries
            .GroupBy(e => e.Slug, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToList();

        Assert.Empty(duplicates);
    }

    [Fact]
    public void Every_local_product_photo_exists()
    {
        var webRoot = Path.Combine(FindRepositoryRoot(), "src", "GoodBad.Web", "wwwroot");
        var missing = PurchasedProductsImport.Entries
            .Select(e => e.ImageUrl)
            .Where(url => url is not null && url.StartsWith("/images/", StringComparison.Ordinal))
            .Select(url => url!)
            .Where(url => !File.Exists(Path.Combine(webRoot, url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar))))
            .ToList();

        Assert.Empty(missing);
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "GoodBad.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName
            ?? throw new InvalidOperationException("Kunne ikke finde repository-roden (GoodBad.sln).");
    }
}
