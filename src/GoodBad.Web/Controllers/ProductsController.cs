using GoodBad.Web.Data;
using GoodBad.Web.Models;
using GoodBad.Web.Services;
using GoodBad.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GoodBad.Web.Controllers;

public class ProductsController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ImageStorageService _images;

    public ProductsController(AppDbContext db, UserManager<ApplicationUser> userManager, ImageStorageService images)
    {
        _db = db;
        _userManager = userManager;
        _images = images;
    }

    public async Task<IActionResult> Index(
        string? q, int? categoryId, int? brandId, decimal? minPrice, decimal? maxPrice,
        string? rated, string? sharing, string? sort, string? view, int page = 1)
    {
        const int pageSize = 48;
        const int chartLimit = 300;
        var ratedOnly = rated == "1" || string.Equals(rated, "true", StringComparison.OrdinalIgnoreCase);
        var sharingFilter = sharing is "borrow" or "maybe" ? sharing : null;
        var requestedView = string.IsNullOrEmpty(view)
            ? (!string.IsNullOrWhiteSpace(q) ? "liste" : "kort")
            : view;
        var viewMode = string.Equals(requestedView, "liste", StringComparison.OrdinalIgnoreCase) ? "liste" : "kort";

        var query = _db.Products.Where(p => !p.IsHidden);

        if (!string.IsNullOrWhiteSpace(q))
        {
            query = query.Where(p =>
                p.Name.Contains(q) ||
                (p.Brand != null && p.Brand.Name.Contains(q)) ||
                (p.ModelNumber != null && p.ModelNumber.Contains(q)) ||
                (p.Description != null && p.Description.Contains(q)));
        }

        if (categoryId.HasValue)
        {
            var childIds = await _db.Categories
                .Where(c => c.ParentId == categoryId)
                .Select(c => c.Id)
                .ToListAsync();
            var ids = childIds.Append(categoryId.Value).ToList();
            query = query.Where(p => ids.Contains(p.CategoryId));
        }

        if (brandId.HasValue)
        {
            query = query.Where(p => p.BrandId == brandId);
        }

        if (minPrice.HasValue)
        {
            var min = minPrice.Value;
            query = query.Where(p => p.PriceDkk != null && p.PriceDkk >= min);
        }

        if (maxPrice.HasValue)
        {
            var max = maxPrice.Value;
            query = query.Where(p => p.PriceDkk != null && p.PriceDkk <= max);
        }

        if (ratedOnly)
        {
            query = query.Where(p => p.Reviews.Any(r => !r.IsHidden));
        }

        query = FilterSharing(query, sharingFilter);

        var totalCount = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);

        var products = await ApplySort(query, sort)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToCards()
            .ToListAsync();

        // The quadrant chart needs a quality score, which only reviewed products have.
        var reviewedQuery = query.Where(p => p.Reviews.Any(r => !r.IsHidden));
        var chartTotal = ratedOnly ? totalCount : await reviewedQuery.CountAsync();
        var chartCards = await ApplySort(reviewedQuery, sort)
            .Take(chartLimit)
            .ToCards()
            .ToListAsync();

        var model = new ProductBrowseViewModel
        {
            Products = products,
            ChartPoints = chartCards.Select(c => new QuadrantPoint(
                c.Id, c.Name, c.Slug, c.BrandName, c.CategoryName, c.PriceDkk,
                c.Score, c.SustainabilityScore ?? 0, c.ShareScore, c.Popularity, c.ReviewCount, c.IsRecommended, c.ImageUrl)).ToList(),
            Query = q,
            CategoryId = categoryId,
            BrandId = brandId,
            MinPrice = minPrice,
            MaxPrice = maxPrice,
            RatedOnly = ratedOnly,
            Sharing = sharingFilter,
            Sort = sort,
            ViewMode = viewMode,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
            ChartTotal = chartTotal,
            UnscoredCount = Math.Max(0, totalCount - chartTotal),
            Categories = await _db.Categories
                .Include(c => c.Children)
                .Where(c => c.ParentId == null)
                .OrderBy(c => c.SortOrder)
                .ToListAsync(),
            Brands = await _db.Brands
                .Where(b => b.Products.Any(p => !p.IsHidden))
                .OrderBy(b => b.Name)
                .ToListAsync()
        };

        return View(model);
    }

    private static IOrderedQueryable<Product> ApplySort(IQueryable<Product> query, string? sort) => sort switch
    {
        // Bayesian quality score, same weighting as ProductCard.Score. Reviewed products always come first.
        "quality" => query
            .OrderByDescending(p => p.Reviews.Any(r => !r.IsHidden))
            .ThenByDescending(p => (p.Reviews.Count(r => !r.IsHidden && r.Verdict == Verdict.Good) + 3.0) /
                                    (p.Reviews.Count(r => !r.IsHidden) + 6.0))
            .ThenByDescending(p => p.Reviews.Count(r => !r.IsHidden))
            .ThenBy(p => p.Name),
        "warnings" => query
            .OrderByDescending(p => p.Reviews.Count(r => !r.IsHidden && r.Verdict == Verdict.Bad))
            .ThenByDescending(p => p.Reviews.Count(r => !r.IsHidden))
            .ThenBy(p => p.Name),
        "recommended" => query
            .OrderByDescending(p => p.IsRecommended)
            .ThenByDescending(p => p.Reviews.Count(r => !r.IsHidden && r.Verdict == Verdict.Good))
            .ThenBy(p => p.Name),
        "price_asc" => query
            .OrderBy(p => p.PriceDkk == null)
            .ThenBy(p => p.PriceDkk)
            .ThenBy(p => p.Name),
        "price_desc" => query
            .OrderBy(p => p.PriceDkk == null)
            .ThenByDescending(p => p.PriceDkk)
            .ThenBy(p => p.Name),
        "name" => query.OrderBy(p => p.Name),
        "newest" => query.OrderByDescending(p => p.CreatedAt).ThenBy(p => p.Name),
        "sharing" => SharingSort(query),
        "popular" => query
            .OrderByDescending(p => p.Reviews.Count(r => !r.IsHidden)
                + p.Reviews.SelectMany(r => r.Votes).Count()
                + p.ListItems.Count(i => !i.ProductList.IsHidden))
            .ThenByDescending(p => p.Reviews.Count(r => !r.IsHidden && r.Verdict == Verdict.Good))
            .ThenBy(p => p.Name),
        // Default: score for bæredygtighed (holdbarhed, reparerbarhed og miljø), same weights as ProductCard.SustainabilityScore.
        _ => SustainabilitySort(query)
    };

    private static IOrderedQueryable<Product> SustainabilitySort(IQueryable<Product> query) => query
        .OrderByDescending(p => p.Reviews.Any(r => !r.IsHidden))
        .ThenByDescending(p =>
            (p.Reviews.Count(r => !r.IsHidden && r.Verdict == Verdict.Good) + 3.0) /
            (p.Reviews.Count(r => !r.IsHidden) + 6.0)
            + 0.06 * p.Reviews.Where(r => !r.IsHidden).SelectMany(r => r.Aspects)
                .Count(ra => ra.Aspect.Dimension != AspectDimension.None && ra.Aspect.Kind == AspectKind.Praise)
            - 0.08 * p.Reviews.Where(r => !r.IsHidden).SelectMany(r => r.Aspects)
                .Count(ra => ra.Aspect.Dimension != AspectDimension.None && ra.Aspect.Kind == AspectKind.Problem))
        .ThenByDescending(p => p.Reviews.Count(r => !r.IsHidden))
        .ThenBy(p => p.Name);

    // Same formula as SharingScoring.Score, written out so MySQL can sort and filter on it.
    private static IOrderedQueryable<Product> SharingSort(IQueryable<Product> query) => query
        .OrderByDescending(p =>
            p.Category.Shareability
            + (p.PriceDkk >= 1500m ? 30 : p.PriceDkk >= 700m ? 22 : p.PriceDkk >= 300m ? 14 : p.PriceDkk >= 100m ? 6 : 0)
            + (p.Reviews.Count(r => !r.IsHidden && r.UsageFrequency == UsageFrequency.Rarely) * 18.0
                + p.Reviews.Count(r => !r.IsHidden && r.UsageFrequency == UsageFrequency.Monthly) * 8.0
                - p.Reviews.Count(r => !r.IsHidden && r.UsageFrequency == UsageFrequency.Weekly) * 6.0
                - p.Reviews.Count(r => !r.IsHidden && r.UsageFrequency == UsageFrequency.Daily) * 12.0)
            / (p.Reviews.Count(r => !r.IsHidden && r.UsageFrequency != null) == 0
                ? 1.0
                : p.Reviews.Count(r => !r.IsHidden && r.UsageFrequency != null)))
        .ThenByDescending(p => p.PriceDkk ?? 0)
        .ThenBy(p => p.Name);

    private static IQueryable<Product> FilterSharing(IQueryable<Product> query, string? sharing)
    {
        if (sharing == "borrow")
        {
            return query.Where(p =>
                p.Category.Shareability
                + (p.PriceDkk >= 1500m ? 30 : p.PriceDkk >= 700m ? 22 : p.PriceDkk >= 300m ? 14 : p.PriceDkk >= 100m ? 6 : 0)
                + (p.Reviews.Count(r => !r.IsHidden && r.UsageFrequency == UsageFrequency.Rarely) * 18.0
                    + p.Reviews.Count(r => !r.IsHidden && r.UsageFrequency == UsageFrequency.Monthly) * 8.0
                    - p.Reviews.Count(r => !r.IsHidden && r.UsageFrequency == UsageFrequency.Weekly) * 6.0
                    - p.Reviews.Count(r => !r.IsHidden && r.UsageFrequency == UsageFrequency.Daily) * 12.0)
                / (p.Reviews.Count(r => !r.IsHidden && r.UsageFrequency != null) == 0
                    ? 1.0
                    : p.Reviews.Count(r => !r.IsHidden && r.UsageFrequency != null))
                >= 65);
        }

        if (sharing == "maybe")
        {
            return query.Where(p =>
                p.Category.Shareability
                + (p.PriceDkk >= 1500m ? 30 : p.PriceDkk >= 700m ? 22 : p.PriceDkk >= 300m ? 14 : p.PriceDkk >= 100m ? 6 : 0)
                + (p.Reviews.Count(r => !r.IsHidden && r.UsageFrequency == UsageFrequency.Rarely) * 18.0
                    + p.Reviews.Count(r => !r.IsHidden && r.UsageFrequency == UsageFrequency.Monthly) * 8.0
                    - p.Reviews.Count(r => !r.IsHidden && r.UsageFrequency == UsageFrequency.Weekly) * 6.0
                    - p.Reviews.Count(r => !r.IsHidden && r.UsageFrequency == UsageFrequency.Daily) * 12.0)
                / (p.Reviews.Count(r => !r.IsHidden && r.UsageFrequency != null) == 0
                    ? 1.0
                    : p.Reviews.Count(r => !r.IsHidden && r.UsageFrequency != null))
                >= 40
                && p.Category.Shareability
                + (p.PriceDkk >= 1500m ? 30 : p.PriceDkk >= 700m ? 22 : p.PriceDkk >= 300m ? 14 : p.PriceDkk >= 100m ? 6 : 0)
                + (p.Reviews.Count(r => !r.IsHidden && r.UsageFrequency == UsageFrequency.Rarely) * 18.0
                    + p.Reviews.Count(r => !r.IsHidden && r.UsageFrequency == UsageFrequency.Monthly) * 8.0
                    - p.Reviews.Count(r => !r.IsHidden && r.UsageFrequency == UsageFrequency.Weekly) * 6.0
                    - p.Reviews.Count(r => !r.IsHidden && r.UsageFrequency == UsageFrequency.Daily) * 12.0)
                / (p.Reviews.Count(r => !r.IsHidden && r.UsageFrequency != null) == 0
                    ? 1.0
                    : p.Reviews.Count(r => !r.IsHidden && r.UsageFrequency != null))
                < 65);
        }

        return query;
    }

    public async Task<IActionResult> Details(string slug)
    {
        var product = await _db.Products
            .Include(p => p.Brand)
            .Include(p => p.Category).ThenInclude(c => c.Parent)
            .Include(p => p.Reviews).ThenInclude(r => r.User)
            .Include(p => p.Reviews).ThenInclude(r => r.Aspects).ThenInclude(a => a.Aspect)
            .Include(p => p.Reviews).ThenInclude(r => r.Aspects).ThenInclude(a => a.Votes)
            .Include(p => p.Reviews).ThenInclude(r => r.Votes)
            .AsSplitQuery()
            .FirstOrDefaultAsync(p => p.Slug == slug && !p.IsHidden);

        if (product is null)
        {
            return NotFound();
        }

        var visibleReviews = product.Reviews.Where(r => !r.IsHidden).ToList();
        var aspectIds = visibleReviews.SelectMany(r => r.Aspects).Select(a => a.Id).ToList();
        var aspectVotes = await _db.ReviewAspectVotes
            .Where(v => aspectIds.Contains(v.ReviewAspectId))
            .Select(v => v.ReviewAspectId)
            .ToListAsync();

        var allAspects = visibleReviews.SelectMany(r => r.Aspects).ToList();

        var model = new ProductDetailsViewModel
        {
            Product = product,
            GoodReviews = product.Reviews.Where(r => !r.IsHidden && r.Verdict == Verdict.Good).OrderByDescending(r => r.Votes.Count(v => v.IsAgree)).ThenByDescending(r => r.CreatedAt).ToList(),
            BadReviews = product.Reviews.Where(r => !r.IsHidden && r.Verdict == Verdict.Bad).OrderByDescending(r => r.Votes.Count(v => v.IsAgree)).ThenByDescending(r => r.CreatedAt).ToList(),
            GoodCount = product.Reviews.Count(r => !r.IsHidden && r.Verdict == Verdict.Good),
            BadCount = product.Reviews.Count(r => !r.IsHidden && r.Verdict == Verdict.Bad),

            TopProblems = allAspects
                .Where(a => a.Aspect.Kind == AspectKind.Problem)
                .GroupBy(a => a.Aspect)
                .Select(g => new AspectTally(g.Key, g.Count(), g.Sum(a => aspectVotes.Count(id => id == a.Id))))
                .OrderByDescending(t => t.AgreeCount)
                .ThenByDescending(t => t.ReviewAspectCount)
                .ToList(),

            TopPraises = allAspects
                .Where(a => a.Aspect.Kind == AspectKind.Praise)
                .GroupBy(a => a.Aspect)
                .Select(g => new AspectTally(g.Key, g.Count(), g.Sum(a => aspectVotes.Count(id => id == a.Id))))
                .OrderByDescending(t => t.AgreeCount)
                .ThenByDescending(t => t.ReviewAspectCount)
                .ToList(),

            BuyThisInstead = await _db.ProductRecommendations
                .Include(r => r.AlternativeProduct).ThenInclude(p => p.Brand)
                .Include(r => r.AlternativeProduct).ThenInclude(p => p.Category)
                .Where(r => r.SourceProductId == product.Id)
                .ToListAsync(),

            BetterChoiceThan = await _db.ProductRecommendations
                .Include(r => r.SourceProduct).ThenInclude(p => p.Brand)
                .Include(r => r.SourceProduct).ThenInclude(p => p.Category)
                .Where(r => r.AlternativeProductId == product.Id)
                .ToListAsync(),

            AppearsInLists = await _db.ProductLists
                .Include(l => l.Category)
                .Where(l => !l.IsHidden && l.Intent == ListIntent.General && l.Items.Any(i => i.ProductId == product.Id))
                .ToListAsync(),

            AppearsInWishLists = await _db.ProductLists
                .Include(l => l.Owner)
                .Where(l => !l.IsHidden && l.Intent != ListIntent.General && l.Items.Any(i => i.ProductId == product.Id))
                .OrderBy(l => l.Intent)
                .ToListAsync(),

            Fixes = await _db.Fixes
                .Include(f => f.User)
                .Include(f => f.Votes)
                .Include(f => f.Review)
                .Where(f => f.ProductId == product.Id && !f.IsHidden)
                .OrderByDescending(f => f.Votes.Count)
                .ThenByDescending(f => f.CreatedAt)
                .ToListAsync()
        };

        var sustainabilityAspects = visibleReviews
            .SelectMany(r => r.Aspects)
            .Where(ra => ra.Aspect.Dimension != AspectDimension.None)
            .ToList();
        int PraiseOf(AspectDimension dimension) => sustainabilityAspects
            .Count(ra => ra.Aspect.Dimension == dimension && ra.Aspect.Kind == AspectKind.Praise);
        int ProblemOf(AspectDimension dimension) => sustainabilityAspects
            .Count(ra => ra.Aspect.Dimension == dimension && ra.Aspect.Kind == AspectKind.Problem);

        model.Sustainability = new SustainabilityBreakdown(
            visibleReviews.Count > 0,
            model.Score,
            PraiseOf(AspectDimension.Durability), ProblemOf(AspectDimension.Durability),
            PraiseOf(AspectDimension.Repair), ProblemOf(AspectDimension.Repair),
            PraiseOf(AspectDimension.Environment), ProblemOf(AspectDimension.Environment),
            product.Fixes.Count(f => !f.IsHidden));

        model.Sharing = new SharingBreakdown(
            product.Category.Shareability,
            product.PriceDkk,
            visibleReviews.Count(r => r.UsageFrequency == UsageFrequency.Rarely),
            visibleReviews.Count(r => r.UsageFrequency == UsageFrequency.Monthly),
            visibleReviews.Count(r => r.UsageFrequency == UsageFrequency.Weekly),
            visibleReviews.Count(r => r.UsageFrequency == UsageFrequency.Daily));

        var aspects = await _db.Aspects
            .Include(a => a.Categories)
            .Where(a => !a.Categories.Any() || a.Categories.Any(ca => ca.CategoryId == product.CategoryId))
            .OrderBy(a => a.Kind)
            .ThenBy(a => a.Text)
            .ToListAsync();

        var userId = _userManager.GetUserId(User);
        model.UserHasReviewed = userId is not null && product.Reviews.Any(r => r.UserId == userId);
        if (userId is not null)
        {
            model.MyLists = await _db.ProductLists
                .Where(l => l.OwnerUserId == userId)
                .OrderBy(l => l.Name)
                .ToListAsync();

            var reviewIds = product.Reviews.Select(r => r.Id).ToList();
            model.UserReviewVotes = await _db.ReviewVotes
                .Where(v => v.UserId == userId && reviewIds.Contains(v.ReviewId))
                .ToDictionaryAsync(v => v.ReviewId, v => v.IsAgree);

            model.UserAspectVotes = (await _db.ReviewAspectVotes
                .Where(v => v.UserId == userId && aspectIds.Contains(v.ReviewAspectId))
                .Select(v => v.ReviewAspectId)
                .ToListAsync()).ToHashSet();
        }
        model.NewReview = new ReviewCreateViewModel
        {
            ProductId = product.Id,
            ProductName = product.Name,
            Verdict = Verdict.Bad,
            AvailableAspects = aspects.Select(a => new AspectOption
            {
                Id = a.Id,
                Text = a.Text,
                Kind = a.Kind,
                IsCommon = !a.Categories.Any()
            }).ToList()
        };

        return View(model);
    }

    [Authorize]
    public async Task<IActionResult> Create()
    {
        await PopulateSelectListsAsync();
        return View(new ProductCreateViewModel());
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProductCreateViewModel model)
    {
        if (!await _db.Categories.AnyAsync(c => c.Id == model.CategoryId))
        {
            ModelState.AddModelError(nameof(model.CategoryId), "Vælg en gyldig kategori.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateSelectListsAsync();
            return View(model);
        }

        var (uploadedImageUrl, imageError) = await _images.SaveAsync(model.ImageFile, "products");
        if (imageError is not null)
        {
            ModelState.AddModelError(nameof(model.ImageFile), imageError);
            await PopulateSelectListsAsync();
            return View(model);
        }

        var product = new Product
        {
            Name = model.Name.Trim(),
            Description = model.Description,
            ImageUrl = uploadedImageUrl ?? model.ImageUrl,
            ModelNumber = model.ModelNumber,
            PriceDkk = model.PriceDkk,
            CategoryId = model.CategoryId,
            BrandId = model.BrandId,
            CreatedByUserId = _userManager.GetUserId(User),
            Slug = SlugHelper.Slugify(model.Name)
        };

        var baseSlug = product.Slug;
        var suffix = 2;
        while (await _db.Products.AnyAsync(p => p.Slug == product.Slug))
        {
            product.Slug = $"{baseSlug}-{suffix++}";
        }

        _db.Products.Add(product);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"\"{product.Name}\" er tilføjet. Skriv gerne den første anmeldelse.";
        return RedirectToAction(nameof(Details), new { slug = product.Slug });
    }

    private async Task PopulateSelectListsAsync()
    {
        var all = await _db.Categories.Include(c => c.Parent).ToListAsync();
        var picker = all
            .OrderBy(c => c.Parent is null ? c.Name : c.Parent.Name)
            .ThenBy(c => c.Parent is null ? 0 : 1)
            .ThenBy(c => c.Name)
            .Select(c => new CategoryPickerItem(c.Id, c.Parent is null ? c.Name : $"{c.Parent.Name} › {c.Name}"))
            .ToList();

        ViewBag.Categories = picker;
        ViewBag.Brands = await _db.Brands.OrderBy(b => b.Name).ToListAsync();
    }
}
