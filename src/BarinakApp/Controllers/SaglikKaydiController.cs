using BarinakApp.Data;
using BarinakApp.Helpers;
using BarinakApp.Models;
using BarinakApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace BarinakApp.Controllers;

/// <summary>
/// Sağlık kaydı CRUD — admin ve personel (personel sadece kendi barınağındaki hayvanlar).
/// Kayıtlar hayvana bağlıdır; hayvan silinince DB'de ON DELETE CASCADE ile silinir.
/// </summary>
[Authorize(Roles = Roller.AdminVeyaPersonel)]
public class SaglikKaydiController(AppDbContext db) : Controller
{
    // LİSTELE: /SaglikKaydi?hayvanId=1 (yoksa tüm yetkili hayvanların kayıtları), ?tip=Aşı
    public async Task<IActionResult> Index(int? hayvanId, string? tip)
    {
        string? hayvanAd = null;
        if (hayvanId.HasValue)
        {
            hayvanAd = await HayvanAdiAsync(hayvanId.Value);
            if (hayvanAd == null)
                return NotFound();
        }

        var sorgu = YetkiliKayitlar();
        if (hayvanId.HasValue)
            sorgu = sorgu.Where(s => s.HayvanId == hayvanId);
        if (!string.IsNullOrEmpty(tip))
            sorgu = sorgu.Where(s => s.Tip == tip);

        var model = new SaglikKaydiListeViewModel
        {
            HayvanId = hayvanId,
            HayvanAd = hayvanAd,
            Tip = tip,
            // [DB] SELECT ... FROM saglik_kaydi JOIN hayvan JOIN barinak WHERE (filtreler) ORDER BY tarih DESC
            Kayitlar = await Satirlar(sorgu)
                .OrderByDescending(s => s.Tarih).ThenByDescending(s => s.KayitId)
                .ToListAsync()
        };
        return View(model);
    }

    // ===================== EKLE =====================
    [HttpGet]
    public async Task<IActionResult> Create(int hayvanId)
    {
        var hayvanAd = await HayvanAdiAsync(hayvanId);
        if (hayvanAd == null)
            return NotFound();

        var model = new SaglikKaydiFormViewModel
        {
            HayvanId = hayvanId,
            HayvanAd = hayvanAd,
            Tarih = DateOnly.FromDateTime(DateTime.Today)
        };
        TipleriDoldur(model.Tip);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SaglikKaydiFormViewModel model)
    {
        var hayvanAd = await HayvanAdiAsync(model.HayvanId);
        if (hayvanAd == null)
            return NotFound();
        model.HayvanAd = hayvanAd;

        Kontrol(model);
        if (!ModelState.IsValid)
            return FormuTekrarGoster(model);

        var kayit = new SaglikKaydi { HayvanId = model.HayvanId };
        FormuEntityeAktar(model, kayit);

        // [DB] INSERT INTO saglik_kaydi (hayvan_id, tarih, tip, aciklama) VALUES (...)
        db.SaglikKaydis.Add(kayit);
        if (!await KaydetAsync())
            return FormuTekrarGoster(model);

        TempData["Basari"] = $"{hayvanAd} için {kayit.Tip.ToLower()} kaydı eklendi.";
        return RedirectToAction("Details", "Hayvan", new { id = model.HayvanId });
    }

    // ===================== GÜNCELLE =====================
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        // [DB] SELECT s.*, h.* FROM saglik_kaydi s JOIN hayvan h ... WHERE s.kayit_id = @id (+ barınak kısıtı)
        var k = await YetkiliKayitlar().Include(x => x.Hayvan).FirstOrDefaultAsync(x => x.KayitId == id);
        if (k == null)
            return NotFound();

        var model = new SaglikKaydiFormViewModel
        {
            KayitId = k.KayitId,
            HayvanId = k.HayvanId,
            HayvanAd = k.Hayvan.Ad,
            Tarih = k.Tarih,
            Tip = k.Tip,
            Aciklama = k.Aciklama
        };
        TipleriDoldur(model.Tip);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, SaglikKaydiFormViewModel model)
    {
        if (id != model.KayitId)
            return BadRequest();

        // [DB] SELECT s.*, h.* FROM saglik_kaydi s JOIN hayvan h ... WHERE s.kayit_id = @id
        var kayit = await YetkiliKayitlar().Include(x => x.Hayvan).FirstOrDefaultAsync(x => x.KayitId == id);
        if (kayit == null)
            return NotFound();

        // Kaydın hayvanı formdan değiştirilemez.
        model.HayvanId = kayit.HayvanId;
        model.HayvanAd = kayit.Hayvan.Ad;

        Kontrol(model);
        if (!ModelState.IsValid)
            return FormuTekrarGoster(model);

        // [DB] UPDATE saglik_kaydi SET tarih, tip, aciklama WHERE kayit_id = @id  (SaveChangesAsync ile)
        FormuEntityeAktar(model, kayit);
        if (!await KaydetAsync())
            return FormuTekrarGoster(model);

        TempData["Basari"] = "Sağlık kaydı güncellendi.";
        return RedirectToAction("Details", "Hayvan", new { id = kayit.HayvanId });
    }

    // ===================== SİL =====================
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var satir = await Satirlar(YetkiliKayitlar()).FirstOrDefaultAsync(s => s.KayitId == id);
        return satir == null ? NotFound() : View(satir);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        // [DB] SELECT * FROM saglik_kaydi WHERE kayit_id = @id (+ barınak kısıtı)
        var kayit = await YetkiliKayitlar().FirstOrDefaultAsync(x => x.KayitId == id);
        if (kayit == null)
            return NotFound();

        // [DB] DELETE FROM saglik_kaydi WHERE kayit_id = @id
        db.SaglikKaydis.Remove(kayit);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.TriggerMesaji() is string mesaj)
        {
            TempData["Hata"] = mesaj;
            return RedirectToAction(nameof(Delete), new { id });
        }

        TempData["Basari"] = "Sağlık kaydı silindi.";
        return RedirectToAction("Details", "Hayvan", new { id = kayit.HayvanId });
    }

    // ===================== yardımcılar =====================

    /// <summary>Kullanıcının yetkili olduğu sağlık kayıtları (personel → kendi barınağı).</summary>
    private IQueryable<SaglikKaydi> YetkiliKayitlar() => db.SaglikKaydis.BarinagaGore(User.KisitliBarinakId());

    /// <summary>Hayvanın adı; hayvan yoksa veya kullanıcının barınağında değilse null (→ 404).</summary>
    private Task<string?> HayvanAdiAsync(int hayvanId) =>
        // [DB] SELECT ad FROM hayvan WHERE hayvan_id = @id [AND barinak_id = @personelinBarinagi]
        db.Hayvans.BarinagaGore(User.KisitliBarinakId())
            .Where(h => h.HayvanId == hayvanId)
            .Select(h => h.Ad)
            .FirstOrDefaultAsync();

    private static IQueryable<SaglikKaydiSatiri> Satirlar(IQueryable<SaglikKaydi> sorgu) =>
        sorgu.Select(s => new SaglikKaydiSatiri
        {
            KayitId = s.KayitId,
            HayvanId = s.HayvanId,
            HayvanAd = s.Hayvan.Ad,
            BarinakAd = s.Hayvan.Barinak.Ad,
            Tarih = s.Tarih,
            Tip = s.Tip,
            Aciklama = s.Aciklama
        });

    private void Kontrol(SaglikKaydiFormViewModel model)
    {
        if (!string.IsNullOrEmpty(model.Tip) && !SaglikKaydiTipleri.Hepsi.Contains(model.Tip))
            ModelState.AddModelError(nameof(model.Tip), "Geçersiz kayıt tipi.");
        if (model.Tarih.HasValue && model.Tarih.Value > DateOnly.FromDateTime(DateTime.Today))
            ModelState.AddModelError(nameof(model.Tarih), "Tarih gelecekte olamaz.");
    }

    private static void FormuEntityeAktar(SaglikKaydiFormViewModel model, SaglikKaydi kayit)
    {
        kayit.Tarih = model.Tarih!.Value;
        kayit.Tip = model.Tip;
        kayit.Aciklama = string.IsNullOrWhiteSpace(model.Aciklama) ? null : model.Aciklama.Trim();
    }

    /// <summary>[DB] SaveChangesAsync + bilinen kısıt hatalarını forma yazar.</summary>
    private async Task<bool> KaydetAsync()
    {
        try
        {
            await db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException ex) when (ex.KontrolIhlali("saglik_kaydi_tip_check"))
        {
            ModelState.AddModelError("Tip", "Geçersiz kayıt tipi.");
        }
        catch (DbUpdateException ex) when (ex.IliskiliKayitVar())
        {
            ModelState.AddModelError(string.Empty, "Hayvan kaydı artık mevcut değil.");
        }
        catch (DbUpdateException ex) when (ex.TriggerMesaji() is string mesaj)
        {
            ModelState.AddModelError(string.Empty, mesaj);
        }
        return false;
    }

    private IActionResult FormuTekrarGoster(SaglikKaydiFormViewModel model)
    {
        TipleriDoldur(model.Tip);
        return View(model);
    }

    private void TipleriDoldur(string? secili) =>
        ViewBag.Tipler = SaglikKaydiTipleri.Hepsi.Select(t => new SelectListItem(t, t, t == secili)).ToList();
}
