using Microsoft.AspNetCore.Mvc.Rendering;

namespace BarinakApp.ViewModels;

/// <summary>Vitrin filtreleri (GET: ?TurId=1&CinsId=3&BarinakId=2&Cinsiyet=D).</summary>
public class VitrinFiltre
{
    public int? TurId { get; set; }
    public int? CinsId { get; set; }
    public int? BarinakId { get; set; }
    public string? Cinsiyet { get; set; }
    /// <summary>Yaş grubu: yavru (0–1), genc (1–3), yetiskin (3+).</summary>
    public string? Yas { get; set; }
}

/// <summary>Yaş filtresi seçenekleri (değer → görünen ad).</summary>
public static class YasGruplari
{
    public const string Yavru = "yavru";
    public const string Genc = "genc";
    public const string Yetiskin = "yetiskin";

    public static readonly (string Deger, string Ad)[] Hepsi =
    {
        (Yavru, "Yavru (0–1 yaş)"),
        (Genc, "Genç (1–3 yaş)"),
        (Yetiskin, "Yetişkin (3+ yaş)")
    };
}

public class VitrinKart
{
    public int HayvanId { get; set; }
    public string Ad { get; set; } = "";
    public string TurAd { get; set; } = "";
    public string CinsAd { get; set; } = "";
    public char Cinsiyet { get; set; }
    public DateOnly? DogumTarihi { get; set; }
    public string BarinakAd { get; set; } = "";
    public string Durum { get; set; } = "";
    public string? FotoUrl { get; set; }
    /// <summary>En az bir "Aşı" sağlık kaydı var mı (kartta "Aşılı" rozeti).</summary>
    public bool Asili { get; set; }
}

/// <summary>Filtre çubuğu (_FiltreCubugu): seçili değerler + dropdown listeleri.</summary>
public class VitrinFiltreFormu
{
    public VitrinFiltre Filtre { get; set; } = new();
    public List<SelectListItem> Turler { get; set; } = new();
    public List<SelectListItem> Cinsler { get; set; } = new();
    public List<SelectListItem> Barinaklar { get; set; } = new();
    /// <summary>Vitrin sayfasında "Sıfırla" bağlantısı gösterilir.</summary>
    public bool SifirlaGoster { get; set; }
}

public class VitrinListeViewModel
{
    public VitrinFiltreFormu Form { get; set; } = new();
    public VitrinFiltre Filtre => Form.Filtre;
    public List<VitrinKart> Hayvanlar { get; set; } = new();
}

/// <summary>Ana sayfa: filtre çubuğu + öne çıkan hayvanlar.</summary>
public class AnaSayfaViewModel
{
    public VitrinFiltreFormu Form { get; set; } = new();
    public List<VitrinKart> Hayvanlar { get; set; } = new();
    /// <summary>Başvurulabilir toplam hayvan sayısı.</summary>
    public int ToplamHayvan { get; set; }
}

public class VitrinDetayViewModel
{
    public VitrinKart Hayvan { get; set; } = new();
    public string BarinakAdres { get; set; } = "";
    public List<string> Fotolar { get; set; } = new();

    /// <summary>Sağlık özeti: tip → kayıt sayısı (örn. Aşı: 2).</summary>
    public List<(string Tip, int Sayi)> SaglikOzeti { get; set; } = new();
    public DateOnly? SonAsiTarihi { get; set; }
    public DateOnly? SonMuayeneTarihi { get; set; }

    public bool Basvurulabilir { get; set; }
    /// <summary>Giriş yapmış sahiplenicinin bu hayvan için beklemede başvurusu var mı.</summary>
    public bool BekleyenBasvurusuVar { get; set; }
}
