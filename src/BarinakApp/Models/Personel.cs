using System;
using System.Collections.Generic;

namespace BarinakApp.Models;

public partial class Personel
{
    public int KullaniciId { get; set; }

    public int BarinakId { get; set; }

    public string Gorev { get; set; } = null!;

    public virtual Barinak Barinak { get; set; } = null!;

    public virtual ICollection<Basvuru> Basvurus { get; set; } = new List<Basvuru>();

    public virtual Kullanici Kullanici { get; set; } = null!;
}
