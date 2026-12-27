using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BarinakApp.ViewModels;

/// <summary>Hayvan listesi filtreleri (GET: ?BarinakId=1&TurId=2&Durum=...&Ara=...).</summary>
public class HayvanFiltre
{
    public int? BarinakId { get; set; }
    public int? TurId { get; set; }
    public string? Durum { get; set; }
    public string? Ara { get; set; }
}

public class HayvanListeSatiri
{
    public int HayvanId { get; set; }
    public string Ad { get; set; } = "";
    public string BarinakAd { get; set; } = "";
    public string TurAd { get; set; } = "";
    public string CinsAd { get; set; } = "";
    public char Cinsiyet { get; set; }
    public DateOnly? DogumTarihi { get; set; }
    public string Durum { get; set; } = "";
    public string? FotoUrl { get; set; }
}

public class HayvanListeViewModel
{
    public HayvanFiltre Filtre { get; set; } = new();
    public List<HayvanListeSatiri> Hayvanlar { get; set; } = new();
    public List<SelectListItem> Barinaklar { get; set; } = new();
    public List<SelectListItem> Turler { get; set; } = new();
    /// <summary>Personel sadece kendi barınağını görür; barınak filtresi gizlenir.</summary>
    public bool BarinakSecilebilir { get; set; }
}

/// <summary>Hayvan ekleme/düzenleme formu (hayvan tablosu kolonları).</summary>
public class HayvanFormViewModel
{
    public int HayvanId { get; set; }

    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(50, ErrorMessage = "Ad en fazla 50 karakter olabilir.")]
    [Display(Name = "Ad")]
    public string Ad { get; set; } = "";

    [Required(ErrorMessage = "Barınak seçiniz.")]
    [Display(Name = "Barınak")]
    public int? BarinakId { get; set; }

    [Required(ErrorMessage = "Tür / cins seçiniz.")]
    [Display(Name = "Tür / Cins")]
    public int? CinsId { get; set; }

    [Required(ErrorMessage = "Cinsiyet seçiniz.")]
    [RegularExpression("^[ED]$", ErrorMessage = "Cinsiyet Erkek (E) veya Dişi (D) olmalıdır.")]
    [Display(Name = "Cinsiyet")]
    public string? Cinsiyet { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi (biliniyorsa)")]
    public DateOnly? DogumTarihi { get; set; }

    [Required(ErrorMessage = "Durum seçiniz.")]
    [Display(Name = "Durum")]
    public string Durum { get; set; } = "";
}

public class HayvanDetayViewModel
{
    public HayvanListeSatiri Hayvan { get; set; } = new();
    public int BarinakId { get; set; }
    public List<(int FotoId, string Url)> Fotolar { get; set; } = new();
    public List<(int KayitId, DateOnly Tarih, string Tip, string? Aciklama)> SonSaglikKayitlari { get; set; } = new();
    public int SaglikKaydiSayisi { get; set; }
    public int BasvuruSayisi { get; set; }
    public int BekleyenBasvuruSayisi { get; set; }
    public List<(DateTime Zaman, string? Eski, string Yeni)> DurumGecmisi { get; set; } = new();

    /// <summary>ON DELETE RESTRICT: başvurusu olan hayvan silinemez (fotoğraf/sağlık/log CASCADE ile silinir).</summary>
    public bool Silinebilir => BasvuruSayisi == 0;
}

/// <summary>Barınaklar arası transfer (sp_hayvan_transfer).</summary>
public class HayvanTransferViewModel
{
    [Microsoft.AspNetCore.Mvc.ModelBinding.Validation.ValidateNever]
    public HayvanDetayViewModel? Detay { get; set; }

    [Required(ErrorMessage = "Hedef barınağı seçin.")]
    [Display(Name = "Hedef barınak")]
    public int? YeniBarinakId { get; set; }
}
