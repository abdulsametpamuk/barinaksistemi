using System.Security.Claims;

namespace BarinakApp.Helpers;

/// <summary>
/// Rol adları = veritabanındaki rol.ad değerleri (birebir aynı yazılmalı).
/// Kullanım: [Authorize(Roles = Roller.AdminVeyaPersonel)]
/// </summary>
public static class Roller
{
    public const string Admin = "admin";
    public const string Personel = "personel";
    public const string Sahiplenici = "sahiplenici";

    public const string AdminVeyaPersonel = Admin + "," + Personel;
}

/// <summary>Giriş yapan kullanıcının cookie'deki ek bilgileri (claim'ler).</summary>
public static class KullaniciClaimleri
{
    /// <summary>Personelin bağlı olduğu barınak (sadece personel rolünde bulunur).</summary>
    public const string BarinakId = "barinak_id";

    /// <summary>Giriş yapan kullanıcının kullanici_id değeri (giriş yoksa null).</summary>
    public static int? KullaniciId(this ClaimsPrincipal user)
    {
        var deger = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(deger, out var id) ? id : null;
    }

    /// <summary>
    /// Yönetim ekranlarında barınak kısıtı: admin → null (kısıt yok), personel → kendi barınağı.
    /// Personelin barınak bilgisi yoksa -1 (hiçbir kayda erişemez).
    /// </summary>
    public static int? KisitliBarinakId(this ClaimsPrincipal user) =>
        user.IsInRole(Roller.Admin) ? null : user.PersonelBarinakId() ?? -1;

    /// <summary>Personelin barınak id'si (personel değilse null).</summary>
    public static int? PersonelBarinakId(this ClaimsPrincipal user)
    {
        var deger = user.FindFirstValue(BarinakId);
        return int.TryParse(deger, out var id) ? id : null;
    }
}
