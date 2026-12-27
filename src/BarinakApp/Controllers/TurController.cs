using BarinakApp.Data;
using BarinakApp.Helpers;
using BarinakApp.Models;
using BarinakApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BarinakApp.Controllers;

/// <summary>Tür CRUD (Kedi, Köpek...) — sadece admin. Kalıp BarinakController ile aynı.</summary>
[Authorize(Roles = Roller.Admin)]
public class TurController(AppDbContext db) : Controller
{
    // [DB] SELECT ... FROM tur ORDER BY ad  (+ cins ve hayvan sayıları)
    public async Task<IActionResult> Index() =>
        View(await ListeSorgusu().OrderBy(t => t.Ad).ToListAsync());

    public async Task<IActionResult> Details(int id)
    {
        var model = await DetayGetirAsync(id);
        return model == null ? NotFound() : View(model);
    }

    // ===================== EKLE =====================
    [HttpGet]
    public IActionResult Create() => View(new TurFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TurFormViewModel model)
    {
        await AdBenzersizMiAsync(model);
        if (!ModelState.IsValid)
            return View(model);

        var tur = new Tur { Ad = model.Ad.Trim() };

        // [DB] INSERT INTO tur (ad) VALUES (@ad)
        db.Turs.Add(tur);
        if (!await KaydetAsync(model))
            return View(model);

        TempData["Basari"] = $"\"{tur.Ad}\" türü eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // ===================== GÜNCELLE =====================
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        // [DB] SELECT * FROM tur WHERE tur_id = @id
        var tur = await db.Turs.FindAsync(id);
        if (tur == null)
            return NotFound();
        return View(new TurFormViewModel { TurId = tur.TurId, Ad = tur.Ad });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, TurFormViewModel model)
    {
        if (id != model.TurId)
            return BadRequest();

        // [DB] SELECT * FROM tur WHERE tur_id = @id
        var tur = await db.Turs.FindAsync(id);
        if (tur == null)
            return NotFound();

        await AdBenzersizMiAsync(model);
        if (!ModelState.IsValid)
            return View(model);

        // [DB] UPDATE tur SET ad = @ad WHERE tur_id = @id  (SaveChangesAsync ile)
        tur.Ad = model.Ad.Trim();
        if (!await KaydetAsync(model))
            return View(model);

        TempData["Basari"] = $"\"{tur.Ad}\" türü güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // ===================== SİL =====================
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var model = await DetayGetirAsync(id);
        return model == null ? NotFound() : View(model);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        // [DB] SELECT * FROM tur WHERE tur_id = @id
        var tur = await db.Turs.FindAsync(id);
        if (tur == null)
            return NotFound();

        // [DB] SELECT EXISTS (SELECT 1 FROM cins WHERE tur_id = @id)
        if (await db.Cins.AnyAsync(c => c.TurId == id))
        {
            TempData["Hata"] = SilinemezMesaji(tur.Ad);
            return RedirectToAction(nameof(Delete), new { id });
        }

        // [DB] DELETE FROM tur WHERE tur_id = @id
        db.Turs.Remove(tur);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.IliskiliKayitVar())
        {
            TempData["Hata"] = SilinemezMesaji(tur.Ad);
            return RedirectToAction(nameof(Delete), new { id });
        }
        catch (DbUpdateException ex) when (ex.TriggerMesaji() is string mesaj)
        {
            TempData["Hata"] = mesaj;
            return RedirectToAction(nameof(Delete), new { id });
        }

        TempData["Basari"] = $"\"{tur.Ad}\" türü silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ===================== yardımcılar =====================

    private static string SilinemezMesaji(string ad) =>
        $"\"{ad}\" türüne bağlı cinsler olduğu için silinemez. Önce bu türün cinslerini silin.";

    private IQueryable<TurListeSatiri> ListeSorgusu() =>
        db.Turs.Select(t => new TurListeSatiri
        {
            TurId = t.TurId,
            Ad = t.Ad,
            CinsSayisi = t.Cins.Count(),
            HayvanSayisi = t.Cins.SelectMany(c => c.Hayvans).Count()
        });

    private async Task<TurDetayViewModel?> DetayGetirAsync(int id)
    {
        // [DB] SELECT ... FROM tur WHERE tur_id = @id LIMIT 1
        var tur = await ListeSorgusu().FirstOrDefaultAsync(t => t.TurId == id);
        if (tur == null)
            return null;

        // [DB] SELECT ... FROM cins WHERE tur_id = @id ORDER BY ad  (+ her cinsin hayvan sayısı)
        var cinsler = await db.Cins
            .Where(c => c.TurId == id)
            .OrderBy(c => c.Ad)
            .Select(c => new CinsListeSatiri
            {
                CinsId = c.CinsId,
                TurId = c.TurId,
                TurAd = tur.Ad,
                Ad = c.Ad,
                HayvanSayisi = c.Hayvans.Count()
            })
            .ToListAsync();

        return new TurDetayViewModel { Tur = tur, Cinsler = cinsler };
    }

    private async Task AdBenzersizMiAsync(TurFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Ad))
            return;
        var ad = model.Ad.Trim();

        // [DB] SELECT EXISTS (SELECT 1 FROM tur WHERE ad = @ad AND tur_id <> @id)
        if (await db.Turs.AnyAsync(t => t.Ad == ad && t.TurId != model.TurId))
            ModelState.AddModelError(nameof(model.Ad), "Bu adla kayıtlı bir tür zaten var.");
    }

    /// <summary>[DB] SaveChangesAsync + bilinen kısıt hatalarını forma yazar.</summary>
    private async Task<bool> KaydetAsync(TurFormViewModel model)
    {
        try
        {
            await db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException ex) when (ex.BenzersizlikIhlali("tur_ad_key"))
        {
            ModelState.AddModelError(nameof(model.Ad), "Bu adla kayıtlı bir tür zaten var.");
        }
        catch (DbUpdateException ex) when (ex.TriggerMesaji() is string mesaj)
        {
            ModelState.AddModelError(string.Empty, mesaj);
        }
        return false;
    }
}
