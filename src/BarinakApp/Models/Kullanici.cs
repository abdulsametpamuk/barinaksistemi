using System;
using System.Collections.Generic;

namespace BarinakApp.Models;

public partial class Kullanici
{
    public int KullaniciId { get; set; }

    public int RolId { get; set; }

    public string Email { get; set; } = null!;

    public string SifreHash { get; set; } = null!;

    public string Ad { get; set; } = null!;

    public string Soyad { get; set; } = null!;

    public string? Telefon { get; set; }

    public virtual ICollection<Basvuru> Basvurus { get; set; } = new List<Basvuru>();

    public virtual Personel? Personel { get; set; }

    public virtual Rol Rol { get; set; } = null!;
}
