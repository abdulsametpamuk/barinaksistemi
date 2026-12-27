using BarinakApp.Data;
using BarinakApp.Helpers;
using BarinakApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BarinakApp.Controllers;

/// <summary>
/// Herkese açık hayvan vitrini (giriş gerekmez): sahiplenmeye açık hayvanlar.
/// Başvuru işlemi BasvuruController'dadır (sahiplenici).
/// </summary>
[AllowAnonymous]
public class VitrinController(AppDbContext db) : Controller
{
    // /Vitrin?turId=1&yas=genc ...
    public async Task<IActionResult> Index([FromQuery] VitrinFiltre filtre)
    {
        var sorgu = VitrinSorgulari.FiltreUygula(VitrinSorgulari.Basvurulabilirler(db), filtre);

        var model = new VitrinListeViewModel
        {
            Form = await VitrinSorgulari.FiltreFormuAsync(db, filtre, sifirlaGoster: true),

            // [DB] SELECT ... FROM hayvan JOIN cins JOIN tur JOIN barinak WHERE (filtreler) ORDER BY ...
            //      Önce sahiplendirilebilir olanlar, sonra ada göre.
            Hayvanlar = await VitrinSorgulari.KartSorgusu(sorgu)
                .OrderBy(k => k.Durum == HayvanDurumlari.Sahiplendirilebilir ? 0 : 1)
                .ThenBy(k => k.Ad)
                .ToListAsync()
        };
        return View(model);
    }

    // /Vitrin/Detay/5
    public async Task<IActionResult> Detay(int id)
    {
        var sorgu = db.Hayvans.Where(h => h.HayvanId == id);

        // [DB] SELECT ... FROM hayvan JOIN ... WHERE hayvan_id = @id LIMIT 1
        var kart = await VitrinSorgulari.KartSorgusu(sorgu).FirstOrDefaultAsync();
        if (kart == null)
            return NotFound();

        // [DB] SELECT b.adres FROM hayvan h JOIN barinak b ... WHERE h.hayvan_id = @id
        var adres = await sorgu.Select(h => h.Barinak.Adres).FirstAsync();

        // [DB] SELECT url FROM hayvan_foto WHERE hayvan_id = @id ORDER BY foto_id
        var fotolar = await db.HayvanFotos.Where(f => f.HayvanId == id)
            .OrderBy(f => f.FotoId).Select(f => f.Url).ToListAsync();

        // [DB] SELECT tip, tarih FROM saglik_kaydi WHERE hayvan_id = @id  (özet aşağıda bellekte hesaplanır)
        var saglik = await db.SaglikKaydis.Where(s => s.HayvanId == id)
            .Select(s => new { s.Tip, s.Tarih }).ToListAsync();

        var model = new VitrinDetayViewModel
        {
            Hayvan = kart,
            BarinakAdres = adres,
            Fotolar = fotolar,
            SaglikOzeti = saglik.GroupBy(s => s.Tip)
                .Select(g => (g.Key, g.Count()))
                .OrderBy(x => Array.IndexOf(SaglikKaydiTipleri.Hepsi, x.Key))
                .ToList(),
            SonAsiTarihi = saglik.Where(s => s.Tip == SaglikKaydiTipleri.Asi).Max(s => (DateOnly?)s.Tarih),
            SonMuayeneTarihi = saglik.Where(s => s.Tip == SaglikKaydiTipleri.Muayene).Max(s => (DateOnly?)s.Tarih),
            Basvurulabilir = HayvanDurumlari.Basvurulabilir.Contains(kart.Durum)
        };

        // Sahiplenici giriş yaptıysa: bu hayvana bekleyen başvurusu var mı?
        if (User.IsInRole(Roller.Sahiplenici) && User.KullaniciId() is int kullaniciId)
        {
            // [DB] SELECT EXISTS (SELECT 1 FROM basvuru WHERE hayvan_id = @id AND kullanici_id = @k AND durum = 'Beklemede')
            model.BekleyenBasvurusuVar = await db.Basvurus.AnyAsync(b =>
                b.HayvanId == id && b.KullaniciId == kullaniciId && b.Durum == BasvuruDurumlari.Beklemede);
        }

        return View(model);
    }
}
