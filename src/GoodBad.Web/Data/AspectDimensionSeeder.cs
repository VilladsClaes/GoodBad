using GoodBad.Web.Models;
using GoodBad.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace GoodBad.Web.Data;

/// <summary>
/// Sets the sustainability theme on aspects that existed before the theme column
/// was added. Runs once (guarded by a site setting), so an administrator can
/// afterwards change or clear the theme in /Admin/Aspekter without it being
/// overwritten on the next start.
/// </summary>
public static class AspectDimensionSeeder
{
    private const string SeededKey = "AspectDimensionsSeeded";

    public static async Task<int> ApplyAsync(AppDbContext db)
    {
        if (await db.SiteSettings.AnyAsync(s => s.Key == SeededKey))
        {
            return 0;
        }

        var aspects = await db.Aspects.ToListAsync();
        var updated = 0;
        foreach (var aspect in aspects)
        {
            if (aspect.Dimension != AspectDimension.None)
            {
                continue;
            }

            var dimension = SustainabilityScoring.Classify(aspect.Text);
            if (dimension != AspectDimension.None)
            {
                aspect.Dimension = dimension;
                updated++;
            }
        }

        db.SiteSettings.Add(new SiteSetting
        {
            Key = SeededKey,
            Value = DateTime.UtcNow.ToString("O"),
            Description = "Aspekternes bæredygtighedstema er sat ud fra teksten.",
            Group = "System"
        });

        await db.SaveChangesAsync();
        return updated;
    }
}
