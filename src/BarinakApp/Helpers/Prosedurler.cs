using BarinakApp.Data;
using BarinakApp.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace BarinakApp.Helpers;

/// <summary>
/// [DB] Veritabanındaki stored procedure / function çağrıları (kodları: database/prosedur.sql, anlatım: PROSEDUR.md).
///
/// - Procedure → ExecuteSqlInterpolatedAsync($"CALL ...")
/// - Tablo döndüren function → SqlQuery&lt;T&gt;($"SELECT ... FROM fn_...()")
/// - $"...{x}..." içindeki değerler SQL metnine yapıştırılmaz, parametre (@p0, @p1) olarak gönderilir
///   → SQL injection olmaz.
/// - Procedure bir kuralı bozarsa RAISE EXCEPTION ile Türkçe mesaj verir (SqlState P0001).
///   Bu hata C#'a PostgresException olarak gelir; controller'da şöyle yakalanır:
///     catch (PostgresException ex) when (ex.ProsedurMesaji() is string m) { TempData["Hata"] = m; }
/// </summary>
public static class Prosedurler
{
    /// <summary>[DB] CALL sp_basvuru_olustur(hayvan, kullanıcı) → INSERT basvuru (trigger hayvanı "Başvuruda" yapar).</summary>
    public static Task BasvuruOlusturAsync(this AppDbContext db, int hayvanId, int kullaniciId) =>
        db.Database.ExecuteSqlInterpolatedAsync($"CALL sp_basvuru_olustur({hayvanId}, {kullaniciId})");

    /// <summary>[DB] CALL sp_basvuru_karar(başvuru, personel, 'Onaylandı' / 'Reddedildi') → UPDATE basvuru.</summary>
    public static Task BasvuruKararAsync(this AppDbContext db, int basvuruId, int personelId, string karar) =>
        db.Database.ExecuteSqlInterpolatedAsync($"CALL sp_basvuru_karar({basvuruId}, {personelId}, {karar})");

    /// <summary>[DB] CALL sp_hayvan_transfer(hayvan, yeni barınak) → UPDATE hayvan.barinak_id (kapasite kontrollü).</summary>
    public static Task HayvanTransferAsync(this AppDbContext db, int hayvanId, int yeniBarinakId) =>
        db.Database.ExecuteSqlInterpolatedAsync($"CALL sp_hayvan_transfer({hayvanId}, {yeniBarinakId})");

    /// <summary>
    /// [DB] SELECT * FROM fn_barinak_doluluk(...) — barinakId null ise tüm barınaklar.
    /// Function'ın kolonları snake_case (barinak_ad); "AS" ile C# özellik adlarına (BarinakAd) eşlenir.
    /// </summary>
    public static Task<List<BarinakDolulukSatiri>> BarinakDolulukAsync(this AppDbContext db, int? barinakId = null)
    {
        var sorgu = barinakId is int id
            ? db.Database.SqlQuery<BarinakDolulukSatiri>($"""
                SELECT barinak_id AS "BarinakId", barinak_ad AS "BarinakAd", kapasite AS "Kapasite",
                       barinakta AS "Barinakta", bos_yer AS "BosYer", tedavide AS "Tedavide",
                       sahiplendirilen AS "Sahiplendirilen", personel_sayisi AS "PersonelSayisi",
                       doluluk_yuzdesi AS "DolulukYuzdesi"
                FROM fn_barinak_doluluk({id})
                """)
            : db.Database.SqlQuery<BarinakDolulukSatiri>($"""
                SELECT barinak_id AS "BarinakId", barinak_ad AS "BarinakAd", kapasite AS "Kapasite",
                       barinakta AS "Barinakta", bos_yer AS "BosYer", tedavide AS "Tedavide",
                       sahiplendirilen AS "Sahiplendirilen", personel_sayisi AS "PersonelSayisi",
                       doluluk_yuzdesi AS "DolulukYuzdesi"
                FROM fn_barinak_doluluk()
                """);
        return sorgu.ToListAsync();
    }
}
