using System.Globalization;
using System.Text;
using GoodBad.Web.Models;
using GoodBad.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace GoodBad.Web.Data;

/// <summary>
/// Creates the products that Forbrugerrådet Tænk lists in its public tests, so the
/// catalogue on GoodBad covers the products a buyer will actually compare.
///
/// Only public facts are imported: brand, model, the price stated on the test page
/// and a link to the test. Tænk's scores, verdicts and review text are paid content
/// and are not copied; the owner can add a GoodBad review of each product later.
///
/// The data comes from tools/taenk_harvest.py, which reads the public test pages,
/// and is embedded in the assembly as taenk-products.csv.
/// </summary>
public static class TaenkProductsImport
{
    private const string ResourceName = "GoodBad.Web.Data.taenk-products.csv";

    public sealed record Entry(
        string TestSlug,
        string TestTitle,
        string TestDate,
        string TestUrl,
        string CategorySlug,
        string Brand,
        string Model,
        string Price,
        string ProductUrl);

    /// <summary>The harvested rows. Read once from the embedded CSV file.</summary>
    public static IReadOnlyList<Entry> LoadEntries()
    {
        using var stream = typeof(TaenkProductsImport).Assembly.GetManifestResourceStream(ResourceName);
        if (stream is null)
        {
            return Array.Empty<Entry>();
        }

        using var reader = new StreamReader(stream, Encoding.UTF8);
        var rows = ParseCsv(reader.ReadToEnd());
        if (rows.Count < 2)
        {
            return Array.Empty<Entry>();
        }

        var entries = new List<Entry>(rows.Count - 1);
        foreach (var row in rows.Skip(1))
        {
            // test_slug, test_title, test_date, test_url, category_slug, brand, model, price, product_url
            if (row.Count < 9)
            {
                continue;
            }

            var brand = row[5].Trim();
            var model = row[6].Trim();
            if (brand.Length == 0 && model.Length == 0)
            {
                continue;
            }

            entries.Add(new Entry(row[0].Trim(), row[1].Trim(), row[2].Trim(), row[3].Trim(),
                row[4].Trim(), brand, model, row[7].Trim(), row[8].Trim()));
        }

        return entries;
    }

    /// <summary>Adds the products that are missing. Returns how many were added.</summary>
    public static async Task<int> ImportAsync(AppDbContext db)
    {
        var entries = LoadEntries();
        if (entries.Count == 0)
        {
            return 0;
        }

        var categories = await db.Categories.ToDictionaryAsync(c => c.Slug);
        if (categories.Count == 0)
        {
            return 0;
        }

        var brands = await db.Brands.ToDictionaryAsync(b => b.Slug);
        var knownSlugs = (await db.Products.Select(p => p.Slug).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var added = 0;

        foreach (var entry in entries)
        {
            if (!categories.TryGetValue(entry.CategorySlug, out var category))
            {
                continue;
            }

            var name = BuildName(entry);
            var slug = SlugHelper.Slugify(name);
            if (slug.Length == 0 || knownSlugs.Contains(slug))
            {
                continue;
            }

            Brand? brand = null;
            if (entry.Brand.Length > 0)
            {
                var brandSlug = SlugHelper.Slugify(entry.Brand);
                if (brandSlug.Length > 0)
                {
                    if (!brands.TryGetValue(brandSlug, out brand))
                    {
                        brand = new Brand { Name = Truncate(entry.Brand, 120), Slug = Truncate(brandSlug, 140) };
                        db.Brands.Add(brand);
                        brands[brandSlug] = brand;
                    }
                }
            }

            db.Products.Add(new Product
            {
                Name = Truncate(name, 160),
                Slug = Truncate(slug, 180),
                Description = BuildDescription(entry),
                ModelNumber = entry.Model.Length > 0 ? Truncate(entry.Model, 80) : null,
                PriceDkk = ParsePrice(entry.Price),
                Category = category,
                Brand = brand,
                CreatedAt = DateTime.UtcNow
            });

            knownSlugs.Add(slug);
            added++;

            // Shared hosting: commit in blocks so one large insert cannot time out.
            if (added % 250 == 0)
            {
                await db.SaveChangesAsync();
            }
        }

        if (added % 250 != 0)
        {
            await db.SaveChangesAsync();
        }

        await BackfillPricesAsync(db, entries);

        return added;
    }

    /// <summary>
    /// Fills in the price for products that were imported before the price was
    /// stored. Runs once; after that only a handful of rows have no price.
    /// </summary>
    private static async Task BackfillPricesAsync(AppDbContext db, IReadOnlyList<Entry> entries)
    {
        var pricesBySlug = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in entries)
        {
            var slug = SlugHelper.Slugify(BuildName(entry));
            if (slug.Length == 0 || pricesBySlug.ContainsKey(slug))
            {
                continue;
            }

            if (ParsePrice(entry.Price) is decimal price)
            {
                pricesBySlug[slug] = price;
            }
        }

        if (pricesBySlug.Count == 0)
        {
            return;
        }

        var missing = await db.Products.Where(p => p.PriceDkk == null).ToListAsync();
        var updated = 0;
        foreach (var product in missing)
        {
            if (pricesBySlug.TryGetValue(product.Slug, out var price))
            {
                product.PriceDkk = price;
                updated++;
                if (updated % 500 == 0)
                {
                    await db.SaveChangesAsync();
                }
            }
        }

        if (updated % 500 != 0)
        {
            await db.SaveChangesAsync();
        }
    }

    /// <summary>The harvested price is a whole number of kroner; empty when Tænk gives none.</summary>
    public static decimal? ParsePrice(string value)
        => int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var price) && price > 0
            ? price
            : null;

    private static string BuildName(Entry entry)
    {
        var name = (entry.Brand + " " + entry.Model).Trim();
        return name.Length > 0 ? name : entry.TestTitle;
    }

    private static string BuildDescription(Entry entry)
    {
        var text = new StringBuilder();
        text.Append("Produkt fra Forbrugerrådet Tænks test \"").Append(entry.TestTitle).Append('"');
        if (entry.TestDate.Length > 0)
        {
            text.Append(" (").Append(entry.TestDate).Append(')');
        }

        text.Append(". ");
        if (ParsePrice(entry.Price) is decimal price)
        {
            text.Append("Pris i testen: ").Append(price.ToString("N0", new CultureInfo("da-DK"))).Append(" kr. ");
        }

        text.Append("GoodBad har endnu ingen anmeldelse af produktet, så vurderingen er din. ");
        text.Append("Tænks testresultater kræver medlemskab og er ikke gengivet her. ");
        if (entry.TestUrl.Length > 0)
        {
            text.Append("Se testen hos Tænk: ").Append(entry.TestUrl);
        }

        return Truncate(text.ToString().Trim(), 4000);
    }

    private static string Truncate(string value, int max)
        => value.Length <= max ? value : value[..max];

    /// <summary>Minimal RFC 4180 reader: the harvester only writes plain and quoted fields.</summary>
    private static List<List<string>> ParseCsv(string text)
    {
        var rows = new List<List<string>>();
        var row = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    field.Append(c);
                }

                continue;
            }

            switch (c)
            {
                case '"':
                    inQuotes = true;
                    break;
                case ',':
                    row.Add(field.ToString());
                    field.Clear();
                    break;
                case '\r':
                    break;
                case '\n':
                    row.Add(field.ToString());
                    field.Clear();
                    row.RemoveAll(f => f.Length == 0 && row.Count == 1);
                    if (row.Count > 0 && !(row.Count == 1 && row[0].Length == 0))
                    {
                        rows.Add(row);
                    }

                    row = new List<string>();
                    break;
                default:
                    field.Append(c);
                    break;
            }
        }

        if (field.Length > 0 || row.Count > 0)
        {
            row.Add(field.ToString());
            rows.Add(row);
        }

        return rows;
    }
}
