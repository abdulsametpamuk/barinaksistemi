using System;
using System.Collections.Generic;

namespace BarinakApp.Models;

public partial class Cins
{
    public int CinsId { get; set; }

    public int TurId { get; set; }

    public string Ad { get; set; } = null!;

    public virtual ICollection<Hayvan> Hayvans { get; set; } = new List<Hayvan>();

    public virtual Tur Tur { get; set; } = null!;
}
