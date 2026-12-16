using GoodBad.Web.Data;
using GoodBad.Web.Models;
using GoodBad.Web.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GoodBad.Web.Controllers;

public class ProfileController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public ProfileController(AppDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    [HttpGet("/profil/{id}")]
    public async Task<IActionResult> Details(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return NotFound();
        }

        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        var lists = await _db.ProductLists
            .Include(l => l.Category)
            .Include(l => l.Items).ThenInclude(i => i.Product).ThenInclude(p => p.Brand)
            .Where(l => l.OwnerUserId == id && !l.IsHidden)
            .OrderBy(l => l.Intent)
            .ThenByDescending(l => l.CreatedAt)
            .ToListAsync();

        var reviewCount = await _db.Reviews.CountAsync(r => r.UserId == id && !r.IsHidden);

        return View(new ProfileViewModel
        {
            User = user,
            Lists = lists,
            ReviewCount = reviewCount,
            IsOwnProfile = _userManager.GetUserId(User) == id
        });
    }
}
