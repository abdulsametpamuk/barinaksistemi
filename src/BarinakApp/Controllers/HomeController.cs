using System.Diagnostics;
using BarinakApp.Data;
using BarinakApp.Helpers;
using BarinakApp.Models;
using BarinakApp.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BarinakApp.Controllers;

/// <summary>Ana sayfa ve hata sayfaları.</summary>
// (AppDbContext db) → "primary constructor": veritabanı bağlantısı (Program.cs'te kayıtlı) buraya otomatik verilir.
public class HomeController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var sorgu = VitrinSorgulari.Basvurulabilirler(db);

        var model = new AnaSayfaViewModel
        {
            // Filtre çubuğu Vitrin/Index'e GET ile gönderir
            Form = await VitrinSorgulari.FiltreFormuAsync(db, new VitrinFiltre(), sifirlaGoster: false),

            // [DB] SELECT ... FROM hayvan JOIN cins JOIN tur JOIN barinak
            //      WHERE durum IN (...) ORDER BY ... LIMIT 6   → en yeni 6 dost (sahiplendirilebilir olanlar önce)
            Hayvanlar = await VitrinSorgulari.KartSorgusu(sorgu)
                .OrderBy(k => k.Durum == HayvanDurumlari.Sahiplendirilebilir ? 0 : 1)
                .ThenByDescending(k => k.HayvanId)
                .Take(6)
                .ToListAsync(),

            // [DB] SELECT COUNT(*) FROM hayvan WHERE durum IN (...)
            ToplamHayvan = await sorgu.CountAsync()
        };
        return View(model);
    }

    // 404 vb. durum kodları için Türkçe sayfa (Program.cs: UseStatusCodePagesWithReExecute)
    public IActionResult DurumKodu(int kod) => View(kod);

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
