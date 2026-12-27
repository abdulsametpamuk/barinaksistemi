namespace BarinakApp.Helpers;

/// <summary>
/// CHECK kısıtlarındaki sabit değerler (database/schema.sql ile birebir aynı).
/// Arayüzde dropdown'lar ve sorgular bu listeleri kullanır; string tekrar yazılmaz.
/// </summary>
public static class HayvanDurumlari
{
    public const string Sahiplendirilebilir = "Sahiplendirilebilir";
    public const string Tedavide = "Tedavide";
    public const string Basvuruda = "Başvuruda";
    public const string Sahiplendirildi = "Sahiplendirildi";

    public static readonly string[] Hepsi = { Sahiplendirilebilir, Tedavide, Basvuruda, Sahiplendirildi };

    /// <summary>Vitrinde listelenen ve sahiplenme başvurusu yapılabilen durumlar.</summary>
    public static readonly string[] Basvurulabilir = { Sahiplendirilebilir, Basvuruda };

    /// <summary>Durum rozetinin Bootstrap rengi.</summary>
    public static string Renk(string durum) => durum switch
    {
        Sahiplendirilebilir => "text-bg-success",
        Tedavide => "text-bg-warning",
        Basvuruda => "text-bg-info",
        Sahiplendirildi => "text-bg-secondary",
        _ => "text-bg-light"
    };
}

public static class BasvuruDurumlari
{
    public const string Beklemede = "Beklemede";
    public const string Onaylandi = "Onaylandı";
    public const string Reddedildi = "Reddedildi";

    public static readonly string[] Hepsi = { Beklemede, Onaylandi, Reddedildi };

    public static string Renk(string durum) => durum switch
    {
        Beklemede => "text-bg-warning",
        Onaylandi => "text-bg-success",
        Reddedildi => "text-bg-danger",
        _ => "text-bg-light"
    };
}

public static class SaglikKaydiTipleri
{
    public const string Asi = "Aşı";
    public const string Muayene = "Muayene";
    public static readonly string[] Hepsi = { Asi, Muayene, "Tedavi", "Ameliyat" };
}
