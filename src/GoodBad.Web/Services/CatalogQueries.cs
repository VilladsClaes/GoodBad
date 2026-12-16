using GoodBad.Web.Models;
using GoodBad.Web.ViewModels;

namespace GoodBad.Web.Services;

public static class CatalogQueries
{
    /// <summary>Projects products into the lightweight card projection used in lists.</summary>
    public static IQueryable<ProductCard> ToCards(this IQueryable<Product> query)
        => query.Select(p => new ProductCard(
            p.Id,
            p.Name,
            p.Slug,
            p.ImageUrl,
            p.Brand != null ? p.Brand.Name : null,
            p.Brand != null ? p.Brand.Slug : null,
            p.Brand != null ? p.Brand.LogoUrl : null,
            p.Brand != null ? p.Brand.WebsiteUrl : null,
            p.Category.Name,
            p.Category.Slug,
            p.IsRecommended,
            p.Reviews.Count(r => !r.IsHidden),
            p.Reviews.Count(r => !r.IsHidden && r.Verdict == Verdict.Good),
            p.Reviews.Count(r => !r.IsHidden && r.Verdict == Verdict.Bad),
            p.PriceDkk,
            p.Reviews.Count(r => !r.IsHidden)
                + p.Reviews.SelectMany(r => r.Votes).Count()
                + p.ListItems.Count(i => !i.ProductList.IsHidden),
            p.Reviews.Where(r => !r.IsHidden).SelectMany(r => r.Aspects)
                .Count(ra => ra.Aspect.Dimension != AspectDimension.None && ra.Aspect.Kind == AspectKind.Praise),
            p.Reviews.Where(r => !r.IsHidden).SelectMany(r => r.Aspects)
                .Count(ra => ra.Aspect.Dimension != AspectDimension.None && ra.Aspect.Kind == AspectKind.Problem),
            p.Fixes.Count(f => !f.IsHidden),
            p.Category.Shareability,
            p.Reviews.Count(r => !r.IsHidden && r.UsageFrequency == UsageFrequency.Rarely),
            p.Reviews.Count(r => !r.IsHidden && r.UsageFrequency == UsageFrequency.Monthly),
            p.Reviews.Count(r => !r.IsHidden && r.UsageFrequency == UsageFrequency.Weekly),
            p.Reviews.Count(r => !r.IsHidden && r.UsageFrequency == UsageFrequency.Daily)));
}
