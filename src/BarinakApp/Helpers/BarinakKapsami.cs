using BarinakApp.Models;

namespace BarinakApp.Helpers;

/// <summary>
/// "Personel sadece kendi barınağının kayıtlarını görür" kuralı (admin hepsini görür).
/// barinakId = User.KisitliBarinakId() → admin için null (filtre yok), personel için kendi barınağı.
/// Kullanım: db.Hayvans.BarinagaGore(User.KisitliBarinakId())
///
/// [DB] Bu metotlar sorguya sadece "WHERE barinak_id = @id" koşulu ekler; veritabanına kendileri gitmez.
///      Sorgu, sonunda ToListAsync / FirstOrDefaultAsync / CountAsync çağrılınca çalışır.
/// </summary>
public static class BarinakKapsami
{
    public static IQueryable<Hayvan> BarinagaGore(this IQueryable<Hayvan> sorgu, int? barinakId) =>
        barinakId is int id ? sorgu.Where(h => h.BarinakId == id) : sorgu;

    // Başvuru, sağlık kaydı ve durum geçmişi hayvan üzerinden barınağa bağlanır (JOIN hayvan).
    public static IQueryable<Basvuru> BarinagaGore(this IQueryable<Basvuru> sorgu, int? barinakId) =>
        barinakId is int id ? sorgu.Where(b => b.Hayvan.BarinakId == id) : sorgu;

    public static IQueryable<SaglikKaydi> BarinagaGore(this IQueryable<SaglikKaydi> sorgu, int? barinakId) =>
        barinakId is int id ? sorgu.Where(s => s.Hayvan.BarinakId == id) : sorgu;

    public static IQueryable<HayvanDurumLog> BarinagaGore(this IQueryable<HayvanDurumLog> sorgu, int? barinakId) =>
        barinakId is int id ? sorgu.Where(l => l.Hayvan.BarinakId == id) : sorgu;
}
