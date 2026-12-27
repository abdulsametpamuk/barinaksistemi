using System.ComponentModel.DataAnnotations;

namespace BarinakApp.ViewModels;

// ---------- TÜR ----------

public class TurFormViewModel
{
    public int TurId { get; set; }

    [Required(ErrorMessage = "Tür adı zorunludur.")]
    [StringLength(30, ErrorMessage = "Tür adı en fazla 30 karakter olabilir.")]
    [Display(Name = "Tür Adı")]
    public string Ad { get; set; } = "";
}

public class TurListeSatiri
{
    public int TurId { get; set; }
    public string Ad { get; set; } = "";
    public int CinsSayisi { get; set; }
    public int HayvanSayisi { get; set; }
}

public class TurDetayViewModel
{
    public TurListeSatiri Tur { get; set; } = new();
    public List<CinsListeSatiri> Cinsler { get; set; } = new();

    /// <summary>ON DELETE RESTRICT: bağlı cins varsa tür silinemez.</summary>
    public bool Silinebilir => Tur.CinsSayisi == 0;
}

// ---------- CİNS ----------

public class CinsFormViewModel
{
    public int CinsId { get; set; }

    [Required(ErrorMessage = "Tür seçiniz.")]
    [Display(Name = "Tür")]
    public int? TurId { get; set; }

    [Required(ErrorMessage = "Cins adı zorunludur.")]
    [StringLength(50, ErrorMessage = "Cins adı en fazla 50 karakter olabilir.")]
    [Display(Name = "Cins Adı")]
    public string Ad { get; set; } = "";
}

public class CinsListeSatiri
{
    public int CinsId { get; set; }
    public int TurId { get; set; }
    public string TurAd { get; set; } = "";
    public string Ad { get; set; } = "";
    public int HayvanSayisi { get; set; }

    /// <summary>ON DELETE RESTRICT: bu cinsten hayvan varsa silinemez.</summary>
    public bool Silinebilir => HayvanSayisi == 0;
}
