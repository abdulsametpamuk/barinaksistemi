using System.Text.RegularExpressions;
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
/// Kullanıcı / personel yönetimi — sadece admin.
/// kullanici satırı ile (rol personel ise) personel satırı (barınak, görev) birlikte yönetilir.
/// </summary>
[Authorize(Roles = Roller.Admin)]
public class KullaniciController(AppDbContext db) : Controller
{
    // ===================== LİSTELE (rol filtresi + arama) =====================
    public async Task<IActionResult> Index(string? rol, string? ara)
    {
        var sorgu = db.Kullanicis.AsQueryable();
        if (!string.IsNullOrEmpty(rol))
            sorgu = sorgu.Where(k => k.Rol.Ad == rol);
        if (!string.IsNullOrWhiteSpace(ara))
        {
            // Ad soyad veya e-postada Türkçe harf duyarsız arama → SQL'de "~" (regex) operatörü
            var desen = Arama.Desen(ara);
            sorgu = sorgu.Where(k => Regex.IsMatch(k.Ad + " " + k.Soyad, desen) || Regex.IsMatch(k.Email, desen));
        }

        return View(new KullaniciListeViewModel
        {
            Rol = rol,
            Ara = ara,
            // [DB] SELECT ... FROM kullanici JOIN rol LEFT JOIN personel ... WHERE (filtreler) ORDER BY rol, ad, soyad
            Kullanicilar = await Satirlar(sorgu).OrderBy(k => k.Rol).ThenBy(k => k.Ad).ThenBy(k => k.Soyad).ToListAsync()
        });
    }

    // ===================== EKLE =====================
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        // [DB] SELECT rol_id FROM rol WHERE ad = 'sahiplenici'  → formda varsayılan rol
        var sahiplenici = await RolIdAsync(Roller.Sahiplenici);
        return await FormGosterAsync(new KullaniciFormViewModel { RolId = sahiplenici });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(KullaniciFormViewModel model)
    {
        if (string.IsNullOrEmpty(model.Sifre))
            ModelState.AddModelError(nameof(model.Sifre), "Şifre zorunludur.");
        var rolAd = await KontrolEtAsync(model);
        if (!ModelState.IsValid)
            return await FormGosterAsync(model);

        var kullanici = new Kullanici { SifreHash = BCrypt.Net.BCrypt.HashPassword(model.Sifre) };
        FormuAktar(model, kullanici);
        PersonelKaydiniAyarla(model, kullanici, rolAd!);

        // [DB] INSERT INTO kullanici (...) VALUES (...)
        //      Personelse EF ikinci olarak INSERT INTO personel (kullanici_id, barinak_id, gorev) da çalıştırır
        //      (yeni kullanici_id'yi kendisi aktarır). İkisi aynı SaveChanges içinde, tek transaction'da.
        db.Kullanicis.Add(kullanici);
        if (!await KaydetAsync(model))
            return await FormGosterAsync(model);

        TempData["Basari"] = $"{kullanici.Ad} {kullanici.Soyad} ({rolAd}) eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // ===================== GÜNCELLE =====================
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        // [DB] SELECT k.*, p.* FROM kullanici k LEFT JOIN personel p ... WHERE k.kullanici_id = @id
        var k = await db.Kullanicis.Include(x => x.Personel).FirstOrDefaultAsync(x => x.KullaniciId == id);
        if (k == null)
            return NotFound();

        return await FormGosterAsync(new KullaniciFormViewModel
        {
            KullaniciId = k.KullaniciId,
            Ad = k.Ad,
            Soyad = k.Soyad,
            Email = k.Email,
            Telefon = k.Telefon,
            RolId = k.RolId,
            BarinakId = k.Personel?.BarinakId,
            Gorev = k.Personel?.Gorev
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, KullaniciFormViewModel model)
    {
        if (id != model.KullaniciId)
            return BadRequest();

        // [DB] SELECT k.*, r.*, p.* FROM kullanici k JOIN rol r LEFT JOIN personel p ... WHERE k.kullanici_id = @id
        var kullanici = await db.Kullanicis.Include(x => x.Rol).Include(x => x.Personel)
            .FirstOrDefaultAsync(x => x.KullaniciId == id);
        if (kullanici == null)
            return NotFound();

        ModelState.Remove(nameof(model.Sifre)); // düzenlemede şifre değişmez (SifreSifirla sayfası var)
        var rolAd = await KontrolEtAsync(model);
        var adminRoldenCikiyor = rolAd != null && rolAd != Roller.Admin;

        // Kendini kilitlememek için: admin kendi rolünü değiştiremez.
        if (id == User.KullaniciId() && adminRoldenCikiyor)
            ModelState.AddModelError(nameof(model.RolId), "Kendi admin rolünüzü değiştiremezsiniz.");

        // Son admin başka role alınamaz.
        if (kullanici.Rol.Ad == Roller.Admin && adminRoldenCikiyor && await AdminSayisiAsync() <= 1)
            ModelState.AddModelError(nameof(model.RolId), "Sistemdeki son admin başka bir role alınamaz.");

        // Değerlendirdiği başvurular varsa personel kaydı silinemez (basvuru.degerlendiren_id → RESTRICT).
        // [DB] SELECT EXISTS (SELECT 1 FROM basvuru WHERE degerlendiren_id = @id)
        if (kullanici.Personel != null && !PersonelBilgisiGerekli(rolAd, model)
            && await db.Basvurus.AnyAsync(b => b.DegerlendirenId == id))
            ModelState.AddModelError(nameof(model.RolId),
                "Bu kişi başvuru değerlendirmiş; personel kaydı kaldırılamaz. Rolünü personel olarak bırakın.");

        if (!ModelState.IsValid)
            return await FormGosterAsync(model);

        // [DB] UPDATE kullanici SET ... WHERE kullanici_id = @id
        //      + personel satırı için INSERT / UPDATE / DELETE (PersonelKaydiniAyarla'ya göre). Hepsi tek SaveChanges.
        FormuAktar(model, kullanici);
        PersonelKaydiniAyarla(model, kullanici, rolAd!);
        if (!await KaydetAsync(model))
            return await FormGosterAsync(model);

        TempData["Basari"] = $"{kullanici.Ad} {kullanici.Soyad} güncellendi."
            + (id == User.KullaniciId() ? "" : " (Rol/barınak değişikliği kullanıcı tekrar giriş yapınca geçerli olur.)");
        return RedirectToAction(nameof(Index));
    }

    // ===================== ŞİFRE SIFIRLA =====================
    [HttpGet]
    public async Task<IActionResult> SifreSifirla(int id)
    {
        // [DB] SELECT * FROM kullanici WHERE kullanici_id = @id
        var k = await db.Kullanicis.FindAsync(id);
        if (k == null)
            return NotFound();
        return View(new SifreSifirlaViewModel { KullaniciId = k.KullaniciId, AdSoyad = $"{k.Ad} {k.Soyad}", Email = k.Email });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SifreSifirla(int id, SifreSifirlaViewModel model)
    {
        if (id != model.KullaniciId)
            return BadRequest();

        // [DB] SELECT * FROM kullanici WHERE kullanici_id = @id
        var k = await db.Kullanicis.FindAsync(id);
        if (k == null)
            return NotFound();

        model.AdSoyad = $"{k.Ad} {k.Soyad}";
        model.Email = k.Email;
        if (!ModelState.IsValid)
            return View(model);

        // [DB] UPDATE kullanici SET sifre_hash = @yeniHash WHERE kullanici_id = @id
        k.SifreHash = BCrypt.Net.BCrypt.HashPassword(model.YeniSifre);
        await db.SaveChangesAsync();

        TempData["Basari"] = $"{model.AdSoyad} kullanıcısının şifresi değiştirildi.";
        return RedirectToAction(nameof(Index));
    }

    // ===================== SİL =====================
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var satir = await SatirGetirAsync(id);
        if (satir == null)
            return NotFound();
        return View(new KullaniciSilViewModel { Kullanici = satir, Engel = await SilmeEngeliAsync(satir) });
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var satir = await SatirGetirAsync(id);
        if (satir == null)
            return NotFound();

        if (await SilmeEngeliAsync(satir) is string engel)
        {
            TempData["Hata"] = engel;
            return RedirectToAction(nameof(Delete), new { id });
        }

        // [DB] DELETE FROM kullanici WHERE kullanici_id = @id
        //      Personel satırı DB'de ON DELETE CASCADE ile kendiliğinden silinir.
        var kullanici = await db.Kullanicis.FindAsync(id);
        db.Kullanicis.Remove(kullanici!);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.IliskiliKayitVar())
        {
            TempData["Hata"] = $"{satir.AdSoyad} kullanıcısına bağlı kayıtlar (başvuru / değerlendirme) olduğu için silinemez.";
            return RedirectToAction(nameof(Delete), new { id });
        }
        catch (DbUpdateException ex) when (ex.TriggerMesaji() is string mesaj)
        {
            TempData["Hata"] = mesaj;
            return RedirectToAction(nameof(Delete), new { id });
        }

        TempData["Basari"] = $"{satir.AdSoyad} silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ===================== yardımcılar =====================

    /// <summary>Liste satırı: kullanıcı + rol adı + (personelse) barınak/görev + başvuru ve değerlendirme sayıları.</summary>
    private static IQueryable<KullaniciListeSatiri> Satirlar(IQueryable<Kullanici> sorgu) =>
        sorgu.Select(k => new KullaniciListeSatiri
        {
            KullaniciId = k.KullaniciId,
            Ad = k.Ad,
            Soyad = k.Soyad,
            Email = k.Email,
            Telefon = k.Telefon,
            Rol = k.Rol.Ad,
            BarinakAd = k.Personel != null ? k.Personel.Barinak.Ad : null,
            Gorev = k.Personel != null ? k.Personel.Gorev : null,
            BasvuruSayisi = k.Basvurus.Count(),
            DegerlendirmeSayisi = k.Personel != null ? k.Personel.Basvurus.Count() : 0
        });

    /// <summary>[DB] SELECT ... FROM kullanici JOIN rol ... WHERE kullanici_id = @id LIMIT 1</summary>
    private Task<KullaniciListeSatiri?> SatirGetirAsync(int id) =>
        Satirlar(db.Kullanicis.Where(k => k.KullaniciId == id)).FirstOrDefaultAsync();

    private async Task<string?> SilmeEngeliAsync(KullaniciListeSatiri k)
    {
        if (k.KullaniciId == User.KullaniciId())
            return "Kendi hesabınızı silemezsiniz.";
        if (k.Rol == Roller.Admin && await AdminSayisiAsync() <= 1)
            return "Sistemdeki son admin silinemez.";
        if (k.BasvuruSayisi > 0)
            return $"{k.AdSoyad} kullanıcısının {k.BasvuruSayisi} sahiplenme başvurusu kayıtlı olduğu için silinemez.";
        if (k.DegerlendirmeSayisi > 0)
            return $"{k.AdSoyad} {k.DegerlendirmeSayisi} başvuruyu değerlendirmiş olduğu için silinemez.";
        return null;
    }

    /// <summary>[DB] SELECT COUNT(*) FROM kullanici k JOIN rol r ... WHERE r.ad = 'admin'</summary>
    private Task<int> AdminSayisiAsync() => db.Kullanicis.CountAsync(k => k.Rol.Ad == Roller.Admin);

    /// <summary>[DB] SELECT rol_id FROM rol WHERE ad = @ad</summary>
    private Task<int?> RolIdAsync(string ad) =>
        db.Rols.Where(r => r.Ad == ad).Select(r => (int?)r.RolId).FirstOrDefaultAsync();

    /// <summary>Personel: barınak + görev zorunlu. Admin: ikisi de doluysa personel kaydı tutulur (başvuru değerlendirebilsin diye).</summary>
    private static bool PersonelBilgisiGerekli(string? rolAd, KullaniciFormViewModel model) =>
        rolAd == Roller.Personel
        || (rolAd == Roller.Admin && model.BarinakId.HasValue && !string.IsNullOrWhiteSpace(model.Gorev));

    /// <summary>Form kontrolleri; seçilen rolün adını döner (geçersizse null).</summary>
    private async Task<string?> KontrolEtAsync(KullaniciFormViewModel model)
    {
        string? rolAd = null;
        if (model.RolId.HasValue)
        {
            // [DB] SELECT ad FROM rol WHERE rol_id = @rolId
            rolAd = await db.Rols.Where(r => r.RolId == model.RolId).Select(r => r.Ad).FirstOrDefaultAsync();
            if (rolAd == null)
                ModelState.AddModelError(nameof(model.RolId), "Seçilen rol bulunamadı.");
        }

        if (!string.IsNullOrWhiteSpace(model.Email))
        {
            var email = model.Email.Trim().ToLowerInvariant();
            // [DB] SELECT EXISTS (... FROM kullanici WHERE email = @email AND kullanici_id <> @id)
            if (await db.Kullanicis.AnyAsync(k => k.Email == email && k.KullaniciId != model.KullaniciId))
                ModelState.AddModelError(nameof(model.Email), "Bu e-posta adresiyle başka bir kullanıcı var.");
        }

        if (rolAd == Roller.Personel)
        {
            if (!model.BarinakId.HasValue)
                ModelState.AddModelError(nameof(model.BarinakId), "Personel için barınak seçiniz.");
            if (string.IsNullOrWhiteSpace(model.Gorev))
                ModelState.AddModelError(nameof(model.Gorev), "Personel için görev giriniz.");
        }
        else if (rolAd == Roller.Admin && (model.BarinakId.HasValue != !string.IsNullOrWhiteSpace(model.Gorev)))
        {
            ModelState.AddModelError(nameof(model.Gorev), "Admin için personel bilgisi giriliyorsa barınak ve görev birlikte doldurulmalıdır.");
        }

        // [DB] SELECT EXISTS (SELECT 1 FROM barinak WHERE barinak_id = @id)
        if (model.BarinakId.HasValue && !await db.Barinaks.AnyAsync(b => b.BarinakId == model.BarinakId))
            ModelState.AddModelError(nameof(model.BarinakId), "Seçilen barınak bulunamadı.");

        return rolAd;
    }

    private static void FormuAktar(KullaniciFormViewModel model, Kullanici k)
    {
        k.Ad = model.Ad.Trim();
        k.Soyad = model.Soyad.Trim();
        k.Email = model.Email.Trim().ToLowerInvariant(); // DB'de chk_email_kucuk: e-posta küçük harf olmalı
        k.Telefon = string.IsNullOrWhiteSpace(model.Telefon) ? null : model.Telefon.Trim();
        k.RolId = model.RolId!.Value;
    }

    /// <summary>
    /// Rol ve forma göre personel satırını ekler / günceller / kaldırır.
    /// [DB] Burada veritabanına gidilmez; değişiklikler işaretlenir ve SaveChangesAsync'te
    ///      INSERT / UPDATE / DELETE personel olarak gönderilir.
    /// </summary>
    private void PersonelKaydiniAyarla(KullaniciFormViewModel model, Kullanici k, string rolAd)
    {
        if (PersonelBilgisiGerekli(rolAd, model))
        {
            k.Personel ??= new Personel();
            k.Personel.BarinakId = model.BarinakId!.Value;
            k.Personel.Gorev = model.Gorev!.Trim();
        }
        else if (k.Personel != null)
        {
            db.Personels.Remove(k.Personel);
            k.Personel = null;
        }
    }

    /// <summary>[DB] SaveChangesAsync + bilinen kısıt hatalarını forma yazar.</summary>
    private async Task<bool> KaydetAsync(KullaniciFormViewModel model)
    {
        try
        {
            await db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException ex) when (ex.BenzersizlikIhlali("kullanici_email_key"))
        {
            ModelState.AddModelError(nameof(model.Email), "Bu e-posta adresiyle başka bir kullanıcı var.");
        }
        catch (DbUpdateException ex) when (ex.KontrolIhlali("chk_email_format"))
        {
            ModelState.AddModelError(nameof(model.Email), "E-posta adresi geçerli bir biçimde değil.");
        }
        catch (DbUpdateException ex) when (ex.IliskiliKayitVar())
        {
            ModelState.AddModelError(string.Empty, "Bağlı kayıtlar nedeniyle işlem yapılamadı (ör. değerlendirdiği başvurular).");
        }
        catch (DbUpdateException ex) when (ex.TriggerMesaji() is string mesaj)
        {
            ModelState.AddModelError(string.Empty, mesaj);
        }
        return false;
    }

    /// <summary>Formu rol ve barınak açılır listeleriyle gösterir.</summary>
    private async Task<IActionResult> FormGosterAsync(KullaniciFormViewModel model)
    {
        // [DB] SELECT rol_id, ad FROM rol ORDER BY rol_id
        ViewBag.Roller = await db.Rols.OrderBy(r => r.RolId)
            .Select(r => new SelectListItem(r.Ad, r.RolId.ToString(), r.RolId == model.RolId)).ToListAsync();
        ViewBag.Barinaklar = await Secenekler.BarinaklarAsync(db, model.BarinakId);
        return View(model);
    }
}
