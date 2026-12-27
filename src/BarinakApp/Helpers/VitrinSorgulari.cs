using BarinakApp.Data;
using BarinakApp.Models;
using BarinakApp.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace BarinakApp.Helpers;

/// <summary>
/// Vitrin (herkese açık hayvan listesi) sorguları. Ana sayfa ve VitrinController ortak kullanır.
/// Not: IQueryable döndüren metotlar veritabanına gitmez, sadece sorguyu hazırlar.
/// Sorgu, controller'da ToListAsync / CountAsync çağrılınca tek bir SQL olarak çalışır.
/// </summary>
public static class VitrinSorgulari
{
    /// <summary>Sahiplenmeye açık hayvanlar: WHERE durum IN ('Sahiplendirilebilir', 'Başvuruda')</summary>
    public static IQueryable<Hayvan> Basvurulabilirler(AppDbContext db) =>
        db.Hayvans.Where(h => HayvanDurumlari.Basvurulabilir.Contains(h.Durum));

    /// <summary>GET filtrelerini (tür, cins, barınak, cinsiyet, yaş grubu) sorguya WHERE koşulu olarak ekler.</summary>
    public static IQueryable<Hayvan> FiltreUygula(IQueryable<Hayvan> sorgu, VitrinFiltre filtre)
    {
        if (filtre.TurId.HasValue)
            sorgu = sorgu.Where(h => h.Cins.TurId == filtre.TurId);
        if (filtre.CinsId.HasValue)
            sorgu = sorgu.Where(h => h.CinsId == filtre.CinsId);
        if (filtre.BarinakId.HasValue)
            sorgu = sorgu.Where(h => h.BarinakId == filtre.BarinakId);
        if (filtre.Cinsiyet is "E" or "D")
        {
            var c = filtre.Cinsiyet[0];
            sorgu = sorgu.Where(h => h.Cinsiyet == c);
        }

        // Yaş grubu doğum tarihinden hesaplanır (yaş veritabanında saklanmaz).
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var birYil = bugun.AddYears(-1);
        var ucYil = bugun.AddYears(-3);
        return filtre.Yas switch
        {
            YasGruplari.Yavru => sorgu.Where(h => h.DogumTarihi > birYil),
            YasGruplari.Genc => sorgu.Where(h => h.DogumTarihi <= birYil && h.DogumTarihi > ucYil),
            YasGruplari.Yetiskin => sorgu.Where(h => h.DogumTarihi <= ucYil),
            _ => sorgu
        };
    }

    /// <summary>
    /// Kart için gereken alanlar. EF bunu JOIN'li tek bir SELECT'e çevirir:
    /// hayvan + cins + tur + barinak, ilk fotoğraf (alt sorgu) ve aşısı var mı (EXISTS).
    /// </summary>
    public static IQueryable<VitrinKart> KartSorgusu(IQueryable<Hayvan> sorgu) =>
        sorgu.Select(h => new VitrinKart
        {
            HayvanId = h.HayvanId,
            Ad = h.Ad,
            TurAd = h.Cins.Tur.Ad,
            CinsAd = h.Cins.Ad,
            Cinsiyet = h.Cinsiyet,
            DogumTarihi = h.DogumTarihi,
            BarinakAd = h.Barinak.Ad,
            Durum = h.Durum,
            FotoUrl = h.HayvanFotos.OrderBy(f => f.FotoId).Select(f => f.Url).FirstOrDefault(),
            Asili = h.SaglikKaydis.Any(s => s.Tip == SaglikKaydiTipleri.Asi)
        });

    /// <summary>Filtre çubuğunun açılır listeleri.</summary>
    public static async Task<VitrinFiltreFormu> FiltreFormuAsync(AppDbContext db, VitrinFiltre filtre, bool sifirlaGoster) =>
        new()
        {
            Filtre = filtre,
            SifirlaGoster = sifirlaGoster,
            // [DB] Her biri ayrı bir SELECT: tur, cins (JOIN tur), barinak tabloları
            Turler = await Secenekler.TurlerAsync(db, filtre.TurId),
            Cinsler = await Secenekler.CinslerAsync(db, filtre.CinsId),
            Barinaklar = await Secenekler.BarinaklarAsync(db, filtre.BarinakId)
        };
}
