using GoodBad.Web.Models;

namespace GoodBad.Web.ViewModels;

public class CategoryDetailsViewModel
{
    public Category Category { get; set; } = null!;
    public List<ProductCard> Products { get; set; } = new();
    public List<Aspect> Problems { get; set; } = new();
    public List<Aspect> Praises { get; set; } = new();
    public List<ProductList> Lists { get; set; } = new();
}

public class ListDetailsViewModel
{
    public ProductList List { get; set; } = null!;
    public List<ProductCard> Products { get; set; } = new();
    public List<ProductListItem> Items { get; set; } = new();
    public bool IsOwner { get; set; }
}

public class BrandDetailsViewModel
{
    public Brand Brand { get; set; } = null!;
    public List<ProductCard> Products { get; set; } = new();
    public double AverageScore { get; set; }
    public int GoodCount { get; set; }
    public int BadCount { get; set; }
}

public class ProductBrowseViewModel
{
    public List<ProductCard> Products { get; set; } = new();
    public string? Query { get; set; }
    public int? CategoryId { get; set; }
    public int? BrandId { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public bool RatedOnly { get; set; }
    /// <summary>"borrow" (lån den først), "maybe" (kan deles) or empty.</summary>
    public string? Sharing { get; set; }
    public string? Sort { get; set; }
    /// <summary>"kort" (quadrant chart) or "liste" (product cards).</summary>
    public string ViewMode { get; set; } = "kort";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 48;
    public int TotalCount { get; set; }
    public int TotalPages { get; set; } = 1;
    /// <summary>Number of matching products with at least one review (plotted in the chart).</summary>
    public int ChartTotal { get; set; }
    public int UnscoredCount { get; set; }
    public List<QuadrantPoint> ChartPoints { get; set; } = new();
    public List<Category> Categories { get; set; } = new();
    public List<Brand> Brands { get; set; } = new();
}
