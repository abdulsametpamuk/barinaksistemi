using System;
using System.Collections.Generic;

namespace BarinakApp.Models;

public partial class Barinak
{
    public int BarinakId { get; set; }

    public string Ad { get; set; } = null!;

    public string Adres { get; set; } = null!;

    public int Kapasite { get; set; }

    public virtual ICollection<Hayvan> Hayvans { get; set; } = new List<Hayvan>();

    public virtual ICollection<Personel> Personels { get; set; } = new List<Personel>();
}
