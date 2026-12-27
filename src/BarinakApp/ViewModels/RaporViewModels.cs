namespace BarinakApp.ViewModels;

// Raporlar (RaporController). Şimdilik EF Core LINQ sorguları;
// ekibin rapor function'ları eklenince (14. adım) aynı modellerle onlardan doldurulacak.

public class RaporOzetViewModel
{
    public int ToplamHayvan { get; set; }
    public Dictionary<string, int> HayvanDurumSayilari { get; set; } = new();
    public int ToplamBasvuru { get; set; }
    public int BekleyenBasvuru { get; set; }
    public int AsiGecikmisHayvan { get; set; }
    public bool TekBarinak { get; set; }
}

/// <summary>fn_barinak_doluluk() satırı (Prosedurler.BarinakDolulukAsync).</summary>
public class BarinakDolulukSatiri
{
    public int BarinakId { get; set; }
    public string BarinakAd { get; set; } = "";
    public int Kapasite { get; set; }
    public int Barinakta { get; set; }
    public int BosYer { get; set; }
    public int Tedavide { get; set; }
    public int Sahiplendirilen { get; set; }
    public int PersonelSayisi { get; set; }
    public int DolulukYuzdesi { get; set; }
}

public class TurDagilimiSatiri
{
    public string TurAd { get; set; } = "";
    public string CinsAd { get; set; } = "";
    public int Toplam { get; set; }
    public int Sahiplendirilebilir { get; set; }
    public int Sahiplendirilen { get; set; }
}

public class AylikBasvuruSatiri
{
    public int Yil { get; set; }
    public int Ay { get; set; }
    public int Toplam { get; set; }
    public int Onaylanan { get; set; }
    public int Reddedilen { get; set; }
    public int Bekleyen { get; set; }
    public string AyAdi => new DateTime(Yil, Ay, 1).ToString("MMMM yyyy", new System.Globalization.CultureInfo("tr-TR"));
}

public class PopulerHayvanSatiri
{
    public int HayvanId { get; set; }
    public string HayvanAd { get; set; } = "";
    public string BarinakAd { get; set; } = "";
    public string Durum { get; set; } = "";
    public int BasvuruSayisi { get; set; }
    public int BekleyenSayisi { get; set; }
}

public class BasvuruIstatistikViewModel
{
    public Dictionary<string, int> DurumSayilari { get; set; } = new();
    public List<AylikBasvuruSatiri> Aylik { get; set; } = new();
    public List<PopulerHayvanSatiri> EnCokBasvurulan { get; set; } = new();
    /// <summary>Değerlendirilenler içinde onaylanan oranı (%).</summary>
    public int OnayOrani
    {
        get
        {
            DurumSayilari.TryGetValue(Helpers.BasvuruDurumlari.Onaylandi, out var o);
            DurumSayilari.TryGetValue(Helpers.BasvuruDurumlari.Reddedildi, out var r);
            return o + r > 0 ? (int)Math.Round(100.0 * o / (o + r)) : 0;
        }
    }
}

public class AsiTakibiSatiri
{
    public int HayvanId { get; set; }
    public string HayvanAd { get; set; } = "";
    public string TurAd { get; set; } = "";
    public string BarinakAd { get; set; } = "";
    public string Durum { get; set; } = "";
    public DateOnly? SonAsi { get; set; }
    public int? GecenGun { get; set; }
}

public class AsiTakibiViewModel
{
    public int GunSiniri { get; set; }
    public List<AsiTakibiSatiri> Hayvanlar { get; set; } = new();
}

public class DurumGecmisiSatiri
{
    public DateTime Zaman { get; set; }
    public int HayvanId { get; set; }
    public string HayvanAd { get; set; } = "";
    public string BarinakAd { get; set; } = "";
    public string? EskiDurum { get; set; }
    public string YeniDurum { get; set; } = "";
}

public class DurumGecmisiViewModel
{
    public int? HayvanId { get; set; }
    public List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem> Hayvanlar { get; set; } = new();
    public List<DurumGecmisiSatiri> Kayitlar { get; set; } = new();
}
