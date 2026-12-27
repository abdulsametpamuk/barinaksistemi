using System;
using System.Collections.Generic;

namespace BarinakApp.Models;

public partial class Rol
{
    public int RolId { get; set; }

    public string Ad { get; set; } = null!;

    public virtual ICollection<Kullanici> Kullanicis { get; set; } = new List<Kullanici>();
}
