using GoodBad.Web.Data;
using GoodBad.Web.Models;
using GoodBad.Web.Services;
using GoodBad.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GoodBad.Web.Controllers;

public class ListsController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public ListsController(AppDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var lists = await _db.ProductLists
            .Include(l => l.Category)
            .Include(l => l.Items)
            .Include(l => l.Owner)
            .Where(l => !l.IsHidden && l.Intent == ListIntent.General)
            .OrderByDescending(l => l.IsEditorial)
            .ThenBy(l => l.Name)
            .ToListAsync();
        return View(lists);
    }

    public async Task<IActionResult> Details(string slug)
    {
        var list = await _db.ProductLists
            .Include(l => l.Category)
            .Include(l => l.Owner)
            .Include(l => l.Items).ThenInclude(i => i.Product).ThenInclude(p => p.Brand)
            .Include(l => l.Items).ThenInclude(i => i.Product).ThenInclude(p => p.Category)
            .FirstOrDefaultAsync(l => l.Slug == slug && !l.IsHidden);

        if (list is null)
        {
            return NotFound();
        }

        var productIds = list.Items.Select(i => i.ProductId).ToList();
        var userId = _userManager.GetUserId(User);

        var model = new ListDetailsViewModel
        {
            List = list,
            IsOwner = userId is not null && list.OwnerUserId == userId,
            Items = list.Items.OrderBy(i => i.SortOrder).ToList(),
            Products = await _db.Products
                .Where(p => productIds.Contains(p.Id))
                .ToCards()
                .ToListAsync()
        };

        return View(model);
    }

    [Authorize]
    public async Task<IActionResult> Create(ListIntent? intent = null)
    {
        ViewBag.Categories = await _db.Categories
            .Where(c => c.ParentId == null)
            .OrderBy(c => c.SortOrder)
            .ToListAsync();
        return View(new ListCreateViewModel { Intent = intent ?? ListIntent.General });
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ListCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Categories = await _db.Categories.Where(c => c.ParentId == null).OrderBy(c => c.SortOrder).ToListAsync();
            return View(model);
        }

        var list = new ProductList
        {
            Name = model.Name.Trim(),
            Description = model.Description,
            CategoryId = model.CategoryId,
            OwnerUserId = _userManager.GetUserId(User),
            Intent = model.Intent,
            IsEditorial = false,
            Slug = SlugHelper.Slugify(model.Name)
        };

        list.Slug = await UniqueSlugAsync(list.Slug);
        _db.ProductLists.Add(list);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Listen er oprettet. Tilføj produkter fra deres produktsider.";
        return RedirectToAction(nameof(Details), new { slug = list.Slug });
    }

    [Authorize]
    [HttpGet("/Lists/Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var list = await _db.ProductLists.FirstOrDefaultAsync(l => l.Id == id);
        if (list is null)
        {
            return NotFound();
        }

        if (list.OwnerUserId != _userManager.GetUserId(User))
        {
            return Forbid();
        }

        ViewBag.Categories = await _db.Categories
            .Where(c => c.ParentId == null)
            .OrderBy(c => c.SortOrder)
            .ToListAsync();
        return View("Create", new ListCreateViewModel
        {
            Id = list.Id,
            Name = list.Name,
            Description = list.Description,
            CategoryId = list.CategoryId,
            Intent = list.Intent
        });
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ListCreateViewModel model)
    {
        var list = await _db.ProductLists.FirstOrDefaultAsync(l => l.Id == model.Id);
        if (list is null)
        {
            return NotFound();
        }

        if (list.OwnerUserId != _userManager.GetUserId(User))
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Categories = await _db.Categories.Where(c => c.ParentId == null).OrderBy(c => c.SortOrder).ToListAsync();
            return View("Create", model);
        }

        if (!string.Equals(list.Name, model.Name.Trim(), StringComparison.Ordinal))
        {
            list.Name = model.Name.Trim();
            list.Slug = await UniqueSlugAsync(SlugHelper.Slugify(list.Name), list.Id);
        }

        list.Description = model.Description;
        list.CategoryId = model.CategoryId;
        list.Intent = model.Intent;
        await _db.SaveChangesAsync();

        TempData["Success"] = "Listen er opdateret.";
        return RedirectToAction(nameof(Details), new { slug = list.Slug });
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddItem(int listId, int productId, string? note)
    {
        var userId = _userManager.GetUserId(User);
        var list = await _db.ProductLists.FirstOrDefaultAsync(l => l.Id == listId);
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == productId);

        if (list is null || product is null)
        {
            return NotFound();
        }

        if (list.OwnerUserId != userId)
        {
            return Forbid();
        }

        if (!await _db.ProductListItems.AnyAsync(i => i.ProductListId == listId && i.ProductId == productId))
        {
            var next = await _db.ProductListItems.Where(i => i.ProductListId == listId).CountAsync();
            _db.ProductListItems.Add(new ProductListItem
            {
                ProductListId = listId,
                ProductId = productId,
                Note = note,
                SortOrder = next
            });
            await _db.SaveChangesAsync();
            TempData["Success"] = $"\"{product.Name}\" er tilføjet til listen \"{list.Name}\".";
        }
        else
        {
            TempData["Error"] = "Produktet er allerede på listen.";
        }

        return RedirectToAction(nameof(Details), new { slug = list.Slug });
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveItem(int listId, int itemId)
    {
        var userId = _userManager.GetUserId(User);
        var list = await _db.ProductLists.FirstOrDefaultAsync(l => l.Id == listId);
        if (list is null)
        {
            return NotFound();
        }

        if (list.OwnerUserId != userId)
        {
            return Forbid();
        }

        var item = await _db.ProductListItems.FirstOrDefaultAsync(i => i.Id == itemId && i.ProductListId == listId);
        if (item is not null)
        {
            _db.ProductListItems.Remove(item);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Produktet er fjernet fra listen.";
        }

        return RedirectToAction(nameof(Details), new { slug = list.Slug });
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var userId = _userManager.GetUserId(User);
        var list = await _db.ProductLists.FirstOrDefaultAsync(l => l.Id == id);
        if (list is null)
        {
            return NotFound();
        }

        if (list.OwnerUserId != userId)
        {
            return Forbid();
        }

        _db.ProductLists.Remove(list);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Listen er slettet.";
        return RedirectToAction(nameof(Mine));
    }

    [Authorize]
    public async Task<IActionResult> Mine()
    {
        var userId = _userManager.GetUserId(User);
        var lists = await _db.ProductLists
            .Include(l => l.Category)
            .Include(l => l.Items)
            .Where(l => l.OwnerUserId == userId)
            .OrderBy(l => l.Intent)
            .ThenBy(l => l.Name)
            .ToListAsync();
        return View(lists);
    }

    private async Task<string> UniqueSlugAsync(string baseSlug, int? ignoreId = null)
    {
        var slug = baseSlug;
        var suffix = 2;

        while (true)
        {
            var query = _db.ProductLists.Where(l => l.Slug == slug);
            if (ignoreId.HasValue)
            {
                query = query.Where(l => l.Id != ignoreId.Value);
            }

            if (!await query.AnyAsync())
            {
                return slug;
            }

            slug = $"{baseSlug}-{suffix++}";
        }
    }
}
