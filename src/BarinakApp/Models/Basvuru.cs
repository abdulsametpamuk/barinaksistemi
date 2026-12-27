using System;
using System.Collections.Generic;

namespace BarinakApp.Models;

public partial class Basvuru
{
    public int BasvuruId { get; set; }

    public int HayvanId { get; set; }

    public int KullaniciId { get; set; }

    public int? DegerlendirenId { get; set; }

    public DateTime Tarih { get; set; }

    public string Durum { get; set; } = null!;

    public virtual Personel? Degerlendiren { get; set; }

    public virtual Hayvan Hayvan { get; set; } = null!;

    public virtual Kullanici Kullanici { get; set; } = null!;
}
