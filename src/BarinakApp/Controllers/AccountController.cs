using System.Security.Claims;
using BarinakApp.Data;
using BarinakApp.Helpers;
using BarinakApp.Models;
using BarinakApp.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BarinakApp.Controllers;

/// <summary>Giriş, kayıt ve çıkış.</summary>
public class AccountController(AppDbContext db) : Controller
{
    // ===================== GİRİŞ =====================
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        return View(new GirisViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(GirisViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        // DB'de e-posta küçük harf zorunlu (chk_email_kucuk). Türkçe kültürde "I"→"ı" olmasın diye Invariant.
        var email = model.Email.Trim().ToLowerInvariant();

        // [DB] SELECT k.*, r.*, p.* FROM kullanici k
        //      JOIN rol r ON ... LEFT JOIN personel p ON ...  WHERE k.email = @email LIMIT 1
        var kullanici = await db.Kullanicis
            .Include(k => k.Rol)
            .Include(k => k.Personel)
            .FirstOrDefaultAsync(k => k.Email == email);

        // Şifre veritabanında BCrypt hash olarak durur; düz şifre ile hash karşılaştırılır.
        if (kullanici == null || !SifreDogruMu(model.Sifre, kullanici.SifreHash))
        {
            // Güvenlik: e-postanın mı şifrenin mi yanlış olduğu söylenmez.
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
            return View(model);
        }

        await OturumAcAsync(kullanici, model.BeniHatirla);
        TempData["Basari"] = $"Hoş geldiniz, {kullanici.Ad}!";

        // Sadece site içi adrese yönlendir (açık yönlendirme açığına karşı).
        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return Redirect(model.ReturnUrl);

        return RedirectToAction("Index", "Home");
    }

    // ===================== KAYIT =====================
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        return View(new KayitViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(KayitViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var email = model.Email.Trim().ToLowerInvariant();

        // [DB] SELECT EXISTS (SELECT 1 FROM kullanici WHERE email = @email)
        if (await db.Kullanicis.AnyAsync(k => k.Email == email))
        {
            ModelState.AddModelError(nameof(model.Email), "Bu e-posta adresiyle zaten bir hesap var.");
            return View(model);
        }

        // Kayıt ekranından gelen herkes "sahiplenici" olur. rol_id sabit yazılmaz, rol adından bulunur.
        // [DB] SELECT * FROM rol WHERE ad = 'sahiplenici' LIMIT 1
        var sahipleniciRol = await db.Rols.FirstOrDefaultAsync(r => r.Ad == Roller.Sahiplenici);
        if (sahipleniciRol == null)
        {
            ModelState.AddModelError(string.Empty, "Sistemde 'sahiplenici' rolü tanımlı değil. Yöneticiye başvurun.");
            return View(model);
        }

        var kullanici = new Kullanici
        {
            RolId = sahipleniciRol.RolId,
            Email = email,
            SifreHash = BCrypt.Net.BCrypt.HashPassword(model.Sifre), // şifre hash'lenerek saklanır
            Ad = model.Ad.Trim(),
            Soyad = model.Soyad.Trim(),
            Telefon = string.IsNullOrWhiteSpace(model.Telefon) ? null : model.Telefon.Trim()
        };

        // [DB] Add → kayıt "eklenecek" olarak işaretlenir; SaveChangesAsync ile
        //      INSERT INTO kullanici (rol_id, email, sifre_hash, ad, soyad, telefon) VALUES (...) çalışır.
        //      kullanici_id veritabanında otomatik üretilir ve nesneye geri yazılır.
        db.Kullanicis.Add(kullanici);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.BenzersizlikIhlali("kullanici_email_key"))
        {
            // Aynı anda iki kayıt denemesi olursa DB'deki unique kısıtı yakalar.
            ModelState.AddModelError(nameof(model.Email), "Bu e-posta adresiyle zaten bir hesap var.");
            return View(model);
        }
        catch (DbUpdateException ex) when (ex.KontrolIhlali("chk_email_format"))
        {
            ModelState.AddModelError(nameof(model.Email), "E-posta adresi geçerli bir biçimde değil.");
            return View(model);
        }
        catch (DbUpdateException ex) when (ex.TriggerMesaji() is string mesaj)
        {
            ModelState.AddModelError(string.Empty, mesaj);
            return View(model);
        }

        kullanici.Rol = sahipleniciRol;
        await OturumAcAsync(kullanici, beniHatirla: false);

        TempData["Basari"] = $"Kaydınız oluşturuldu. Hoş geldiniz, {kullanici.Ad}!";
        return RedirectToAction("Index", "Home");
    }

    // ===================== ÇIKIŞ =====================
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["Basari"] = "Çıkış yapıldı.";
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied() => View();

    // ===================== yardımcılar =====================

    /// <summary>
    /// Giriş cookie'sini oluşturur. Cookie'de: kullanici_id, ad soyad, e-posta, rol ve (personelse) barınak id.
    /// Sonraki isteklerde bu bilgiler veritabanına gitmeden User.KullaniciId() vb. ile okunur.
    /// </summary>
    private async Task OturumAcAsync(Kullanici kullanici, bool beniHatirla)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, kullanici.KullaniciId.ToString()),
            new(ClaimTypes.Name, $"{kullanici.Ad} {kullanici.Soyad}"),
            new(ClaimTypes.Email, kullanici.Email),
            new(ClaimTypes.Role, kullanici.Rol.Ad)
        };
        if (kullanici.Personel != null)
            claims.Add(new Claim(KullaniciClaimleri.BarinakId, kullanici.Personel.BarinakId.ToString()));

        var kimlik = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(kimlik),
            new AuthenticationProperties { IsPersistent = beniHatirla });
    }

    private static bool SifreDogruMu(string sifre, string hash)
    {
        try
        {
            return BCrypt.Net.BCrypt.Verify(sifre, hash);
        }
        catch (BCrypt.Net.SaltParseException)
        {
            // DB'de BCrypt olmayan bozuk bir hash varsa giriş reddedilir, uygulama çökmez.
            return false;
        }
    }
}
