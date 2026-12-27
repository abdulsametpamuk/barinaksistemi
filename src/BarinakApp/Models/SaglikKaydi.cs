using System;
using System.Collections.Generic;

namespace BarinakApp.Models;

public partial class SaglikKaydi
{
    public int KayitId { get; set; }

    public int HayvanId { get; set; }

    public DateOnly Tarih { get; set; }

    public string Tip { get; set; } = null!;

    public string? Aciklama { get; set; }

    public virtual Hayvan Hayvan { get; set; } = null!;
}
