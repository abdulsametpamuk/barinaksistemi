using BarinakApp.Data;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace BarinakApp.Helpers;

/// <summary>Birden fazla ekranda kullanılan açılır liste (dropdown) seçenekleri.</summary>
public static class Secenekler
{
    /// <summary>Cinsler, türe göre gruplanmış (&lt;optgroup&gt;Kedi / Köpek). JavaScript gerekmez.</summary>
    public static async Task<List<SelectListItem>> CinslerAsync(AppDbContext db, int? seciliCinsId)
    {
        // [DB] SELECT c.cins_id, c.ad, t.ad FROM cins c JOIN tur t ... ORDER BY t.ad, c.ad
        var cinsler = await db.Cins
            .OrderBy(c => c.Tur.Ad).ThenBy(c => c.Ad)
            .Select(c => new { c.CinsId, c.Ad, TurAd = c.Tur.Ad })
            .ToListAsync();

        // Buradan sonrası bellekte: her tür için bir grup oluştur, cinsleri gruplarına koy.
        var gruplar = cinsler.Select(c => c.TurAd).Distinct()
            .ToDictionary(t => t, t => new SelectListGroup { Name = t });

        return cinsler
            .Select(c => new SelectListItem(c.Ad, c.CinsId.ToString(), c.CinsId == seciliCinsId) { Group = gruplar[c.TurAd] })
            .ToList();
    }

    /// <summary>Tüm türler (Kedi, Köpek...).</summary>
    public static Task<List<SelectListItem>> TurlerAsync(AppDbContext db, int? seciliTurId) =>
        // [DB] SELECT tur_id, ad FROM tur ORDER BY ad
        db.Turs.OrderBy(t => t.Ad)
            .Select(t => new SelectListItem(t.Ad, t.TurId.ToString(), t.TurId == seciliTurId))
            .ToListAsync();

    /// <summary>Barınaklar. barinakId verilirse sadece o barınak (personel kendi barınağını görür).</summary>
    public static Task<List<SelectListItem>> BarinaklarAsync(AppDbContext db, int? seciliBarinakId, int? sadeceBarinakId = null)
    {
        var sorgu = db.Barinaks.AsQueryable();
        if (sadeceBarinakId is int id)
            sorgu = sorgu.Where(b => b.BarinakId == id);

        // [DB] SELECT barinak_id, ad FROM barinak [WHERE barinak_id = @id] ORDER BY ad
        return sorgu.OrderBy(b => b.Ad)
            .Select(b => new SelectListItem(b.Ad, b.BarinakId.ToString(), b.BarinakId == seciliBarinakId))
            .ToListAsync();
    }
}
