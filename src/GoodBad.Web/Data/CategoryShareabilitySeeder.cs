using GoodBad.Web.Models;
using GoodBad.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace GoodBad.Web.Data;

/// <summary>
/// Sets the sharing-economy base score on categories that existed before the
/// column was added. Runs once (guarded by a site setting), so an administrator
/// can change the value in /Admin/Kategorier without it being overwritten.
/// </summary>
public static class CategoryShareabilitySeeder
{
    private const string SeededKey = "CategoryShareabilitySeeded";

    public static async Task<int> ApplyAsync(AppDbContext db)
    {
        if (await db.SiteSettings.AnyAsync(s => s.Key == SeededKey))
        {
            return 0;
        }

        var categories = await db.Categories.Include(c => c.Parent).ToListAsync();
        var updated = 0;
        foreach (var category in categories)
        {
            var baseScore = SharingScoring.BaseForCategory(category.Name, category.Parent?.Name);
            if (category.Shareability != baseScore)
            {
                category.Shareability = baseScore;
                updated++;
            }
        }

        db.SiteSettings.Add(new SiteSetting
        {
            Key = SeededKey,
            Value = DateTime.UtcNow.ToString("O"),
            Description = "Kategoriernes delbarheds-base er sat ud fra kategorinavnene.",
            Group = "System"
        });

        await db.SaveChangesAsync();
        return updated;
    }
}
