using System;
using System.Collections.Generic;

namespace BarinakApp.Models;

public partial class Hayvan
{
    public int HayvanId { get; set; }

    public int BarinakId { get; set; }

    public int CinsId { get; set; }

    public string Ad { get; set; } = null!;

    public char Cinsiyet { get; set; }

    public DateOnly? DogumTarihi { get; set; }

    public string Durum { get; set; } = null!;

    public virtual Barinak Barinak { get; set; } = null!;

    public virtual ICollection<Basvuru> Basvurus { get; set; } = new List<Basvuru>();

    public virtual Cins Cins { get; set; } = null!;

    public virtual ICollection<HayvanDurumLog> HayvanDurumLogs { get; set; } = new List<HayvanDurumLog>();

    public virtual ICollection<HayvanFoto> HayvanFotos { get; set; } = new List<HayvanFoto>();

    public virtual ICollection<SaglikKaydi> SaglikKaydis { get; set; } = new List<SaglikKaydi>();
}
