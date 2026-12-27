using System.ComponentModel.DataAnnotations;

namespace BarinakApp.ViewModels;

/// <summary>Admin: kullanıcı ekleme/düzenleme formu (kullanici + personel tabloları).</summary>
public class KullaniciFormViewModel
{
    public int KullaniciId { get; set; }

    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(50, ErrorMessage = "Ad en fazla 50 karakter olabilir.")]
    [Display(Name = "Ad")]
    public string Ad { get; set; } = "";

    [Required(ErrorMessage = "Soyad zorunludur.")]
    [StringLength(50, ErrorMessage = "Soyad en fazla 50 karakter olabilir.")]
    [Display(Name = "Soyad")]
    public string Soyad { get; set; } = "";

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [StringLength(255, ErrorMessage = "E-posta en fazla 255 karakter olabilir.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = "";

    [Phone(ErrorMessage = "Geçerli bir telefon numarası girin.")]
    [StringLength(20, ErrorMessage = "Telefon en fazla 20 karakter olabilir.")]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    [Required(ErrorMessage = "Rol seçiniz.")]
    [Display(Name = "Rol")]
    public int? RolId { get; set; }

    /// <summary>Sadece eklemede (düzenlemede şifre ayrı sayfadan sıfırlanır).</summary>
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Şifre en az 6 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string? Sifre { get; set; }

    // ---- personel tablosu (rol personel ise zorunlu, admin için isteğe bağlı) ----

    [Display(Name = "Barınak")]
    public int? BarinakId { get; set; }

    [StringLength(50, ErrorMessage = "Görev en fazla 50 karakter olabilir.")]
    [Display(Name = "Görev")]
    public string? Gorev { get; set; }
}

public class SifreSifirlaViewModel
{
    public int KullaniciId { get; set; }
    public string AdSoyad { get; set; } = "";
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Yeni şifre zorunludur.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Şifre en az 6 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Yeni şifre")]
    public string YeniSifre { get; set; } = "";

    [Required(ErrorMessage = "Şifre tekrarı zorunludur.")]
    [Compare(nameof(YeniSifre), ErrorMessage = "Şifreler eşleşmiyor.")]
    [DataType(DataType.Password)]
    [Display(Name = "Yeni şifre (tekrar)")]
    public string YeniSifreTekrar { get; set; } = "";
}

public class KullaniciListeSatiri
{
    public int KullaniciId { get; set; }
    public string Ad { get; set; } = "";
    public string Soyad { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Telefon { get; set; }
    public string Rol { get; set; } = "";
    public string? BarinakAd { get; set; }
    public string? Gorev { get; set; }
    public int BasvuruSayisi { get; set; }
    public int DegerlendirmeSayisi { get; set; }

    public string AdSoyad => $"{Ad} {Soyad}";
}

public class KullaniciListeViewModel
{
    public string? Rol { get; set; }
    public string? Ara { get; set; }
    public List<KullaniciListeSatiri> Kullanicilar { get; set; } = new();
}

public class KullaniciSilViewModel
{
    public KullaniciListeSatiri Kullanici { get; set; } = new();
    /// <summary>Silinemiyorsa nedeni.</summary>
    public string? Engel { get; set; }
}
