namespace BarinakApp.Helpers;

/// <summary>Arayüzde ortak gösterim biçimleri.</summary>
public static class Gosterim
{
    /// <summary>Fotoğrafı olmayan hayvanlar için yer tutucu görsel.</summary>
    public const string VarsayilanFoto = "/img/hayvan-yok.svg";

    /// <summary>hayvan.cinsiyet: 'E' / 'D'</summary>
    public static string Cinsiyet(char c) => c switch
    {
        'E' => "Erkek",
        'D' => "Dişi",
        _ => c.ToString()
    };

    /// <summary>Doğum tarihinden okunur yaş: "3 yaş", "5 aylık", "2 haftalık". Tarih yoksa "Bilinmiyor".</summary>
    public static string Yas(DateOnly? dogumTarihi)
    {
        if (dogumTarihi is not DateOnly d)
            return "Bilinmiyor";

        var bugun = DateOnly.FromDateTime(DateTime.Today);
        if (d > bugun)
            return "Bilinmiyor";

        var ay = (bugun.Year - d.Year) * 12 + bugun.Month - d.Month - (bugun.Day < d.Day ? 1 : 0);
        if (ay >= 12)
            return $"{ay / 12} yaş";
        if (ay >= 1)
            return $"{ay} aylık";

        var gun = bugun.DayNumber - d.DayNumber;
        return gun >= 7 ? $"{gun / 7} haftalık" : "Yeni doğmuş";
    }
}
