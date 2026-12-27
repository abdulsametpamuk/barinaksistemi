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
/// Rapor / sorgu ekranları (hocanın şartı: sorgulara arayüzden erişim) — admin ve personel.
/// Personel sadece kendi barınağının verilerini görür.
/// Barınak Doluluk raporu veritabanı function'ından (fn_barinak_doluluk), diğerleri EF Core LINQ ile.
/// </summary>
[Authorize(Roles = Roller.AdminVeyaPersonel)]
public class RaporController(AppDbContext db) : Controller
{
    private const int VarsayilanAsiGunSiniri = 365;

    // ===================== ÖZET =====================
    public async Task<IActionResult> Index()
    {
        var hayvanlar = YetkiliHayvanlar();
        var basvurular = YetkiliBasvurular();

        var model = new RaporOzetViewModel
        {
            // [DB] SELECT COUNT(*) FROM hayvan (+ barınak kısıtı)
            ToplamHayvan = await hayvanlar.CountAsync(),
            // [DB] SELECT durum, COUNT(*) FROM hayvan GROUP BY durum
            HayvanDurumSayilari = await hayvanlar.GroupBy(h => h.Durum)
                .Select(g => new { g.Key, Sayi = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Sayi),
            // [DB] SELECT COUNT(*) FROM basvuru [WHERE durum = 'Beklemede']
            ToplamBasvuru = await basvurular.CountAsync(),
            BekleyenBasvuru = await basvurular.CountAsync(b => b.Durum == BasvuruDurumlari.Beklemede),
            AsiGecikmisHayvan = (await AsiTakibiSorgusuAsync(VarsayilanAsiGunSiniri)).Count,
            TekBarinak = User.KisitliBarinakId() != null
        };
        return View(model);
    }

    // ===================== 1) BARINAK DOLULUK =====================
    public async Task<IActionResult> BarinakDoluluk() =>
        // [DB] SELECT * FROM fn_barinak_doluluk(@barinakId)  — veritabanı function'ı (Helpers/Prosedurler.cs)
        //      Personel → sadece kendi barınağı, admin → NULL (tüm barınaklar).
        View(await db.BarinakDolulukAsync(User.KisitliBarinakId()));

    // ===================== 2) TÜR / CİNS DAĞILIMI =====================
    public async Task<IActionResult> TurDagilimi()
    {
        // [DB] SELECT t.ad, c.ad, COUNT(*), COUNT(*) FILTER (...)...
        //      FROM hayvan JOIN cins c JOIN tur t GROUP BY t.ad, c.ad ORDER BY ...
        var satirlar = await YetkiliHayvanlar()
            .GroupBy(h => new { TurAd = h.Cins.Tur.Ad, CinsAd = h.Cins.Ad })
            .Select(g => new TurDagilimiSatiri
            {
                TurAd = g.Key.TurAd,
                CinsAd = g.Key.CinsAd,
                Toplam = g.Count(),
                Sahiplendirilebilir = g.Count(h => h.Durum == HayvanDurumlari.Sahiplendirilebilir),
                Sahiplendirilen = g.Count(h => h.Durum == HayvanDurumlari.Sahiplendirildi)
            })
            .OrderBy(s => s.TurAd).ThenByDescending(s => s.Toplam).ThenBy(s => s.CinsAd)
            .ToListAsync();

        return View(satirlar);
    }

    // ===================== 3) BAŞVURU İSTATİSTİKLERİ =====================
    public async Task<IActionResult> BasvuruIstatistik()
    {
        var basvurular = YetkiliBasvurular();
        var birYilOnce = DateTime.Today.AddMonths(-11);
        var baslangic = new DateTime(birYilOnce.Year, birYilOnce.Month, 1);

        var model = new BasvuruIstatistikViewModel
        {
            // [DB] SELECT durum, COUNT(*) FROM basvuru GROUP BY durum
            DurumSayilari = await basvurular.GroupBy(b => b.Durum)
                .Select(g => new { g.Key, Sayi = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Sayi),

            // [DB] Son 12 ay: SELECT yıl, ay, COUNT(*) ... FROM basvuru WHERE tarih >= @baslangic
            //      GROUP BY date_part('year', tarih), date_part('month', tarih)
            Aylik = await basvurular
                .Where(b => b.Tarih >= baslangic)
                .GroupBy(b => new { b.Tarih.Year, b.Tarih.Month })
                .Select(g => new AylikBasvuruSatiri
                {
                    Yil = g.Key.Year,
                    Ay = g.Key.Month,
                    Toplam = g.Count(),
                    Onaylanan = g.Count(b => b.Durum == BasvuruDurumlari.Onaylandi),
                    Reddedilen = g.Count(b => b.Durum == BasvuruDurumlari.Reddedildi),
                    Bekleyen = g.Count(b => b.Durum == BasvuruDurumlari.Beklemede)
                })
                .OrderByDescending(s => s.Yil).ThenByDescending(s => s.Ay)
                .ToListAsync(),

            // [DB] En çok başvuru alan 10 hayvan: ... WHERE EXISTS (basvuru) ORDER BY başvuru sayısı DESC LIMIT 10
            EnCokBasvurulan = await YetkiliHayvanlar()
                .Where(h => h.Basvurus.Any())
                .Select(h => new PopulerHayvanSatiri
                {
                    HayvanId = h.HayvanId,
                    HayvanAd = h.Ad,
                    BarinakAd = h.Barinak.Ad,
                    Durum = h.Durum,
                    BasvuruSayisi = h.Basvurus.Count(),
                    BekleyenSayisi = h.Basvurus.Count(b => b.Durum == BasvuruDurumlari.Beklemede)
                })
                .OrderByDescending(s => s.BasvuruSayisi).ThenBy(s => s.HayvanAd)
                .Take(10)
                .ToListAsync()
        };
        return View(model);
    }

    // ===================== 4) AŞI TAKİBİ =====================
    // Son aşısı X günden eski veya hiç aşısı olmayan (sahiplendirilmemiş) hayvanlar: /Rapor/AsiTakibi?gun=180
    public async Task<IActionResult> AsiTakibi(int gun = VarsayilanAsiGunSiniri)
    {
        if (gun is < 1 or > 3650)
            gun = VarsayilanAsiGunSiniri;
        return View(new AsiTakibiViewModel { GunSiniri = gun, Hayvanlar = await AsiTakibiSorgusuAsync(gun) });
    }

    // ===================== 5) DURUM GEÇMİŞİ =====================
    // hayvan_durum_log tablosu: trigger trg_hayvan_durum_log her durum değişikliğinde doldurur.
    public async Task<IActionResult> DurumGecmisi(int? hayvanId)
    {
        var sorgu = db.HayvanDurumLogs.BarinagaGore(User.KisitliBarinakId());
        if (hayvanId.HasValue)
            sorgu = sorgu.Where(l => l.HayvanId == hayvanId);

        var model = new DurumGecmisiViewModel
        {
            HayvanId = hayvanId,
            // [DB] SELECT hayvan_id, ad FROM hayvan ORDER BY ad  → hayvan seçim listesi
            Hayvanlar = await YetkiliHayvanlar().OrderBy(h => h.Ad)
                .Select(h => new SelectListItem(h.Ad, h.HayvanId.ToString(), h.HayvanId == hayvanId)).ToListAsync(),
            // [DB] SELECT ... FROM hayvan_durum_log l JOIN hayvan JOIN barinak ORDER BY degisim_zamani DESC LIMIT 200
            Kayitlar = await sorgu
                .OrderByDescending(l => l.DegisimZamani).ThenByDescending(l => l.LogId)
                .Take(200)
                .Select(l => new DurumGecmisiSatiri
                {
                    Zaman = l.DegisimZamani,
                    HayvanId = l.HayvanId,
                    HayvanAd = l.Hayvan.Ad,
                    BarinakAd = l.Hayvan.Barinak.Ad,
                    EskiDurum = l.EskiDurum,
                    YeniDurum = l.YeniDurum
                })
                .ToListAsync()
        };
        return View(model);
    }

    // ===================== yardımcılar =====================

    private IQueryable<Hayvan> YetkiliHayvanlar() => db.Hayvans.BarinagaGore(User.KisitliBarinakId());

    private IQueryable<Basvuru> YetkiliBasvurular() => db.Basvurus.BarinagaGore(User.KisitliBarinakId());

    private async Task<List<AsiTakibiSatiri>> AsiTakibiSorgusuAsync(int gun)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var sinir = bugun.AddDays(-gun);

        // [DB] SELECT h.*, (SELECT MAX(tarih) FROM saglik_kaydi WHERE hayvan_id = h.hayvan_id AND tip = 'Aşı') AS son_asi
        //      FROM hayvan h ... WHERE durum <> 'Sahiplendirildi' AND (son_asi IS NULL OR son_asi < @sinir)
        var liste = await YetkiliHayvanlar()
            .Where(h => h.Durum != HayvanDurumlari.Sahiplendirildi)
            .Select(h => new AsiTakibiSatiri
            {
                HayvanId = h.HayvanId,
                HayvanAd = h.Ad,
                TurAd = h.Cins.Tur.Ad,
                BarinakAd = h.Barinak.Ad,
                Durum = h.Durum,
                SonAsi = h.SaglikKaydis.Where(s => s.Tip == SaglikKaydiTipleri.Asi).Max(s => (DateOnly?)s.Tarih)
            })
            .Where(x => x.SonAsi == null || x.SonAsi < sinir)
            .ToListAsync();

        // Buradan sonrası bellekte: geçen gün sayısı ve sıralama.
        foreach (var x in liste)
            x.GecenGun = x.SonAsi is DateOnly d ? bugun.DayNumber - d.DayNumber : null;

        // Hiç aşısı olmayanlar en üstte, sonra en uzun süredir aşılanmayanlar
        return liste.OrderBy(x => x.SonAsi.HasValue).ThenByDescending(x => x.GecenGun).ThenBy(x => x.HayvanAd).ToList();
    }
}
