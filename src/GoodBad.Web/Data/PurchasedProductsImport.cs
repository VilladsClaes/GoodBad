using GoodBad.Web.Models;
using GoodBad.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace GoodBad.Web.Data;

/// <summary>
/// The products the owner has written about in OneNote: invoices and receipts in
/// "Indbo Kvitteringer køb produkter ting", plus the household inventory and the
/// product pages in "Hjemmet Saralystparken" and "Drømmehuset". They are added on
/// startup, so every product the owner has written about exists on GoodBad and can
/// be rated later. Idempotent: a product with the same slug is left alone, so the
/// owner can edit it in /Admin without the next deploy overwriting the changes.
/// </summary>
public static class PurchasedProductsImport
{
    public sealed record Entry(
        string Name,
        string Slug,
        string? Brand,
        string CategorySlug,
        string? ModelNumber,
        string? ImageUrl,
        string Description,
        decimal? PriceDkk = null);

    public static readonly Entry[] Entries =
    {
        new("Logitech MX Master 4 (Graphite)", "logitech-mx-master-4-graphite", "Logitech", "computere-tablets",
            "910-007562", "/images/products/logitech-mx-master-4-graphite.jpg",
            "Trådløs ergonomisk mus med 8K DPI-sensor, MagSpeed-hjul, Actions Ring og op til 70 dages batteri. " +
            "Købt 1. marts 2026 hos Logitech.dk: ordre #DK00053777, 999,00 kr. " +
            "Kilde i OneNote: siden \"Computermus MX Master 4\" i sektionen \"Indbo Kvitteringer køb produkter ting\".",
            999m),

        new("Logitech MX transporttaske (grå/sort)", "logitech-mx-transporttaske", "Logitech", "tasker-rygsaekke",
            null, null,
            "Transporttaske til MX-musene. Fulgt gratis med ordre #DK00053777 (1. marts 2026); normalpris 139,00 kr. " +
            "Kilde i OneNote: samme ordrebekræftelse som MX Master 4."),

        new("Bosch MaxoMixx MS8CM6110 stavblender", "bosch-maxomixx-ms8cm6110", "Bosch", "blendere-koekkenmaskiner",
            "MS8CM6110", "/images/products/bosch-maxomixx-ms8cm6110.jpg",
            "Stavblender med 1000 W, 12 hastigheder, turbo og QuattroBlade Pro i rustfrit stål. " +
            "Købt 11. maj 2022 hos happii.dk for 920,00 kr. på faktura 11832566. " +
            "Sendt retur i april 2023, fordi stavkoblingen blev løs (plastikkoblingen kunne ikke holde). " +
            "Kilde i OneNote: siden \"Stavblender\" i \"Hjemmet Saralystparken Regnskab Husholdning\".",
            920m),

        new("GP CR2032 knapcellebatteri", "gp-cr2032-knapcellebatteri", "GP", "kabler-opladere-batterier",
            "CR2032", "/images/products/gp-cr2032-knapcellebatteri.jpg",
            "Lithium-knapcelle, 3 V, til fjernbetjeninger, ure, sensorer og små apparater. " +
            "Købt 11. maj 2022 hos happii.dk (49,60 kr.) på faktura 11832566. " +
            "Kilde i OneNote: faktura 11832566 på siden \"Stavblender\".",
            49.60m),

        new("GP CR2016 knapcellebatteri", "gp-cr2016-knapcellebatteri", "GP", "kabler-opladere-batterier",
            "CR2016", null,
            "Lithium-knapcelle, 3 V, i blisterpakning. Købt 11. maj 2022 hos happii.dk sammen med CR2032. " +
            "Kilde i OneNote: faktura 11832566 på siden \"Stavblender\"."),

        new("NOBO overheadfilm A4 til inkjet", "nobo-overheadfilm-a4-inkjet", "NOBO", "papir-notesboeger",
            null, null,
            "A4-overheadfilm til inkjetprinter, stribe kort. Købt 11. maj 2022 hos happii.dk for 40,80 kr. " +
            "på faktura 11832566. Kilde i OneNote: faktura 11832566 på siden \"Stavblender\".",
            40.80m),

        new("Kliktæller (optællingsknap)", "kliktaeller-optaellingsknap", null, "skoleudstyr-tasker",
            null, "/images/products/kliktaeller-optaellingsknap.jpg",
            "Håndtæller til undervisning. Noten i OneNote bruger den til legen \"hvem kan hurtigst klikke sig til 37?\" " +
            "og kalder den lærerværktøj. Tæller til 9999 og nulstilles med knappen i siden. " +
            "Kilde i OneNote: siden \"Klikker / optællingsknap / kliktæller\" med foto i sektionen " +
            "\"Indbo Kvitteringer køb produkter ting\"."),

        new("Bosch Flexxo Gen2 Serie 4 støvsuger", "bosch-flexxo-gen2-serie-4", "Bosch", "stoevsugere-gulvpleje",
            "Flexxo Gen2 (Serie 4, 23Vmax)", null,
            "Ledningsfri støvsuger med posefri beholder og ladestander. Står i OneNote som \"vores næste støvsuger\", " +
            "altså et ønske og ikke et køb endnu. Fordele fra noten: godt sug, batteri til en hel gennemgående " +
            "støvsugning, posefri og sparer poser. Ulemper: opladeren har gammeldags stik og er langsom, " +
            "den roterende kost fyldes med hår, og den er ikke smal nok til at komme ind under kommode og reol. " +
            "Kilde i OneNote: siden \"Støvsuger\" i \"Praktisk\"."),

        new("Toastmaskine", "toastmaskine", null, "koekkenredskaber-utensilier",
            null, null,
            "Toastmaskine i husstanden. Står på indbo-listen \"Vores indbo / vores ejendele / vores ting\" og har " +
            "sin egen side i kvitteringssektionen. Der er endnu ingen mærke, model eller kvittering på siden. " +
            "Kilde i OneNote: \"Indbo Kvitteringer køb produkter ting\" og \"Hjemmet Saralystparken\"."),

        new("Isterningemaskine", "isterningemaskine", null, "koekkenredskaber-utensilier",
            null, null,
            "Isterningemaskine i husstanden. Siden i OneNote er oprettet 28. juli 2026, men har endnu ingen tekst, " +
            "foto eller kvittering. Tilføj mærke og model, når du kender dem. " +
            "Kilde i OneNote: siden \"isterningemaskine\" i \"Indbo Kvitteringer køb produkter ting\"."),

        new("Selvsugende vandpumpe", "selvsugende-vandpumpe", null, "vanding-sprinklere",
            null, null,
            "Selvsugende vandpumpe med trykafbryder, manometer og indbygget termobeskyttelse, til vanding fra brønd " +
            "eller beholder. Manualen advarer mod tørkørsel og mod vand over 40 °C. " +
            "Kilde i OneNote: siden \"Vandpumpe\" i \"Indbo Kvitteringer køb produkter ting\", hvor manualen er scannet ind."),

        new("Pålægsmaskine (pålægsskærer)", "paelaegsmaskine", null, "koekkenredskaber-utensilier",
            null, null,
            "Pålægsmaskine med justerbar skive, købt i maj 2026. Noterne i OneNote siger, at man også kan skære " +
            "brunkagedej ud på den, og kartoffelskiver til chips. Siden har fotos og en PDF med vejledning. " +
            "Kilde i OneNote: siden \"Pålægsmaskine\" i \"Indbo Kvitteringer køb produkter ting\"."),

        new("Autostol (barnestol)", "autostol-barnestol", null, "autostole-baereseler",
            null, null,
            "Autostol til barnet. Siden i OneNote indeholder tre scannede sider af vejledningen (oprettet 3. august 2025). " +
            "Mærke og model står ikke i noten endnu. " +
            "Kilde i OneNote: siden \"Autostol\" i \"Hjemmet Saralystparken Regnskab Husholdning\"."),

        new("Tandbørste", "tandboerste", null, "mundpleje",
            null, null,
            "Tandbørste fra husstanden, med foto i OneNote. Der er endnu ingen mærke, model eller kvittering. " +
            "Kilde i OneNote: siden \"tandbørste\" i \"Praktisk\".")
    };

    /// <summary>Adds the products that are missing. Returns how many were added.</summary>
    public static async Task<int> ImportAsync(AppDbContext db)
    {
        var categories = await db.Categories.ToDictionaryAsync(c => c.Slug);
        if (categories.Count == 0)
        {
            return 0;
        }

        var brands = await db.Brands.ToDictionaryAsync(b => b.Slug);
        var knownSlugs = (await db.Products.Select(p => p.Slug).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var added = 0;

        foreach (var entry in Entries)
        {
            if (knownSlugs.Contains(entry.Slug))
            {
                continue;
            }

            if (!categories.TryGetValue(entry.CategorySlug, out var category))
            {
                continue;
            }

            Brand? brand = null;
            if (!string.IsNullOrWhiteSpace(entry.Brand))
            {
                var brandSlug = SlugHelper.Slugify(entry.Brand);
                if (!brands.TryGetValue(brandSlug, out brand))
                {
                    brand = new Brand { Name = entry.Brand, Slug = brandSlug };
                    db.Brands.Add(brand);
                    brands[brandSlug] = brand;
                }
            }

            db.Products.Add(new Product
            {
                Name = entry.Name,
                Slug = entry.Slug,
                Description = entry.Description,
                ModelNumber = entry.ModelNumber,
                PriceDkk = entry.PriceDkk,
                ImageUrl = entry.ImageUrl,
                Category = category,
                Brand = brand,
                CreatedAt = DateTime.UtcNow
            });

            knownSlugs.Add(entry.Slug);
            added++;
        }

        if (added > 0)
        {
            await db.SaveChangesAsync();
        }

        await BackfillPricesAsync(db);

        return added;
    }

    /// <summary>Adds the price to products that were imported before the price was stored.</summary>
    private static async Task BackfillPricesAsync(AppDbContext db)
    {
        var prices = Entries
            .Where(e => e.PriceDkk is not null)
            .ToDictionary(e => e.Slug, e => e.PriceDkk!.Value, StringComparer.OrdinalIgnoreCase);
        if (prices.Count == 0)
        {
            return;
        }

        var slugs = prices.Keys.ToList();
        var existing = await db.Products.Where(p => p.PriceDkk == null && slugs.Contains(p.Slug)).ToListAsync();
        if (existing.Count == 0)
        {
            return;
        }

        foreach (var product in existing)
        {
            product.PriceDkk = prices[product.Slug];
        }

        await db.SaveChangesAsync();
    }
}
