using System.ComponentModel.DataAnnotations;

namespace BarinakApp.ViewModels;

/// <summary>Barınak ekleme/düzenleme formu (barinak tablosu kolonları).</summary>
public class BarinakFormViewModel
{
    public int BarinakId { get; set; }

    [Required(ErrorMessage = "Barınak adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad en fazla 100 karakter olabilir.")]
    [Display(Name = "Barınak Adı")]
    public string Ad { get; set; } = "";

    [Required(ErrorMessage = "Adres zorunludur.")]
    [StringLength(255, ErrorMessage = "Adres en fazla 255 karakter olabilir.")]
    [Display(Name = "Adres")]
    public string Adres { get; set; } = "";

    [Required(ErrorMessage = "Kapasite zorunludur.")]
    [Range(1, 100000, ErrorMessage = "Kapasite en az 1 olmalıdır.")]
    [Display(Name = "Kapasite")]
    public int? Kapasite { get; set; }
}

/// <summary>Barınak listesi satırı.</summary>
public class BarinakListeSatiri
{
    public int BarinakId { get; set; }
    public string Ad { get; set; } = "";
    public string Adres { get; set; } = "";
    public int Kapasite { get; set; }
    /// <summary>Şu an barınakta kalan hayvan (Sahiplendirildi olmayanlar).</summary>
    public int BarinaktakiHayvan { get; set; }
    public int PersonelSayisi { get; set; }

    public int DolulukYuzdesi => Kapasite > 0 ? (int)Math.Round(100.0 * BarinaktakiHayvan / Kapasite) : 0;
}

/// <summary>Barınak detay / silme onay sayfası.</summary>
public class BarinakDetayViewModel
{
    public BarinakListeSatiri Barinak { get; set; } = new();
    public int ToplamHayvan { get; set; }
    public List<(int HayvanId, string Ad, string Durum)> Hayvanlar { get; set; } = new();
    public List<(string AdSoyad, string Gorev)> Personeller { get; set; } = new();

    /// <summary>ON DELETE RESTRICT: bağlı hayvan veya personel varsa silinemez.</summary>
    public bool Silinebilir => ToplamHayvan == 0 && Barinak.PersonelSayisi == 0;
}
