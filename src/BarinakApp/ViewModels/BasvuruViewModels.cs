namespace BarinakApp.ViewModels;

/// <summary>Başvuru oluşturma onay sayfası (sahiplenici).</summary>
public class BasvuruOlusturViewModel
{
    public VitrinKart Hayvan { get; set; } = new();
}

/// <summary>"Başvurularım" satırı.</summary>
public class BasvurumSatiri
{
    public int BasvuruId { get; set; }
    public DateTime Tarih { get; set; }
    public string Durum { get; set; } = "";
    public string? DegerlendirenAdSoyad { get; set; }

    public int HayvanId { get; set; }
    public string HayvanAd { get; set; } = "";
    public string TurAd { get; set; } = "";
    public string CinsAd { get; set; } = "";
    public string BarinakAd { get; set; } = "";
    public string HayvanDurum { get; set; } = "";
    public string? FotoUrl { get; set; }

    public bool IptalEdilebilir => Durum == Helpers.BasvuruDurumlari.Beklemede;
}

/// <summary>Değerlendirme ekranı satırı (admin / personel).</summary>
public class BasvuruDegerlendirmeSatiri
{
    public int BasvuruId { get; set; }
    public DateTime Tarih { get; set; }
    public string Durum { get; set; } = "";
    public string? DegerlendirenAdSoyad { get; set; }

    public int KullaniciId { get; set; }
    public string BasvuranAdSoyad { get; set; } = "";
    public string BasvuranEmail { get; set; } = "";
    public string? BasvuranTelefon { get; set; }

    public int HayvanId { get; set; }
    public string HayvanAd { get; set; } = "";
    public string TurAd { get; set; } = "";
    public string CinsAd { get; set; } = "";
    public string BarinakAd { get; set; } = "";
    public string HayvanDurum { get; set; } = "";
    public string? FotoUrl { get; set; }

    public bool Beklemede => Durum == Helpers.BasvuruDurumlari.Beklemede;
}

public class BasvuruDegerlendirmeListeViewModel
{
    /// <summary>null = tümü</summary>
    public string? Durum { get; set; }
    public List<BasvuruDegerlendirmeSatiri> Basvurular { get; set; } = new();
    public Dictionary<string, int> DurumSayilari { get; set; } = new();
    /// <summary>degerlendiren_id → personel tablosu: personel kaydı olmayan (örn. admin) karar veremez.</summary>
    public bool KararVerebilir { get; set; }
}

public class BasvuruDetayViewModel
{
    public BasvuruDegerlendirmeSatiri Basvuru { get; set; } = new();
    /// <summary>Aynı hayvana yapılmış diğer başvurular.</summary>
    public List<BasvuruDegerlendirmeSatiri> AyniHayvanaDigerleri { get; set; } = new();
    /// <summary>Bu hayvanın zaten onaylanmış başvurusu var mı (uq_basvuru_tek_onay).</summary>
    public bool HayvanZatenOnayli { get; set; }
    public bool KararVerebilir { get; set; }
}
