using System;
using System.Collections.Generic;

namespace BarinakApp.Models;

public partial class Tur
{
    public int TurId { get; set; }

    public string Ad { get; set; } = null!;

    public virtual ICollection<Cins> Cins { get; set; } = new List<Cins>();
}
