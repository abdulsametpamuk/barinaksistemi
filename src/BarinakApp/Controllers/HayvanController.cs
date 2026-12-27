using System.Text.RegularExpressions;
using BarinakApp.Data;
using BarinakApp.Helpers;
using BarinakApp.Models;
using BarinakApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BarinakApp.Controllers;

/// <summary>
/// Hayvan CRUD + fotoğraflar + transfer — admin ve personel.
/// Admin tüm barınakları, personel sadece kendi barınağını (personel.barinak_id) yönetir.
/// </summary>
[Authorize(Roles = Roller.AdminVeyaPersonel)]
public class HayvanController(AppDbContext db, IWebHostEnvironment env) : Controller
{
    private const long MaksFotoBoyutu = 5 * 1024 * 1024; // 5 MB
    private static readonly string[] IzinliUzantilar = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
    private const string YuklemeYolu = "/uploads/hayvanlar/";

    // ===================== LİSTELE (arama + filtre) =====================
    public async Task<IActionResult> Index([FromQuery] HayvanFiltre filtre)
    {
        // Sorgu adım adım kuruluyor; her Where bir WHERE koşulu ekler. Veritabanına henüz gidilmedi.
        var sorgu = YetkiliHayvanlar();

        if (KisitliBarinakId is null && filtre.BarinakId.HasValue)
            sorgu = sorgu.Where(h => h.BarinakId == filtre.BarinakId);
        if (filtre.TurId.HasValue)
            sorgu = sorgu.Where(h => h.Cins.TurId == filtre.TurId);
        if (!string.IsNullOrEmpty(filtre.Durum))
            sorgu = sorgu.Where(h => h.Durum == filtre.Durum);
        if (!string.IsNullOrWhiteSpace(filtre.Ara))
        {
            // Türkçe harflerde büyük/küçük duyarsız arama → SQL'de: WHERE ad ~ '[şŞ][aA]...' (bkz. Helpers/Arama.cs)
            var desen = Arama.Desen(filtre.Ara);
            sorgu = sorgu.Where(h => Regex.IsMatch(h.Ad, desen));
        }

        var model = new HayvanListeViewModel
        {
            Filtre = filtre,
            // [DB] Burada çalışır: SELECT ... FROM hayvan JOIN barinak JOIN cins JOIN tur WHERE (filtreler) ORDER BY ad
            Hayvanlar = await ListeSatirlari(sorgu).OrderBy(h => h.Ad).ToListAsync(),
            BarinakSecilebilir = KisitliBarinakId is null,
            Barinaklar = await Secenekler.BarinaklarAsync(db, filtre.BarinakId, KisitliBarinakId),
            Turler = await Secenekler.TurlerAsync(db, filtre.TurId)
        };
        return View(model);
    }

    // ===================== DETAY =====================
    public async Task<IActionResult> Details(int id)
    {
        var model = await DetayGetirAsync(id);
        return model == null ? NotFound() : View(model);
    }

    // ===================== EKLE =====================
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new HayvanFormViewModel
        {
            Durum = HayvanDurumlari.Sahiplendirilebilir,
            BarinakId = KisitliBarinakId
        };
        await DropdownlariDoldurAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(HayvanFormViewModel model)
    {
        PersonelBarinaginiZorla(model); // personel başka barınağa hayvan ekleyemez

        await KontrolEtAsync(model);
        if (!ModelState.IsValid)
            return await FormuTekrarGosterAsync(model);

        var hayvan = new Hayvan();
        FormuEntityeAktar(model, hayvan);

        // [DB] INSERT INTO hayvan (barinak_id, cins_id, ad, cinsiyet, dogum_tarihi, durum) VALUES (...)
        //      Trigger trg_hayvan_durum_log ilk durumu hayvan_durum_log tablosuna yazar.
        db.Hayvans.Add(hayvan);
        if (!await KaydetAsync())
            return await FormuTekrarGosterAsync(model);

        TempData["Basari"] = $"\"{hayvan.Ad}\" eklendi. Şimdi fotoğraf ekleyebilirsiniz.";
        return RedirectToAction(nameof(Details), new { id = hayvan.HayvanId }); // hayvan_id INSERT sonrası dolar
    }

    // ===================== GÜNCELLE =====================
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        // [DB] SELECT * FROM hayvan WHERE hayvan_id = @id [AND barinak_id = @personelinBarinagi]
        var h = await YetkiliHayvanlar().FirstOrDefaultAsync(x => x.HayvanId == id);
        if (h == null)
            return NotFound();

        var model = new HayvanFormViewModel
        {
            HayvanId = h.HayvanId,
            Ad = h.Ad,
            BarinakId = h.BarinakId,
            CinsId = h.CinsId,
            Cinsiyet = h.Cinsiyet.ToString(),
            DogumTarihi = h.DogumTarihi,
            Durum = h.Durum
        };
        await DropdownlariDoldurAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, HayvanFormViewModel model)
    {
        if (id != model.HayvanId)
            return BadRequest();

        // [DB] SELECT * FROM hayvan WHERE hayvan_id = @id (+ barınak kısıtı)
        var hayvan = await YetkiliHayvanlar().FirstOrDefaultAsync(x => x.HayvanId == id);
        if (hayvan == null)
            return NotFound();

        PersonelBarinaginiZorla(model);

        await KontrolEtAsync(model);
        if (!ModelState.IsValid)
            return await FormuTekrarGosterAsync(model);

        // [DB] UPDATE hayvan SET ... WHERE hayvan_id = @id  (SaveChangesAsync ile; sadece değişen kolonlar)
        //      Durum değiştiyse trigger trg_hayvan_durum_log geçmişe kayıt ekler.
        FormuEntityeAktar(model, hayvan);
        if (!await KaydetAsync())
            return await FormuTekrarGosterAsync(model);

        TempData["Basari"] = $"\"{hayvan.Ad}\" güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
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
        // [DB] SELECT h.*, f.* FROM hayvan h LEFT JOIN hayvan_foto f ... WHERE h.hayvan_id = @id
        //      (fotoğraf dosyalarını diskten de silmek için fotoğraflar birlikte okunur)
        var hayvan = await YetkiliHayvanlar()
            .Include(h => h.HayvanFotos)
            .FirstOrDefaultAsync(x => x.HayvanId == id);
        if (hayvan == null)
            return NotFound();

        // [DB] SELECT EXISTS (SELECT 1 FROM basvuru WHERE hayvan_id = @id)
        if (await db.Basvurus.AnyAsync(b => b.HayvanId == id))
        {
            TempData["Hata"] = SilinemezMesaji(hayvan.Ad);
            return RedirectToAction(nameof(Delete), new { id });
        }

        var silinecekDosyalar = hayvan.HayvanFotos.Select(f => f.Url).ToList();

        // [DB] DELETE FROM hayvan WHERE hayvan_id = @id
        //      Fotoğraf, sağlık kaydı ve durum geçmişi DB'de ON DELETE CASCADE ile kendiliğinden silinir.
        db.Hayvans.Remove(hayvan);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.IliskiliKayitVar())
        {
            TempData["Hata"] = SilinemezMesaji(hayvan.Ad);
            return RedirectToAction(nameof(Delete), new { id });
        }
        catch (DbUpdateException ex) when (ex.TriggerMesaji() is string mesaj)
        {
            TempData["Hata"] = mesaj;
            return RedirectToAction(nameof(Delete), new { id });
        }

        foreach (var url in silinecekDosyalar)
            YuklenenDosyayiSil(url);

        TempData["Basari"] = $"\"{hayvan.Ad}\" silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ===================== TRANSFER (stored procedure: sp_hayvan_transfer) =====================
    /// <summary>Hayvanı başka barınağa taşıma sayfası. Personel kendi barınağındaki hayvanı gönderebilir.</summary>
    [HttpGet]
    public async Task<IActionResult> Transfer(int id)
    {
        var detay = await DetayGetirAsync(id);
        if (detay == null)
            return NotFound();

        await TransferSecenekleriAsync(detay.BarinakId);
        return View(new HayvanTransferViewModel { Detay = detay });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Transfer(int id, HayvanTransferViewModel model)
    {
        var detay = await DetayGetirAsync(id);
        if (detay == null)
            return NotFound();
        model.Detay = detay;

        if (!ModelState.IsValid)
        {
            await TransferSecenekleriAsync(detay.BarinakId);
            return View(model);
        }

        // [DB] CALL sp_hayvan_transfer(@hayvanId, @yeniBarinakId)
        //      Kurallar (sahiplendirilmiş mi, bekleyen başvuru, kapasite) procedure'ün içinde kontrol edilir.
        try
        {
            await db.HayvanTransferAsync(id, model.YeniBarinakId!.Value);
        }
        catch (PostgresException ex) when (ex.ProsedurMesaji() is string mesaj)
        {
            ModelState.AddModelError(string.Empty, mesaj); // procedure'ün Türkçe hata mesajı
            await TransferSecenekleriAsync(detay.BarinakId);
            return View(model);
        }

        TempData["Basari"] = $"\"{detay.Hayvan.Ad}\" yeni barınağına transfer edildi.";
        // Personel artık bu hayvanı göremez (başka barınakta) → listeye döner.
        return KisitliBarinakId is null
            ? RedirectToAction(nameof(Details), new { id })
            : RedirectToAction(nameof(Index));
    }

    /// <summary>Hedef barınak listesi: mevcut barınak hariç, boş yer bilgisiyle.</summary>
    private async Task TransferSecenekleriAsync(int mevcutBarinakId)
    {
        // [DB] SELECT * FROM fn_barinak_doluluk()  (veritabanı function'ı)
        var doluluk = await db.BarinakDolulukAsync();

        // Dolu barınak da listede kalır; seçilirse kapasite hatasını procedure verir.
        ViewBag.Barinaklar = doluluk
            .Where(b => b.BarinakId != mevcutBarinakId)
            .OrderBy(b => b.BarinakAd)
            .Select(b => new SelectListItem(
                b.BosYer == 0
                    ? $"{b.BarinakAd} — DOLU ({b.Barinakta}/{b.Kapasite})"
                    : $"{b.BarinakAd} — {b.BosYer} boş yer ({b.Barinakta}/{b.Kapasite})",
                b.BarinakId.ToString()))
            .ToList();
    }

    // ===================== FOTOĞRAF =====================
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaksFotoBoyutu + 1024 * 1024)]
    public async Task<IActionResult> FotoEkle(int id, IFormFile? dosya, string? url)
    {
        // [DB] SELECT EXISTS (SELECT 1 FROM hayvan WHERE hayvan_id = @id (+ barınak kısıtı))
        if (!await YetkiliHayvanlar().AnyAsync(x => x.HayvanId == id))
            return NotFound();

        string kaydedilecekUrl;
        if (dosya is { Length: > 0 })
        {
            var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
            if (!IzinliUzantilar.Contains(uzanti))
                return FotoHatasi(id, "Sadece JPG, PNG, WEBP veya GIF yüklenebilir.");
            if (dosya.Length > MaksFotoBoyutu)
                return FotoHatasi(id, "Fotoğraf en fazla 5 MB olabilir.");

            // Dosya diske kaydedilir (wwwroot/uploads/hayvanlar), veritabanına sadece adresi yazılır.
            // Dosya adı kullanıcıdan alınmaz (güvenlik): hayvanId_rastgele.uzanti
            var klasor = Path.Combine(env.WebRootPath, "uploads", "hayvanlar");
            Directory.CreateDirectory(klasor);
            var dosyaAdi = $"{id}_{Guid.NewGuid():N}{uzanti}";
            await using (var akis = System.IO.File.Create(Path.Combine(klasor, dosyaAdi)))
                await dosya.CopyToAsync(akis);
            kaydedilecekUrl = YuklemeYolu + dosyaAdi;
        }
        else if (!string.IsNullOrWhiteSpace(url))
        {
            kaydedilecekUrl = url.Trim();
            if (!GecerliFotoAdresi(kaydedilecekUrl))
                return FotoHatasi(id, "Geçerli bir adres girin (http(s)://... veya /uploads/... ; en fazla 500 karakter).");
        }
        else
        {
            return FotoHatasi(id, "Bir dosya seçin veya fotoğraf adresi girin.");
        }

        // [DB] SELECT EXISTS (SELECT 1 FROM hayvan_foto WHERE hayvan_id = @id AND url = @url)
        if (await db.HayvanFotos.AnyAsync(f => f.HayvanId == id && f.Url == kaydedilecekUrl))
            return FotoHatasi(id, "Bu fotoğraf zaten ekli.");

        // [DB] INSERT INTO hayvan_foto (hayvan_id, url) VALUES (@id, @url)
        db.HayvanFotos.Add(new HayvanFoto { HayvanId = id, Url = kaydedilecekUrl });
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.BenzersizlikIhlali("uq_hayvan_foto"))
        {
            return FotoHatasi(id, "Bu fotoğraf zaten ekli.");
        }

        TempData["Basari"] = "Fotoğraf eklendi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> FotoSil(int id, int fotoId)
    {
        // [DB] SELECT * FROM hayvan_foto WHERE foto_id = @fotoId AND hayvan_id = @id
        var foto = await db.HayvanFotos.FirstOrDefaultAsync(f => f.FotoId == fotoId && f.HayvanId == id);
        if (foto == null || !await YetkiliHayvanlar().AnyAsync(h => h.HayvanId == id))
            return NotFound();

        // [DB] DELETE FROM hayvan_foto WHERE foto_id = @fotoId
        db.HayvanFotos.Remove(foto);
        await db.SaveChangesAsync();
        YuklenenDosyayiSil(foto.Url);

        TempData["Basari"] = "Fotoğraf silindi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // ===================== yardımcılar =====================

    /// <summary>Personelin barınağı (admin için null = kısıt yok).</summary>
    private int? KisitliBarinakId => User.KisitliBarinakId();

    /// <summary>Kullanıcının görebileceği/yönetebileceği hayvanlar (personel → WHERE barinak_id = kendi barınağı).</summary>
    private IQueryable<Hayvan> YetkiliHayvanlar() => db.Hayvans.BarinagaGore(KisitliBarinakId);

    /// <summary>Liste satırı: hayvan + barınak/cins/tür adları + ilk fotoğraf (tek SELECT'e çevrilir).</summary>
    private static IQueryable<HayvanListeSatiri> ListeSatirlari(IQueryable<Hayvan> sorgu) =>
        sorgu.Select(h => new HayvanListeSatiri
        {
            HayvanId = h.HayvanId,
            Ad = h.Ad,
            BarinakAd = h.Barinak.Ad,
            TurAd = h.Cins.Tur.Ad,
            CinsAd = h.Cins.Ad,
            Cinsiyet = h.Cinsiyet,
            DogumTarihi = h.DogumTarihi,
            Durum = h.Durum,
            FotoUrl = h.HayvanFotos.OrderBy(f => f.FotoId).Select(f => f.Url).FirstOrDefault()
        });

    /// <summary>Detay / silme / transfer sayfalarının ortak bilgileri. Hayvan yoksa veya yetki yoksa null.</summary>
    private async Task<HayvanDetayViewModel?> DetayGetirAsync(int id)
    {
        var sorgu = YetkiliHayvanlar().Where(h => h.HayvanId == id);

        // [DB] SELECT ... FROM hayvan JOIN barinak JOIN cins JOIN tur WHERE hayvan_id = @id LIMIT 1
        var satir = await ListeSatirlari(sorgu).FirstOrDefaultAsync();
        if (satir == null)
            return null;

        // [DB] Aşağıdaki her satır ayrı bir SELECT ... WHERE hayvan_id = @id sorgusudur.
        var barinakId = await sorgu.Select(h => h.BarinakId).FirstAsync();
        var fotolar = await db.HayvanFotos.Where(f => f.HayvanId == id).OrderBy(f => f.FotoId)
            .Select(f => new { f.FotoId, f.Url }).ToListAsync();
        var saglik = await db.SaglikKaydis.Where(s => s.HayvanId == id)
            .OrderByDescending(s => s.Tarih).ThenByDescending(s => s.KayitId)
            .Select(s => new { s.KayitId, s.Tarih, s.Tip, s.Aciklama }).ToListAsync();
        var basvuruDurumlari = await db.Basvurus.Where(b => b.HayvanId == id)
            .Select(b => b.Durum).ToListAsync();
        var gecmis = await db.HayvanDurumLogs.Where(l => l.HayvanId == id) // trigger'ın doldurduğu tablo
            .OrderByDescending(l => l.DegisimZamani)
            .Select(l => new { l.DegisimZamani, l.EskiDurum, l.YeniDurum }).ToListAsync();

        return new HayvanDetayViewModel
        {
            Hayvan = satir,
            BarinakId = barinakId,
            Fotolar = fotolar.Select(f => (f.FotoId, f.Url)).ToList(),
            SaglikKaydiSayisi = saglik.Count,
            SonSaglikKayitlari = saglik.Take(5).Select(s => (s.KayitId, s.Tarih, s.Tip, s.Aciklama)).ToList(),
            BasvuruSayisi = basvuruDurumlari.Count,
            BekleyenBasvuruSayisi = basvuruDurumlari.Count(d => d == BasvuruDurumlari.Beklemede),
            DurumGecmisi = gecmis.Select(g => (g.DegisimZamani, g.EskiDurum, g.YeniDurum)).ToList()
        };
    }

    /// <summary>Personel için barınak her zaman kendi barınağıdır (formdan gelen değer yok sayılır).</summary>
    private void PersonelBarinaginiZorla(HayvanFormViewModel model)
    {
        if (KisitliBarinakId is not int kendiBarinagi)
            return;
        model.BarinakId = kendiBarinagi;
        ModelState.Remove(nameof(model.BarinakId)); // form tekrar gösterilirse gönderilen değer değil bu görünsün
    }

    private static void FormuEntityeAktar(HayvanFormViewModel model, Hayvan hayvan)
    {
        hayvan.Ad = model.Ad.Trim();
        hayvan.BarinakId = model.BarinakId!.Value;
        hayvan.CinsId = model.CinsId!.Value;
        hayvan.Cinsiyet = model.Cinsiyet![0];
        hayvan.DogumTarihi = model.DogumTarihi;
        hayvan.Durum = model.Durum;
    }

    private async Task KontrolEtAsync(HayvanFormViewModel model)
    {
        // [DB] SELECT EXISTS (... FROM barinak WHERE barinak_id = @id) ve aynısı cins için
        if (model.BarinakId.HasValue && !await db.Barinaks.AnyAsync(b => b.BarinakId == model.BarinakId))
            ModelState.AddModelError(nameof(model.BarinakId), "Seçilen barınak bulunamadı.");
        if (model.CinsId.HasValue && !await db.Cins.AnyAsync(c => c.CinsId == model.CinsId))
            ModelState.AddModelError(nameof(model.CinsId), "Seçilen cins bulunamadı.");

        if (!string.IsNullOrEmpty(model.Durum) && !HayvanDurumlari.Hepsi.Contains(model.Durum))
            ModelState.AddModelError(nameof(model.Durum), "Geçersiz durum.");
        if (model.DogumTarihi.HasValue && model.DogumTarihi.Value > DateOnly.FromDateTime(DateTime.Today))
            ModelState.AddModelError(nameof(model.DogumTarihi), "Doğum tarihi gelecekte olamaz.");
    }

    /// <summary>[DB] SaveChangesAsync + bilinen kısıt hatalarını forma yazar.</summary>
    private async Task<bool> KaydetAsync()
    {
        try
        {
            await db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException ex) when (ex.IliskiliKayitVar())
        {
            ModelState.AddModelError(string.Empty, "Seçilen barınak veya cins artık mevcut değil.");
        }
        catch (DbUpdateException ex) when (ex.KontrolIhlali())
        {
            ModelState.AddModelError(string.Empty, "Girilen değerlerden biri veritabanı kurallarına uymuyor (cinsiyet / durum).");
        }
        catch (DbUpdateException ex) when (ex.TriggerMesaji() is string mesaj)
        {
            ModelState.AddModelError(string.Empty, mesaj);
        }
        return false;
    }

    private async Task<IActionResult> FormuTekrarGosterAsync(HayvanFormViewModel model)
    {
        await DropdownlariDoldurAsync(model);
        return View(model);
    }

    private async Task DropdownlariDoldurAsync(HayvanFormViewModel model)
    {
        ViewBag.Barinaklar = await Secenekler.BarinaklarAsync(db, model.BarinakId, KisitliBarinakId);
        ViewBag.Cinsler = await Secenekler.CinslerAsync(db, model.CinsId); // türe göre gruplu
        ViewBag.Durumlar = HayvanDurumlari.Hepsi.Select(d => new SelectListItem(d, d, d == model.Durum)).ToList();
        ViewBag.BarinakSecilebilir = KisitliBarinakId is null;
    }

    /// <summary>"/..." (site içi) veya http(s)://... adresi, en fazla 500 karakter (hayvan_foto.url varchar(500)).</summary>
    private static bool GecerliFotoAdresi(string adres)
    {
        if (adres.Length > 500)
            return false;
        if (adres.StartsWith('/') && !adres.StartsWith("//"))
            return true;
        return Uri.TryCreate(adres, UriKind.Absolute, out var u)
            && (u.Scheme == Uri.UriSchemeHttp || u.Scheme == Uri.UriSchemeHttps);
    }

    private IActionResult FotoHatasi(int id, string mesaj)
    {
        TempData["Hata"] = mesaj;
        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>Sadece bizim yüklediğimiz (/uploads/hayvanlar/...) dosyayı diskten siler.</summary>
    private void YuklenenDosyayiSil(string url)
    {
        if (!url.StartsWith(YuklemeYolu))
            return;
        var yol = Path.Combine(env.WebRootPath, "uploads", "hayvanlar", Path.GetFileName(url));
        if (System.IO.File.Exists(yol))
            System.IO.File.Delete(yol);
    }

    private static string SilinemezMesaji(string ad) =>
        $"\"{ad}\" için sahiplenme başvurusu kaydı olduğu için silinemez.";
}
