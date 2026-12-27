using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using BarinakApp.Data;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ---------------- Servisler ----------------

// MVC (Controller + Razor View). Sunucu tarafı hazır doğrulama mesajları Türkçe.
builder.Services.AddControllersWithViews(options =>
{
    var m = options.ModelBindingMessageProvider;
    m.SetValueMustNotBeNullAccessor(_ => "Bu alan zorunludur.");
    m.SetMissingBindRequiredValueAccessor(alan => $"'{alan}' alanı zorunludur.");
    m.SetMissingKeyOrValueAccessor(() => "Bir değer girilmelidir.");
    m.SetMissingRequestBodyRequiredValueAccessor(() => "İstek gövdesi boş olamaz.");
    m.SetAttemptedValueIsInvalidAccessor((deger, alan) => $"'{deger}' değeri {alan} için geçerli değil.");
    m.SetNonPropertyAttemptedValueIsInvalidAccessor(deger => $"'{deger}' geçerli bir değer değil.");
    m.SetUnknownValueIsInvalidAccessor(alan => $"{alan} için girilen değer geçerli değil.");
    m.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Girilen değer geçerli değil.");
    m.SetValueIsInvalidAccessor(deger => $"'{deger}' değeri geçerli değil.");
    m.SetValueMustBeANumberAccessor(alan => $"{alan} bir sayı olmalıdır.");
    m.SetNonPropertyValueMustBeANumberAccessor(() => "Bu alan bir sayı olmalıdır.");
});

// Türkçe karakterler (ş, ı, ğ...) HTML'de &#x15F; gibi kodlanmasın
builder.Services.AddSingleton(HtmlEncoder.Create(UnicodeRanges.All));

// [DB] VERİTABANI BAĞLANTISI
// AppDbContext (Data/AppDbContext.cs, veritabanından scaffold ile üretildi) PostgreSQL'e Npgsql sürücüsüyle bağlanır.
// Bağlantı cümlesi: appsettings.json → ConnectionStrings:DefaultConnection
//   (şifre appsettings.Development.json içinde; git'e gönderilmez).
// AddDbContext → her HTTP isteği için yeni bir AppDbContext oluşturulur ve controller'lara kurucu (constructor) ile verilir.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Giriş: cookie tabanlı kimlik doğrulama. Rol = rol.ad (admin / personel / sahiplenici)
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "BarinakAuth";
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

var app = builder.Build();

// ---------------- İstek hattı (middleware) ----------------

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error"); // beklenmeyen hata → Türkçe hata sayfası
    app.UseHsts();
}

// Türkçe kültür: tarih/sayı biçimleri (gg.aa.yyyy) ve form verisi okuma
var tr = new CultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(tr),
    SupportedCultures = new[] { tr },
    SupportedUICultures = new[] { tr }
});

// 404 vb. hatalarda Türkçe sayfa
app.UseStatusCodePagesWithReExecute("/Home/DurumKodu", "?kod={0}");

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// Adres kalıbı: /Controller/Action/id  (örn. /Hayvan/Details/5)
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
