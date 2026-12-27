using System;
using System.Collections.Generic;

namespace BarinakApp.Models;

public partial class HayvanDurumLog
{
    public int LogId { get; set; }

    public int HayvanId { get; set; }

    public string? EskiDurum { get; set; }

    public string YeniDurum { get; set; } = null!;

    public DateTime DegisimZamani { get; set; }

    public virtual Hayvan Hayvan { get; set; } = null!;
}
