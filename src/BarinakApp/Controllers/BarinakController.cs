using BarinakApp.Data;
using BarinakApp.Helpers;
using BarinakApp.Models;
using BarinakApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BarinakApp.Controllers;

/// <summary>
/// Barınak CRUD — sadece admin. Diğer CRUD controller'ları da bu kalıbı izler:
/// Index (liste), Details, Create (GET/POST), Edit (GET/POST), Delete (onay) + DeleteConfirmed (POST).
/// </summary>
[Authorize(Roles = Roller.Admin)]
public class BarinakController(AppDbContext db) : Controller
{
    // ===================== LİSTELE =====================
    public async Task<IActionResult> Index()
    {
        // [DB] SELECT ... FROM barinak ORDER BY ad  (+ her barınak için hayvan ve personel sayısı alt sorgusu)
        var liste = await ListeSorgusu().OrderBy(b => b.Ad).ToListAsync();
        return View(liste);
    }

    // ===================== DETAY =====================
    public async Task<IActionResult> Details(int id)
    {
        var model = await DetayGetirAsync(id);
        return model == null ? NotFound() : View(model);
    }

    // ===================== EKLE =====================
    [HttpGet]
    public IActionResult Create() => View(new BarinakFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BarinakFormViewModel model)
    {
        await AdBenzersizMiAsync(model);
        if (!ModelState.IsValid)
            return View(model);

        var barinak = new Barinak
        {
            Ad = model.Ad.Trim(),
            Adres = model.Adres.Trim(),
            Kapasite = model.Kapasite!.Value
        };

        // [DB] INSERT INTO barinak (ad, adres, kapasite) VALUES (...)  — SaveChangesAsync ile çalışır
        db.Barinaks.Add(barinak);
        if (!await KaydetAsync(model))
            return View(model);

        TempData["Basari"] = $"\"{barinak.Ad}\" barınağı eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // ===================== GÜNCELLE =====================
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        // [DB] SELECT * FROM barinak WHERE barinak_id = @id   (FindAsync = birincil anahtarla arama)
        var b = await db.Barinaks.FindAsync(id);
        if (b == null)
            return NotFound();

        return View(new BarinakFormViewModel
        {
            BarinakId = b.BarinakId,
            Ad = b.Ad,
            Adres = b.Adres,
            Kapasite = b.Kapasite
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, BarinakFormViewModel model)
    {
        if (id != model.BarinakId)
            return BadRequest();

        // [DB] SELECT * FROM barinak WHERE barinak_id = @id
        var barinak = await db.Barinaks.FindAsync(id);
        if (barinak == null)
            return NotFound();

        await AdBenzersizMiAsync(model);

        // Kapasite, barınakta şu an kalan hayvan sayısının altına düşürülemez.
        if (model.Kapasite.HasValue)
        {
            // [DB] SELECT COUNT(*) FROM hayvan WHERE barinak_id = @id AND durum <> 'Sahiplendirildi'
            var barinaktaki = await db.Hayvans.CountAsync(h =>
                h.BarinakId == id && h.Durum != HayvanDurumlari.Sahiplendirildi);
            if (model.Kapasite.Value < barinaktaki)
                ModelState.AddModelError(nameof(model.Kapasite),
                    $"Barınakta şu an {barinaktaki} hayvan var; kapasite bundan az olamaz.");
        }

        if (!ModelState.IsValid)
            return View(model);

        // [DB] Veritabanından okunan nesnenin alanları değiştirilir; EF neyin değiştiğini takip eder ve
        //      SaveChangesAsync ile sadece değişen kolonlar için UPDATE barinak SET ... WHERE barinak_id = @id çalışır.
        barinak.Ad = model.Ad.Trim();
        barinak.Adres = model.Adres.Trim();
        barinak.Kapasite = model.Kapasite!.Value;

        if (!await KaydetAsync(model))
            return View(model);

        TempData["Basari"] = $"\"{barinak.Ad}\" barınağı güncellendi.";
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
        // [DB] SELECT * FROM barinak WHERE barinak_id = @id
        var barinak = await db.Barinaks.FindAsync(id);
        if (barinak == null)
            return NotFound();

        // [DB] SELECT EXISTS (... FROM hayvan WHERE barinak_id = @id) ve aynısı personel için
        var bagliKayitVar = await db.Hayvans.AnyAsync(h => h.BarinakId == id)
                         || await db.Personels.AnyAsync(p => p.BarinakId == id);
        if (bagliKayitVar)
        {
            TempData["Hata"] = SilinemezMesaji(barinak.Ad);
            return RedirectToAction(nameof(Delete), new { id });
        }

        // [DB] DELETE FROM barinak WHERE barinak_id = @id  — SaveChangesAsync ile çalışır
        db.Barinaks.Remove(barinak);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.IliskiliKayitVar())
        {
            // Kontrol ile silme arasında kayıt eklendiyse DB'nin ON DELETE RESTRICT kuralı yakalar.
            TempData["Hata"] = SilinemezMesaji(barinak.Ad);
            return RedirectToAction(nameof(Delete), new { id });
        }
        catch (DbUpdateException ex) when (ex.TriggerMesaji() is string mesaj)
        {
            TempData["Hata"] = mesaj;
            return RedirectToAction(nameof(Delete), new { id });
        }

        TempData["Basari"] = $"\"{barinak.Ad}\" barınağı silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ===================== yardımcılar =====================

    /// <summary>Aynı adda başka barınak varsa forma hata ekler (DB'deki barinak_ad_key kısıtının önden kontrolü).</summary>
    private async Task AdBenzersizMiAsync(BarinakFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Ad))
            return;
        var ad = model.Ad.Trim();

        // [DB] SELECT EXISTS (SELECT 1 FROM barinak WHERE ad = @ad AND barinak_id <> @id)
        if (await db.Barinaks.AnyAsync(b => b.Ad == ad && b.BarinakId != model.BarinakId))
            ModelState.AddModelError(nameof(model.Ad), "Bu adla kayıtlı başka bir barınak var.");
    }

    private static string SilinemezMesaji(string ad) =>
        $"\"{ad}\" barınağına bağlı hayvan veya personel kaydı olduğu için silinemez. Önce onları başka barınağa taşıyın veya silin.";

    /// <summary>Liste satırı sorgusu (henüz çalışmaz; çağıran ToListAsync/FirstOrDefaultAsync ile çalıştırır).</summary>
    private IQueryable<BarinakListeSatiri> ListeSorgusu() =>
        db.Barinaks.Select(b => new BarinakListeSatiri
        {
            BarinakId = b.BarinakId,
            Ad = b.Ad,
            Adres = b.Adres,
            Kapasite = b.Kapasite,
            BarinaktakiHayvan = b.Hayvans.Count(h => h.Durum != HayvanDurumlari.Sahiplendirildi),
            PersonelSayisi = b.Personels.Count()
        });

    private async Task<BarinakDetayViewModel?> DetayGetirAsync(int id)
    {
        // [DB] SELECT ... FROM barinak WHERE barinak_id = @id LIMIT 1
        var satir = await ListeSorgusu().FirstOrDefaultAsync(b => b.BarinakId == id);
        if (satir == null)
            return null;

        // [DB] SELECT hayvan_id, ad, durum FROM hayvan WHERE barinak_id = @id ORDER BY ad
        var hayvanlar = await db.Hayvans
            .Where(h => h.BarinakId == id)
            .OrderBy(h => h.Ad)
            .Select(h => new { h.HayvanId, h.Ad, h.Durum })
            .ToListAsync();

        // [DB] SELECT k.ad || ' ' || k.soyad, p.gorev FROM personel p JOIN kullanici k ... WHERE p.barinak_id = @id
        var personeller = await db.Personels
            .Where(p => p.BarinakId == id)
            .OrderBy(p => p.Kullanici.Ad)
            .Select(p => new { AdSoyad = p.Kullanici.Ad + " " + p.Kullanici.Soyad, p.Gorev })
            .ToListAsync();

        return new BarinakDetayViewModel
        {
            Barinak = satir,
            ToplamHayvan = hayvanlar.Count,
            Hayvanlar = hayvanlar.Select(h => (h.HayvanId, h.Ad, h.Durum)).ToList(),
            Personeller = personeller.Select(p => (p.AdSoyad, p.Gorev)).ToList()
        };
    }

    /// <summary>[DB] SaveChangesAsync: bekleyen INSERT/UPDATE'i gönderir; bilinen kısıt hatalarını forma yazar.</summary>
    private async Task<bool> KaydetAsync(BarinakFormViewModel model)
    {
        try
        {
            await db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException ex) when (ex.BenzersizlikIhlali("barinak_ad_key"))
        {
            ModelState.AddModelError(nameof(model.Ad), "Bu adla kayıtlı başka bir barınak var.");
        }
        catch (DbUpdateException ex) when (ex.KontrolIhlali("barinak_kapasite_check"))
        {
            ModelState.AddModelError(nameof(model.Kapasite), "Kapasite 0'dan büyük olmalıdır.");
        }
        catch (DbUpdateException ex) when (ex.TriggerMesaji() is string mesaj)
        {
            ModelState.AddModelError(string.Empty, mesaj);
        }
        return false;
    }
}
