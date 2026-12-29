# Stored Procedure'ler — Hayvan Barınak Sistemi

Bu dosya `BarinakDB`'deki stored procedure'leri ve rapor fonksiyonunu anlatır: ne yaptıklarını, hangi kuralları kontrol ettiklerini, trigger'larla nasıl birlikte çalıştıklarını ve sunumda nasıl gösterileceklerini.

- **SQL kodu:** [`prosedur.sql`](prosedur.sql). Tekrar çalıştırılabilir.
- **Kurulum:** `psql -U postgres -d BarinakDB -f database/prosedur.sql`. Önce [`triggers.sql`](triggers.sql) kurulmuş olmalı.
- **Trigger'lar:** [TRIGGERS.md](TRIGGERS.md)

---

## 1. Procedure mı, function mı?

PostgreSQL'de iki ayrı yapı var; ikisini de kullandık:

| | PROCEDURE | FUNCTION |
|---|---|---|
| Çağırma | `CALL sp_adi(...)` | `SELECT * FROM fn_adi(...)` |
| Amaç | Bir **işlem** yapar (ekle, güncelle) | Bir **sonuç** döndürür (rapor, hesap) |
| Değer döndürme | Sadece `INOUT` parametresiyle | Tablo veya tek değer |
| Bizde | `sp_basvuru_karar`, `sp_basvuru_olustur`, `sp_hayvan_transfer` | `fn_barinak_doluluk` |

**Neden procedure?** İş kuralları (kim başvurabilir, kim karar verebilir, barınak dolu mu) veritabanının içinde tek bir yerde durur. Kayıt web arayüzünden de pgAdmin'den de gelse aynı kontroller çalışır. Procedure'ün tamamı tek bir transaction içinde çalışır: herhangi bir kontrol hata verirse hiçbir değişiklik kalıcı olmaz.

**Hata mesajları:** Tüm kontroller `RAISE EXCEPTION 'Türkçe mesaj'` ile hata fırlatır (SQLSTATE `P0001`). Uygulama bu mesajı yakalayıp kullanıcıya olduğu gibi gösterir.

## 2. Özet

| # | Ad | Tür | Parametreler | Ne yapar |
|---|---|---|---|---|
| 1 | `sp_basvuru_karar` | PROCEDURE | `p_basvuru_id`, `p_personel_id`, `p_karar` | Başvuruyu onaylar veya reddeder |
| 2 | `sp_basvuru_olustur` | PROCEDURE | `p_hayvan_id`, `p_kullanici_id`, `INOUT p_basvuru_id` | Sahiplenme başvurusu oluşturur, yeni başvurunun numarasını döndürür |
| 3 | `fn_barinak_doluluk` | FUNCTION | `p_barinak_id` (NULL = hepsi) | Barınak doluluk raporu |
| 4 | `sp_hayvan_transfer` | PROCEDURE | `p_hayvan_id`, `p_yeni_barinak_id` | Hayvanı başka barınağa taşır (kapasite kontrollü) |

## 3. Procedure'ler ve trigger'lar birlikte

Procedure'ler kuralları kontrol edip tek bir değişiklik yapar; o değişiklik trigger'ları tetikler, trigger'lar da sonuçları otomatik halleder:

```
CALL sp_basvuru_olustur(...)        CALL sp_basvuru_karar(..., 'Onaylandı')
   │ kontroller ✓                       │ kontroller ✓
   ▼                                    ▼
INSERT basvuru                       UPDATE basvuru.durum
   │                                    │
   ▼ trg_basvuru_eklendi                ▼ trg_basvuru_onaylandi
hayvan → Başvuruda                   hayvan → Sahiplendirildi
   │                                 diğer bekleyenler → Reddedildi
   ▼ trg_hayvan_durum_log               │
hayvan_durum_log'a kayıt                ▼ trg_hayvan_durum_log
                                     hayvan_durum_log'a kayıt
```

---

## 4. Tek tek

### 1) `sp_basvuru_karar` — başvuruyu onayla / reddet

```sql
CALL sp_basvuru_karar(12, 2, 'Onaylandı');   -- 12 no'lu başvuruyu 2 no'lu personel onaylar
CALL sp_basvuru_karar(13, 2, 'Reddedildi');
```

**Kontroller** (sırayla; ilk tutmayan kontrolde hata verir):

| Kontrol | Hata mesajı |
|---|---|
| Karar geçerli mi | `Geçersiz karar: "Belki". Karar "Onaylandı" veya "Reddedildi" olmalı.` |
| Başvuru var mı | `Başvuru bulunamadı (no: 999999).` |
| Hâlâ beklemede mi | `Bu başvuru zaten değerlendirilmiş (durum: Onaylandı).` |
| Değerlendiren personel mi | `Başvuruları yalnızca personel kaydı olan kullanıcılar değerlendirebilir.` |
| Kendi barınağı mı (admin hariç) | `Sadece kendi barınağınızdaki hayvanların başvurularını değerlendirebilirsiniz.` |
| Onayda: hayvan zaten sahiplendirilmiş mi | `Pamuk zaten sahiplendirilmiş; başvuru onaylanamaz.` |
| Onayda: başka onaylı başvuru var mı | `Pamuk için zaten onaylanmış bir başvuru var.` |

Kontroller geçince yalnızca `basvuru.durum` ve `degerlendiren_id` güncellenir; gerisini trigger'lar yapar.

**`FOR UPDATE` kilidi:** Başvuru ve hayvan satırları kilitlenir. İki personel aynı anda aynı başvuruya karar vermeye çalışırsa ikincisi birincinin bitmesini bekler ve "zaten değerlendirilmiş" hatası alır.

**Ekranda:** Başvuru Değerlendirme → başvuru detayı → Onayla / Reddet.

### 2) `sp_basvuru_olustur` — sahiplenme başvurusu

```sql
CALL sp_basvuru_olustur(6, 9);          -- 9 no'lu kullanıcı 6 no'lu hayvana başvurur
-- sonuç: p_basvuru_id = yeni başvurunun numarası
```

| Kontrol | Hata mesajı |
|---|---|
| Kullanıcı var mı | `Kullanıcı bulunamadı (no: …).` |
| Sahiplenici mi | `Başvuruyu yalnızca sahiplenici hesapları yapabilir.` |
| Hayvan var mı | `Hayvan bulunamadı (no: 999999).` |
| Hayvan başvuruya açık mı | `Pamuk şu an başvuruya açık değil (durum: Sahiplendirildi).` |
| Aynı kişinin bekleyen başvurusu var mı | `Şans için zaten değerlendirme bekleyen bir başvurunuz var.` |

`tarih` ve `durum` (`Beklemede`) tablonun varsayılan değerlerinden gelir. Yeni başvurunun numarası `INOUT p_basvuru_id` parametresiyle döner.

**Ekranda:** Hayvan kartı → Sahiplen → Başvuruyu gönder.

### 3) `fn_barinak_doluluk` — barınak doluluk raporu

```sql
SELECT * FROM fn_barinak_doluluk();      -- tüm barınaklar (admin)
SELECT * FROM fn_barinak_doluluk(1);     -- sadece 1 no'lu barınak (personel)
```

| Kolon | Anlamı |
|---|---|
| `kapasite` | Barınağın kapasitesi |
| `barinakta` | Sahiplendirilmemiş hayvan sayısı (doluluğa sayılan) |
| `bos_yer` | kapasite − barınakta (en az 0) |
| `tedavide` | Durumu "Tedavide" olan hayvanlar |
| `sahiplendirilen` | Bu barınaktan sahiplendirilen hayvanlar |
| `personel_sayisi` | Barınakta çalışan personel |
| `doluluk_yuzdesi` | barınakta / kapasite × 100 (yuvarlanmış) |

Sonuç doluluk oranına göre azalan sırada gelir. Fonksiyon `STABLE` olarak tanımlı: veriyi sadece okur, hiçbir şey değiştirmez.

**Ekranda:** Raporlar → Barınak Doluluk. Personel sadece kendi barınağını görür (`p_barinak_id` = personelin barınağı).

Örnek çıktı:

| barinak_ad | kapasite | barinakta | bos_yer | tedavide | sahiplendirilen | personel | doluluk % |
|---|---|---|---|---|---|---|---|
| Kadıköy Hayvan Barınağı | 40 | 6 | 34 | 1 | 1 | 2 | 15 |
| Beşiktaş Hayvan Barınağı | 30 | 4 | 26 | 1 | 1 | 2 | 13 |
| Üsküdar Hayvan Barınağı | 25 | 2 | 23 | 0 | 1 | 1 | 8 |

### 4) `sp_hayvan_transfer` — barınaklar arası transfer

```sql
CALL sp_hayvan_transfer(11, 1);   -- 11 no'lu hayvanı 1 no'lu barınağa taşı
```

| Kontrol | Hata mesajı |
|---|---|
| Hayvan var mı | `Hayvan bulunamadı (no: …).` |
| Sahiplendirilmiş mi | `Şans sahiplendirilmiş; transfer edilemez.` |
| Bekleyen başvurusu var mı | `… için değerlendirme bekleyen başvuru var; önce başvurular sonuçlandırılmalı.` |
| Hedef barınak var mı | `Hedef barınak bulunamadı (no: 999999).` |
| Zaten orada mı | `Paşa zaten bu barınakta (Beşiktaş Hayvan Barınağı).` |
| **Hedefte yer var mı** | `Kadıköy Hayvan Barınağı dolu (5 / 5); transfer yapılamaz.` |

**Neden procedure gerekli:** "Barınaktaki hayvan sayısı kapasiteyi aşamaz" kuralı, başka tablodaki (`hayvan`) satırları saymayı gerektirir. Bu yüzden `CHECK` kısıtıyla yazılamaz. Hedef barınak `FOR UPDATE` ile kilitlenir; aynı anda yapılan iki transfer kapasiteyi birlikte aşamaz.

**Ekranda:** Yönetim → Hayvanlar → hayvan detayı → **Transfer**. Hedef barınak listesi `fn_barinak_doluluk`'tan boş yer bilgisiyle gelir; dolu barınak da listede kalır ve seçilirse kapasite hatasını prosedür verir.

---

## 5. Test sonuçları

18 senaryo bir transaction içinde çalıştırıldı, sonunda `ROLLBACK` yapıldı; gerçek veri değişmedi. Hepsi beklenen sonucu verdi.

| # | Senaryo | Sonuç |
|---|---|---|
| 1 | Admin başvuru yapmaya çalışır | ❌ Başvuruyu yalnızca sahiplenici hesapları yapabilir. |
| 2 | Sahiplendirilmiş hayvana başvuru | ❌ Pamuk şu an başvuruya açık değil (durum: Sahiplendirildi). |
| 3 | Olmayan hayvana başvuru | ❌ Hayvan bulunamadı (no: 999999). |
| 4 | Ayşe, Şans'a başvurur | ✅ Şans → **Başvuruda** (trigger) |
| 5 | Ayşe aynı hayvana tekrar başvurur | ❌ Şans için zaten değerlendirme bekleyen bir başvurunuz var. |
| 6 | Deniz, Şans'a başvurur | ✅ |
| 7 | Geçersiz karar ("Belki") | ❌ Geçersiz karar… |
| 8 | Personel kaydı olmayan admin karar verir | ❌ Başvuruları yalnızca personel kaydı olan kullanıcılar değerlendirebilir. |
| 9 | Başka barınağın personeli karar verir | ❌ Sadece kendi barınağınızdaki hayvanların başvurularını değerlendirebilirsiniz. |
| 10 | Elif, Deniz'in başvurusunu reddeder | ✅ (Ayşe hâlâ beklediği için hayvan Başvuruda kalır) |
| 11 | Elif, Ayşe'nin başvurusunu onaylar | ✅ Şans → **Sahiplendirildi** (trigger) |
| 12 | Aynı başvuruya ikinci karar | ❌ Bu başvuru zaten değerlendirilmiş (durum: Onaylandı). |
| 13 | Olmayan başvuruya karar | ❌ Başvuru bulunamadı (no: 999999). |
| 14 | Sahiplendirilmiş hayvanı transfer | ❌ Şans sahiplendirilmiş; transfer edilemez. |
| 15 | Aynı barınağa transfer | ❌ … zaten bu barınakta. |
| 16 | Olmayan barınağa transfer | ❌ Hedef barınak bulunamadı (no: 999999). |
| 17 | Dolu barınağa transfer (kapasite test için düşürüldü) | ❌ Kadıköy Hayvan Barınağı dolu (5 / 5); transfer yapılamaz. |
| 18 | Paşa'yı Kadıköy'e taşı | ✅ |

Durum geçmişine (trigger) yazılan kayıtlar: Sahiplendirilebilir → Başvuruda → Sahiplendirildi.

## 6. Sunumda gösterme senaryosu (yaklaşık 3 dakika)

pgAdmin → BarinakDB → Query Tool:

```sql
-- 1) Rapor fonksiyonu
SELECT * FROM fn_barinak_doluluk();

-- 2) Kural ihlali: admin başvuru yapamaz (hata mesajını gösterin)
CALL sp_basvuru_olustur(6, (SELECT kullanici_id FROM kullanici WHERE email = 'admin@barinak.com'));
```

`CALL` içinde alt sorgu kullanılamaz; numaraları önce `SELECT` ile bulup yazın. Örneğin `SELECT kullanici_id FROM kullanici WHERE email='admin@barinak.com';` sonra `CALL sp_basvuru_olustur(6, 1);`.

```sql
-- 3) Başvuru oluştur → hayvanın durumu trigger ile "Başvuruda" olur
CALL sp_basvuru_olustur(6, 9);
SELECT ad, durum FROM hayvan WHERE hayvan_id = 6;

-- 4) Onayla → hayvan "Sahiplendirildi", durum geçmişine kayıt
CALL sp_basvuru_karar(<yeni başvuru no>, 2, 'Onaylandı');
SELECT * FROM hayvan_durum_log WHERE hayvan_id = 6 ORDER BY log_id DESC;

-- 5) Transfer ve kapasite kuralı
CALL sp_hayvan_transfer(11, 1);
```

Gerçek veriyi değiştirmeden göstermek için senaryonun başına `BEGIN;`, sonuna `ROLLBACK;` yazın.

## 7. Bilinmesi gerekenler

- **Uygulamadan çağrılma:** Tüm çağrılar `src/BarinakApp/Helpers/Prosedurler.cs` dosyasında, EF Core ile ve parametreli yapılır:
  ```csharp
  await db.Database.ExecuteSqlInterpolatedAsync($"CALL sp_basvuru_karar({basvuruId}, {personelId}, {karar})");
  var rapor = await db.Database.SqlQuery<BarinakDolulukSatiri>($"SELECT ... FROM fn_barinak_doluluk({id})").ToListAsync();
  ```
  Prosedürün `RAISE EXCEPTION` mesajı C#'ta `PostgresException` (SqlState `P0001`) olarak gelir ve ekranda kırmızı uyarı olarak gösterilir: `catch (PostgresException ex) when (ex.ProsedurMesaji() is string mesaj)`.
- **Kullanıldığı ekranlar:** Başvuru gönderme (`BasvuruController.Olustur`), Onayla/Reddet (`BasvuruController.KararVerAsync`), Raporlar → Barınak Doluluk (`RaporController.BarinakDoluluk`), Hayvan → Transfer (`HayvanController.Transfer`).
- **Kaldırmak için:** `DROP PROCEDURE sp_...;` ve `DROP FUNCTION fn_barinak_doluluk(integer);`
