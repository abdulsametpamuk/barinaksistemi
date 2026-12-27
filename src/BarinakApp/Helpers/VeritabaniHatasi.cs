using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BarinakApp.Helpers;

/// <summary>
/// [DB] PostgreSQL'den gelen hataları tanır, böylece kullanıcıya Türkçe ve anlaşılır mesaj gösterilir.
///
/// SaveChangesAsync hatayı DbUpdateException içine sarar (asıl hata InnerException = PostgresException):
///   catch (DbUpdateException ex) when (ex.IliskiliKayitVar()) { TempData["Hata"] = "..."; }
/// Procedure çağrısı (ExecuteSql...) ise doğrudan PostgresException fırlatır:
///   catch (PostgresException ex) when (ex.ProsedurMesaji() is string m) { ... }
///
/// PostgreSQL hata kodları: https://www.postgresql.org/docs/current/errcodes-appendix.html
/// </summary>
public static class VeritabaniHatasi
{
    private const string UniqueIhlali = "23505";      // UNIQUE kısıtı (örn. aynı e-posta)
    private const string ForeignKeyIhlali = "23503";  // FOREIGN KEY (bağlı kayıt var / yok)
    private const string CheckIhlali = "23514";       // CHECK kısıtı (örn. kapasite > 0)
    private const string RaiseException = "P0001";    // trigger / procedure içindeki RAISE EXCEPTION

    private static PostgresException? Pg(this DbUpdateException ex) => ex.InnerException as PostgresException;

    // ---- SaveChangesAsync hataları (DbUpdateException) ----

    /// <summary>Unique kısıtı ihlali. constraint verilirse sadece o kısıt (örn. "barinak_ad_key").</summary>
    public static bool BenzersizlikIhlali(this DbUpdateException ex, string? constraint = null) =>
        ex.Pg() is { SqlState: UniqueIhlali } pg && (constraint == null || pg.ConstraintName == constraint);

    /// <summary>Silinmek istenen kayda bağlı başka kayıtlar var (ON DELETE RESTRICT) ya da seçilen FK kaydı yok.</summary>
    public static bool IliskiliKayitVar(this DbUpdateException ex) =>
        ex.Pg() is { SqlState: ForeignKeyIhlali };

    /// <summary>CHECK kısıtı ihlali (örn. kapasite > 0, e-posta formatı).</summary>
    public static bool KontrolIhlali(this DbUpdateException ex, string? constraint = null) =>
        ex.Pg() is { SqlState: CheckIhlali } pg && (constraint == null || pg.ConstraintName == constraint);

    /// <summary>Trigger'ın RAISE EXCEPTION ile verdiği Türkçe mesaj, yoksa null.</summary>
    public static string? TriggerMesaji(this DbUpdateException ex) =>
        ex.Pg() is { SqlState: RaiseException } pg ? pg.MessageText : null;

    // ---- Procedure çağrısı hataları (PostgresException) ----

    /// <summary>Procedure'ün RAISE EXCEPTION ile verdiği Türkçe mesaj, yoksa null.</summary>
    public static string? ProsedurMesaji(this PostgresException ex) =>
        ex.SqlState == RaiseException ? ex.MessageText : null;

    /// <summary>Procedure içindeki INSERT/UPDATE'te unique kısıtı ihlali (aynı anda iki istek gelirse).</summary>
    public static bool BenzersizlikIhlali(this PostgresException ex, string? constraint = null) =>
        ex.SqlState == UniqueIhlali && (constraint == null || ex.ConstraintName == constraint);
}
