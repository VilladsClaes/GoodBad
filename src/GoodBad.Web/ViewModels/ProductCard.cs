using System.Globalization;
using GoodBad.Web.Services;

namespace GoodBad.Web.ViewModels;

/// <summary>
/// Lightweight projection of a product for list/grid pages, including the
/// aggregate review signal used to rank the platform.
/// </summary>
public record ProductCard(
    int Id,
    string Name,
    string Slug,
    string? ImageUrl,
    string? BrandName,
    string? BrandSlug,
    string? BrandLogoUrl,
    string? BrandWebsiteUrl,
    string CategoryName,
    string CategorySlug,
    bool IsRecommended,
    int ReviewCount,
    int GoodCount,
    int BadCount,
    decimal? PriceDkk,
    int Popularity,
    int SustainabilityPraiseCount,
    int SustainabilityProblemCount,
    int FixCount,
    int CategoryShareability,
    int UsageRarelyCount,
    int UsageMonthlyCount,
    int UsageWeeklyCount,
    int UsageDailyCount)
{
    /// <summary>
    /// Bayesian ("true") score from 0-100. A product with a few good reviews is
    /// not automatically better than one with many, which is what we want for a
    /// platform that rewards long-term durability.
    /// </summary>
    public double Score => ReviewCount == 0
        ? 0
        : Math.Round(100.0 * (GoodCount + 3) / (ReviewCount + 6), 1);

    /// <summary>
    /// The sustainability parameter (0-100): quality plus signals about how long
    /// the product lasts and whether it can be repaired or get new parts.
    /// Null when the product has no reviews yet.
    /// </summary>
    public double? SustainabilityScore => SustainabilityScoring.Apply(
        Score, ReviewCount > 0, SustainabilityPraiseCount, SustainabilityProblemCount);

    public string SustainabilityLabel => SustainabilityScoring.Label(SustainabilityScore);

    public string SustainabilityCssClass => SustainabilityScoring.CssClass(SustainabilityScore);

    /// <summary>
    /// Deleøkonomi-parameteren (0-100): hvor dumt er det at eje produktet selv?
    /// Høj score = lån det af en ven; lav score = køb det selv.
    /// </summary>
    public double ShareScore => SharingScoring.Score(
        CategoryShareability, PriceDkk, UsageRarelyCount, UsageMonthlyCount, UsageWeeklyCount, UsageDailyCount);

    public string SharingLabel => SharingScoring.Label(ShareScore);

    public string SharingCssClass => SharingScoring.CssClass(ShareScore);

    public int BadPercent => ReviewCount == 0 ? 0 : (int)Math.Round(100.0 * BadCount / ReviewCount);

    public string ScoreCssClass => Score switch
    {
        >= 80 => "score-great",
        >= 60 => "score-ok",
        >= 40 => "score-poor",
        _ => "score-bad"
    };

    /// <summary>Price formatted for Danish readers, or null when the price is unknown.</summary>
    public string? PriceText => PriceDkk is decimal price
        ? price == decimal.Truncate(price)
            ? price.ToString("N0", new CultureInfo("da-DK")) + " kr."
            : price.ToString("N2", new CultureInfo("da-DK")) + " kr."
        : null;
}

/// <summary>One product in the sustainability/quality/popularity quadrant chart.</summary>
public record QuadrantPoint(
    int Id,
    string Name,
    string Slug,
    string? BrandName,
    string CategoryName,
    decimal? PriceDkk,
    double Score,
    double SustainabilityScore,
    double ShareScore,
    int Popularity,
    int ReviewCount,
    bool IsRecommended,
    string? ImageUrl)
{
    public string? PriceText => PriceDkk is decimal price
        ? price == decimal.Truncate(price)
            ? price.ToString("N0", new CultureInfo("da-DK")) + " kr."
            : price.ToString("N2", new CultureInfo("da-DK")) + " kr."
        : null;

    public string SustainabilityLabel => SustainabilityScoring.Label(SustainabilityScore);

    public string SustainabilityCssClass => SustainabilityScoring.CssClass(SustainabilityScore);

    public string SharingLabel => SharingScoring.Label(ShareScore);

    public string SharingCssClass => SharingScoring.CssClass(ShareScore);
}
