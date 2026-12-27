using BarinakApp.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BarinakApp.ViewComponents;

/// <summary>Alt bilgideki "Barınaklarımız" listesi (tüm sayfalarda, _Layout).</summary>
public class AltBilgiBarinaklarViewComponent(AppDbContext db) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        // [DB] SELECT ad, adres FROM barinak ORDER BY ad
        var barinaklar = await db.Barinaks.OrderBy(b => b.Ad)
            .Select(b => new KeyValuePair<string, string>(b.Ad, b.Adres))
            .ToListAsync();
        return View(barinaklar);
    }
}
