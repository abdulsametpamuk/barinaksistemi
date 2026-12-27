using System;
using System.Collections.Generic;

namespace BarinakApp.Models;

public partial class HayvanFoto
{
    public int FotoId { get; set; }

    public int HayvanId { get; set; }

    public string Url { get; set; } = null!;

    public virtual Hayvan Hayvan { get; set; } = null!;
}
