using System.ComponentModel.DataAnnotations;

namespace BarinakApp.ViewModels;

/// <summary>Sağlık kaydı ekleme/düzenleme formu (saglik_kaydi tablosu kolonları).</summary>
public class SaglikKaydiFormViewModel
{
    public int KayitId { get; set; }

    public int HayvanId { get; set; }

    /// <summary>Sadece gösterim için (formdan okunmaz).</summary>
    public string HayvanAd { get; set; } = "";

    [Required(ErrorMessage = "Tarih zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Tarih")]
    public DateOnly? Tarih { get; set; }

    [Required(ErrorMessage = "Kayıt tipi seçiniz.")]
    [Display(Name = "Tip")]
    public string Tip { get; set; } = "";

    [StringLength(1000, ErrorMessage = "Açıklama en fazla 1000 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }
}

public class SaglikKaydiSatiri
{
    public int KayitId { get; set; }
    public int HayvanId { get; set; }
    public string HayvanAd { get; set; } = "";
    public string BarinakAd { get; set; } = "";
    public DateOnly Tarih { get; set; }
    public string Tip { get; set; } = "";
    public string? Aciklama { get; set; }
}

public class SaglikKaydiListeViewModel
{
    /// <summary>Doluysa tek hayvanın kayıtları; boşsa tüm (yetkili) hayvanların kayıtları.</summary>
    public int? HayvanId { get; set; }
    public string? HayvanAd { get; set; }
    public string? Tip { get; set; }
    public List<SaglikKaydiSatiri> Kayitlar { get; set; } = new();
}
