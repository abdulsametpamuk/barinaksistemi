using BarinakApp.Data;
using BarinakApp.Helpers;
using BarinakApp.Models;
using BarinakApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BarinakApp.Controllers;

/// <summary>Cins CRUD (Tekir, Kangal...) — sadece admin. Her cins bir türe bağlıdır (cins.tur_id → tur).</summary>
[Authorize(Roles = Roller.Admin)]
public class CinsController(AppDbContext db) : Controller
{
    // LİSTELE (isteğe bağlı tür filtresi: /Cins?turId=1)
    public async Task<IActionResult> Index(int? turId)
    {
        var sorgu = ListeSorgusu();
        if (turId.HasValue)
            sorgu = sorgu.Where(c => c.TurId == turId.Value);

        ViewBag.Turler = await Secenekler.TurlerAsync(db, turId);
        ViewBag.SeciliTurId = turId;

        // [DB] SELECT ... FROM cins JOIN tur [WHERE tur_id = @turId] ORDER BY tur.ad, cins.ad
        return View(await sorgu.OrderBy(c => c.TurAd).ThenBy(c => c.Ad).ToListAsync());
    }

    // ===================== EKLE =====================
    [HttpGet]
    public async Task<IActionResult> Create(int? turId)
    {
        ViewBag.Turler = await Secenekler.TurlerAsync(db, turId);
        return View(new CinsFormViewModel { TurId = turId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CinsFormViewModel model)
    {
        await KontrolEtAsync(model);
        if (!ModelState.IsValid)
            return await FormuTekrarGosterAsync(model);

        var cins = new Cins { TurId = model.TurId!.Value, Ad = model.Ad.Trim() };

        // [DB] INSERT INTO cins (tur_id, ad) VALUES (@turId, @ad)
        db.Cins.Add(cins);
        if (!await KaydetAsync(model))
            return await FormuTekrarGosterAsync(model);

        TempData["Basari"] = $"\"{cins.Ad}\" cinsi eklendi.";
        return RedirectToAction(nameof(Index), new { turId = cins.TurId });
    }

    // ===================== GÜNCELLE =====================
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        // [DB] SELECT * FROM cins WHERE cins_id = @id
        var cins = await db.Cins.FindAsync(id);
        if (cins == null)
            return NotFound();

        ViewBag.Turler = await Secenekler.TurlerAsync(db, cins.TurId);
        return View(new CinsFormViewModel { CinsId = cins.CinsId, TurId = cins.TurId, Ad = cins.Ad });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CinsFormViewModel model)
    {
        if (id != model.CinsId)
            return BadRequest();

        // [DB] SELECT * FROM cins WHERE cins_id = @id
        var cins = await db.Cins.FindAsync(id);
        if (cins == null)
            return NotFound();

        await KontrolEtAsync(model);
        if (!ModelState.IsValid)
            return await FormuTekrarGosterAsync(model);

        // [DB] UPDATE cins SET tur_id = ..., ad = ... WHERE cins_id = @id  (SaveChangesAsync ile)
        cins.TurId = model.TurId!.Value;
        cins.Ad = model.Ad.Trim();
        if (!await KaydetAsync(model))
            return await FormuTekrarGosterAsync(model);

        TempData["Basari"] = $"\"{cins.Ad}\" cinsi güncellendi.";
        return RedirectToAction(nameof(Index), new { turId = cins.TurId });
    }

    // ===================== SİL =====================
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        // [DB] SELECT ... FROM cins JOIN tur WHERE cins_id = @id LIMIT 1
        var satir = await ListeSorgusu().FirstOrDefaultAsync(c => c.CinsId == id);
        return satir == null ? NotFound() : View(satir);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        // [DB] SELECT * FROM cins WHERE cins_id = @id
        var cins = await db.Cins.FindAsync(id);
        if (cins == null)
            return NotFound();

        // [DB] SELECT EXISTS (SELECT 1 FROM hayvan WHERE cins_id = @id)
        if (await db.Hayvans.AnyAsync(h => h.CinsId == id))
        {
            TempData["Hata"] = SilinemezMesaji(cins.Ad);
            return RedirectToAction(nameof(Delete), new { id });
        }

        // [DB] DELETE FROM cins WHERE cins_id = @id
        db.Cins.Remove(cins);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.IliskiliKayitVar())
        {
            TempData["Hata"] = SilinemezMesaji(cins.Ad);
            return RedirectToAction(nameof(Delete), new { id });
        }
        catch (DbUpdateException ex) when (ex.TriggerMesaji() is string mesaj)
        {
            TempData["Hata"] = mesaj;
            return RedirectToAction(nameof(Delete), new { id });
        }

        TempData["Basari"] = $"\"{cins.Ad}\" cinsi silindi.";
        return RedirectToAction(nameof(Index), new { turId = cins.TurId });
    }

    // ===================== yardımcılar =====================

    private static string SilinemezMesaji(string ad) =>
        $"\"{ad}\" cinsinde kayıtlı hayvanlar olduğu için silinemez.";

    private IQueryable<CinsListeSatiri> ListeSorgusu() =>
        db.Cins.Select(c => new CinsListeSatiri
        {
            CinsId = c.CinsId,
            TurId = c.TurId,
            TurAd = c.Tur.Ad,
            Ad = c.Ad,
            HayvanSayisi = c.Hayvans.Count()
        });

    /// <summary>Form hatalıysa tür listesini yeniden doldurup formu tekrar gösterir.</summary>
    private async Task<IActionResult> FormuTekrarGosterAsync(CinsFormViewModel model)
    {
        ViewBag.Turler = await Secenekler.TurlerAsync(db, model.TurId);
        return View(model);
    }

    /// <summary>Tür var mı + aynı türde aynı adlı cins var mı (uq_cins_tur_ad'ın önden kontrolü).</summary>
    private async Task KontrolEtAsync(CinsFormViewModel model)
    {
        // [DB] SELECT EXISTS (SELECT 1 FROM tur WHERE tur_id = @turId)
        if (model.TurId.HasValue && !await db.Turs.AnyAsync(t => t.TurId == model.TurId))
            ModelState.AddModelError(nameof(model.TurId), "Seçilen tür bulunamadı.");

        if (model.TurId.HasValue && !string.IsNullOrWhiteSpace(model.Ad))
        {
            var ad = model.Ad.Trim();
            // [DB] SELECT EXISTS (SELECT 1 FROM cins WHERE tur_id = @turId AND ad = @ad AND cins_id <> @id)
            if (await db.Cins.AnyAsync(c => c.TurId == model.TurId && c.Ad == ad && c.CinsId != model.CinsId))
                ModelState.AddModelError(nameof(model.Ad), "Bu türde aynı adlı bir cins zaten var.");
        }
    }

    /// <summary>[DB] SaveChangesAsync + bilinen kısıt hatalarını forma yazar.</summary>
    private async Task<bool> KaydetAsync(CinsFormViewModel model)
    {
        try
        {
            await db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException ex) when (ex.BenzersizlikIhlali("uq_cins_tur_ad"))
        {
            ModelState.AddModelError(nameof(model.Ad), "Bu türde aynı adlı bir cins zaten var.");
        }
        catch (DbUpdateException ex) when (ex.IliskiliKayitVar())
        {
            ModelState.AddModelError(nameof(model.TurId), "Seçilen tür bulunamadı.");
        }
        catch (DbUpdateException ex) when (ex.TriggerMesaji() is string mesaj)
        {
            ModelState.AddModelError(string.Empty, mesaj);
        }
        return false;
    }
}
