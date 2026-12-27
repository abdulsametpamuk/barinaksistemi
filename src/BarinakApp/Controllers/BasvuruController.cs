using BarinakApp.Data;
using BarinakApp.Helpers;
using BarinakApp.Models;
using BarinakApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BarinakApp.Controllers;

/// <summary>
/// Sahiplenme başvuruları.
///  - Sahiplenici: Olustur (stored procedure), Basvurularim, Iptal
///  - Admin / personel: değerlendirme listesi, detay, Onayla / Reddet (stored procedure)
/// Hayvan durumunun değişmesi (örn. "Başvuruda", "Sahiplendirildi") C#'ta yazılmaz → veritabanı trigger'ları yapar.
/// </summary>
[Authorize]
public class BasvuruController(AppDbContext db) : Controller
{
    // ===================== SAHİPLENİCİ =====================

    /// <summary>Başvuru onay sayfası: /Basvuru/Olustur?hayvanId=3</summary>
    [HttpGet]
    [Authorize(Roles = Roller.Sahiplenici)]
    public async Task<IActionResult> Olustur(int hayvanId)
    {
        var hayvan = await HayvanKartiAsync(hayvanId);
        if (hayvan == null)
            return NotFound();

        if (await BasvuruEngeliAsync(hayvan) is string engel)
        {
            TempData["Hata"] = engel;
            return RedirectToAction("Detay", "Vitrin", new { id = hayvanId });
        }

        return View(new BasvuruOlusturViewModel { Hayvan = hayvan });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Sahiplenici)]
    [ActionName("Olustur")]
    public async Task<IActionResult> OlusturOnay(int hayvanId)
    {
        var hayvan = await HayvanKartiAsync(hayvanId);
        if (hayvan == null)
            return NotFound();

        if (await BasvuruEngeliAsync(hayvan) is string engel)
        {
            TempData["Hata"] = engel;
            return RedirectToAction("Detay", "Vitrin", new { id = hayvanId });
        }

        // [DB] CALL sp_basvuru_olustur(@hayvanId, @kullaniciId)
        //      Procedure kontrolleri yapar ve INSERT INTO basvuru ... çalıştırır (tarih/durum DB varsayılanı).
        //      Ardından trigger trg_basvuru_eklendi hayvanı "Başvuruda" yapar.
        try
        {
            await db.BasvuruOlusturAsync(hayvanId, User.KullaniciId()!.Value);
        }
        catch (PostgresException ex) when (ex.BenzersizlikIhlali("uq_basvuru_tek_bekleyen"))
        {
            // Aynı anda iki kez gönderilirse DB'deki kısmi unique index yakalar.
            TempData["Hata"] = $"{hayvan.Ad} için zaten değerlendirilmeyi bekleyen bir başvurunuz var.";
            return RedirectToAction(nameof(Basvurularim));
        }
        catch (PostgresException ex) when (ex.ProsedurMesaji() is string mesaj)
        {
            TempData["Hata"] = mesaj; // procedure'ün Türkçe hata mesajı
            return RedirectToAction("Detay", "Vitrin", new { id = hayvanId });
        }

        TempData["Basari"] = $"{hayvan.Ad} için başvurunuz alındı. Barınak personeli değerlendirdiğinde durumunu buradan takip edebilirsiniz.";
        return RedirectToAction(nameof(Basvurularim));
    }

    /// <summary>Giriş yapan sahiplenicinin başvuruları.</summary>
    [Authorize(Roles = Roller.Sahiplenici)]
    public async Task<IActionResult> Basvurularim()
    {
        var kullaniciId = User.KullaniciId()!.Value;

        // [DB] SELECT ... FROM basvuru b JOIN hayvan h JOIN cins JOIN tur JOIN barinak
        //      LEFT JOIN personel/kullanici (değerlendiren) WHERE b.kullanici_id = @id ORDER BY b.tarih DESC
        var liste = await db.Basvurus
            .Where(b => b.KullaniciId == kullaniciId)
            .OrderByDescending(b => b.Tarih)
            .Select(b => new BasvurumSatiri
            {
                BasvuruId = b.BasvuruId,
                Tarih = b.Tarih,
                Durum = b.Durum,
                DegerlendirenAdSoyad = b.Degerlendiren == null
                    ? null
                    : b.Degerlendiren.Kullanici.Ad + " " + b.Degerlendiren.Kullanici.Soyad,
                HayvanId = b.HayvanId,
                HayvanAd = b.Hayvan.Ad,
                TurAd = b.Hayvan.Cins.Tur.Ad,
                CinsAd = b.Hayvan.Cins.Ad,
                BarinakAd = b.Hayvan.Barinak.Ad,
                HayvanDurum = b.Hayvan.Durum,
                FotoUrl = b.Hayvan.HayvanFotos.OrderBy(f => f.FotoId).Select(f => f.Url).FirstOrDefault()
            })
            .ToListAsync();

        return View(liste);
    }

    /// <summary>Beklemedeki kendi başvurusunu iptal eder (kayıt silinir).</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Sahiplenici)]
    public async Task<IActionResult> Iptal(int id)
    {
        var kullaniciId = User.KullaniciId()!.Value;

        // [DB] SELECT b.*, h.* FROM basvuru b JOIN hayvan h ... WHERE b.basvuru_id = @id AND b.kullanici_id = @k
        var basvuru = await db.Basvurus
            .Include(b => b.Hayvan)
            .FirstOrDefaultAsync(b => b.BasvuruId == id && b.KullaniciId == kullaniciId);
        if (basvuru == null)
            return NotFound();

        if (basvuru.Durum != BasvuruDurumlari.Beklemede)
        {
            TempData["Hata"] = "Sadece beklemedeki başvurular iptal edilebilir.";
            return RedirectToAction(nameof(Basvurularim));
        }

        // [DB] DELETE FROM basvuru WHERE basvuru_id = @id
        //      Trigger trg_basvuru_iptal: bekleyen başvuru kalmadıysa hayvanı tekrar "Sahiplendirilebilir" yapar.
        db.Basvurus.Remove(basvuru);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.TriggerMesaji() is string mesaj)
        {
            TempData["Hata"] = mesaj;
            return RedirectToAction(nameof(Basvurularim));
        }

        TempData["Basari"] = $"{basvuru.Hayvan.Ad} için başvurunuz iptal edildi.";
        return RedirectToAction(nameof(Basvurularim));
    }

    // ===================== DEĞERLENDİRME (admin / personel) =====================

    /// <summary>Başvuru listesi: /Basvuru?durum=Beklemede (varsayılan), durum=hepsi → tümü.</summary>
    [Authorize(Roles = Roller.AdminVeyaPersonel)]
    public async Task<IActionResult> Index(string? durum = BasvuruDurumlari.Beklemede)
    {
        if (durum == "hepsi" || (durum != null && !BasvuruDurumlari.Hepsi.Contains(durum)))
            durum = null;

        var yetkili = YetkiliBasvurular();

        // [DB] SELECT durum, COUNT(*) FROM basvuru (+ barınak kısıtı) GROUP BY durum  → sekmelerdeki sayılar
        var sayilar = await yetkili.GroupBy(b => b.Durum)
            .Select(g => new { g.Key, Sayi = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Sayi);

        // [DB] SELECT ... FROM basvuru JOIN hayvan JOIN kullanici ... [WHERE durum = @durum]
        var sorgu = durum == null ? yetkili : yetkili.Where(b => b.Durum == durum);
        var satirlar = await DegerlendirmeSatirlari(sorgu).ToListAsync();

        var model = new BasvuruDegerlendirmeListeViewModel
        {
            Durum = durum,
            DurumSayilari = sayilar,
            KararVerebilir = await DegerlendirenPersonelIdAsync() != null,
            // Beklemedekiler önce ve en eskiden (sıra mantığı), diğerleri en yeniden
            Basvurular = satirlar.Where(b => b.Beklemede).OrderBy(b => b.Tarih)
                .Concat(satirlar.Where(b => !b.Beklemede).OrderByDescending(b => b.Tarih))
                .ToList()
        };
        return View(model);
    }

    [Authorize(Roles = Roller.AdminVeyaPersonel)]
    public async Task<IActionResult> Detay(int id)
    {
        // [DB] SELECT ... FROM basvuru JOIN ... WHERE basvuru_id = @id LIMIT 1 (+ barınak kısıtı)
        var basvuru = await DegerlendirmeSatirlari(YetkiliBasvurular().Where(b => b.BasvuruId == id))
            .FirstOrDefaultAsync();
        if (basvuru == null)
            return NotFound();

        // [DB] Aynı hayvana yapılan diğer başvurular: ... WHERE hayvan_id = @hayvanId AND basvuru_id <> @id
        var digerleri = await DegerlendirmeSatirlari(
                YetkiliBasvurular().Where(b => b.HayvanId == basvuru.HayvanId && b.BasvuruId != id))
            .OrderByDescending(b => b.Tarih)
            .ToListAsync();

        return View(new BasvuruDetayViewModel
        {
            Basvuru = basvuru,
            AyniHayvanaDigerleri = digerleri,
            // [DB] SELECT EXISTS (... FROM basvuru WHERE hayvan_id = @h AND durum = 'Onaylandı')
            HayvanZatenOnayli = await db.Basvurus.AnyAsync(b =>
                b.HayvanId == basvuru.HayvanId && b.Durum == BasvuruDurumlari.Onaylandi),
            KararVerebilir = await DegerlendirenPersonelIdAsync() != null
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.AdminVeyaPersonel)]
    public Task<IActionResult> Onayla(int id) => KararVerAsync(id, BasvuruDurumlari.Onaylandi);

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.AdminVeyaPersonel)]
    public Task<IActionResult> Reddet(int id) => KararVerAsync(id, BasvuruDurumlari.Reddedildi);

    /// <summary>Onayla / Reddet ortak işlemi. Kararı stored procedure kaydeder.</summary>
    private async Task<IActionResult> KararVerAsync(int id, string yeniDurum)
    {
        // [DB] SELECT b.*, h.* FROM basvuru b JOIN hayvan h ... WHERE basvuru_id = @id (+ barınak kısıtı)
        var basvuru = await YetkiliBasvurular().Include(b => b.Hayvan).FirstOrDefaultAsync(b => b.BasvuruId == id);
        if (basvuru == null)
            return NotFound();

        var personelId = await DegerlendirenPersonelIdAsync();
        if (personelId == null)
        {
            TempData["Hata"] = "Değerlendirme yapabilmek için personel kaydınız olmalıdır (basvuru.degerlendiren_id → personel).";
            return RedirectToAction(nameof(Detay), new { id });
        }

        // [DB] CALL sp_basvuru_karar(@basvuruId, @personelId, @karar)
        //      Procedure kontrol eder (beklemede mi, kendi barınağı mı, çift onay var mı) ve UPDATE basvuru yapar.
        //      Onayda trigger trg_basvuru_onaylandi: hayvan → "Sahiplendirildi", diğer bekleyenler → "Reddedildi".
        try
        {
            await db.BasvuruKararAsync(id, personelId.Value, yeniDurum);
        }
        catch (PostgresException ex) when (ex.BenzersizlikIhlali("uq_basvuru_tek_onay"))
        {
            TempData["Hata"] = $"{basvuru.Hayvan.Ad} için onaylanmış başka bir başvuru var; bir hayvanın tek onaylı başvurusu olabilir.";
            return RedirectToAction(nameof(Detay), new { id });
        }
        catch (PostgresException ex) when (ex.ProsedurMesaji() is string mesaj)
        {
            TempData["Hata"] = mesaj;
            return RedirectToAction(nameof(Detay), new { id });
        }

        // Detay sayfası veriyi yeniden okur → trigger'ın değiştirdiği hayvan durumu güncel görünür.
        TempData["Basari"] = yeniDurum == BasvuruDurumlari.Onaylandi
            ? $"{basvuru.Hayvan.Ad} için başvuru onaylandı."
            : $"{basvuru.Hayvan.Ad} için başvuru reddedildi.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    // ===================== yardımcılar =====================

    /// <summary>Personel sadece kendi barınağındaki hayvanlara yapılan başvuruları görür; admin hepsini.</summary>
    private IQueryable<Basvuru> YetkiliBasvurular() => db.Basvurus.BarinagaGore(User.KisitliBarinakId());

    /// <summary>Giriş yapan kullanıcının personel kaydı varsa id'si (yoksa null → karar veremez).</summary>
    private async Task<int?> DegerlendirenPersonelIdAsync()
    {
        var kullaniciId = User.KullaniciId();
        if (kullaniciId == null)
            return null;

        // [DB] SELECT EXISTS (SELECT 1 FROM personel WHERE kullanici_id = @id)
        return await db.Personels.AnyAsync(p => p.KullaniciId == kullaniciId) ? kullaniciId : null;
    }

    /// <summary>Değerlendirme ekranı satırı: başvuru + başvuran + hayvan + değerlendiren (tek SELECT, JOIN'li).</summary>
    private static IQueryable<BasvuruDegerlendirmeSatiri> DegerlendirmeSatirlari(IQueryable<Basvuru> sorgu) =>
        sorgu.Select(b => new BasvuruDegerlendirmeSatiri
        {
            BasvuruId = b.BasvuruId,
            Tarih = b.Tarih,
            Durum = b.Durum,
            DegerlendirenAdSoyad = b.Degerlendiren == null
                ? null
                : b.Degerlendiren.Kullanici.Ad + " " + b.Degerlendiren.Kullanici.Soyad,
            KullaniciId = b.KullaniciId,
            BasvuranAdSoyad = b.Kullanici.Ad + " " + b.Kullanici.Soyad,
            BasvuranEmail = b.Kullanici.Email,
            BasvuranTelefon = b.Kullanici.Telefon,
            HayvanId = b.HayvanId,
            HayvanAd = b.Hayvan.Ad,
            TurAd = b.Hayvan.Cins.Tur.Ad,
            CinsAd = b.Hayvan.Cins.Ad,
            BarinakAd = b.Hayvan.Barinak.Ad,
            HayvanDurum = b.Hayvan.Durum,
            FotoUrl = b.Hayvan.HayvanFotos.OrderBy(f => f.FotoId).Select(f => f.Url).FirstOrDefault()
        });

    /// <summary>[DB] SELECT ... FROM hayvan JOIN ... WHERE hayvan_id = @id LIMIT 1 (kart bilgileri).</summary>
    private Task<VitrinKart?> HayvanKartiAsync(int hayvanId) =>
        VitrinSorgulari.KartSorgusu(db.Hayvans.Where(h => h.HayvanId == hayvanId)).FirstOrDefaultAsync();

    /// <summary>Başvuru yapılamıyorsa nedeni (yapılabiliyorsa null). Kullanıcıya erken ve anlaşılır mesaj için.</summary>
    private async Task<string?> BasvuruEngeliAsync(VitrinKart hayvan)
    {
        if (!HayvanDurumlari.Basvurulabilir.Contains(hayvan.Durum))
            return $"{hayvan.Ad} şu an sahiplenmeye açık değil ({hayvan.Durum}).";

        var kullaniciId = User.KullaniciId()!.Value;

        // [DB] SELECT EXISTS (... FROM basvuru WHERE hayvan_id = @h AND kullanici_id = @k AND durum = 'Beklemede')
        var bekleyenVar = await db.Basvurus.AnyAsync(b =>
            b.HayvanId == hayvan.HayvanId && b.KullaniciId == kullaniciId && b.Durum == BasvuruDurumlari.Beklemede);
        return bekleyenVar
            ? $"{hayvan.Ad} için zaten değerlendirilmeyi bekleyen bir başvurunuz var."
            : null;
    }
}
