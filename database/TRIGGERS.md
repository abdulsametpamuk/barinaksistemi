# Trigger'lar — Hayvan Barınak Sistemi

Bu dosya `BarinakDB` veritabanındaki trigger'ları anlatır: ne işe yaradıklarını, ne zaman çalıştıklarını, birbirlerini nasıl tetiklediklerini ve sunumda nasıl gösterileceklerini.

- **SQL kodu:** [`triggers.sql`](triggers.sql). Tekrar çalıştırılabilir; trigger'lar silinip yeniden kurulur.
- **Kurulum:** `psql -U postgres -d BarinakDB -f database/triggers.sql`
- **Kontrol:** `SELECT tgname, tgrelid::regclass FROM pg_trigger WHERE NOT tgisinternal;` sorgusu 5 trigger göstermeli.

---

## 1. Neden trigger kullandık?

Sahiplendirme sürecinde bir tablodaki değişiklik başka tabloları da etkiler. Örneğin başvuru onaylanınca hayvanın durumu değişmeli ve diğer başvurular reddedilmeli.

Bu kuralları C# koduna değil, **veritabanına** koyduk:

- **Her yoldan geçerlidir.** Değişiklik web arayüzünden, pgAdmin'den ya da başka bir programdan yapılsa da kural çalışır. Veriyi kim değiştirirse değiştirsin, tutarlı kalır.
- **Atomiktir.** Trigger, onu tetikleyen işlemle aynı transaction içinde çalışır. Bir adım hata verirse tüm değişiklik geri alınır; "başvuru onaylandı ama hayvan güncellenmedi" gibi yarım bir durum oluşmaz.
- **Uygulama kodu sade kalır.** Uygulama sadece `basvuru.durum` alanını günceller; yan etkileri veritabanı halleder.

## 2. Özet

| # | Trigger | Tablo | Olay | Ne yapar |
|---|---|---|---|---|
| 1 | `trg_basvuru_onaylandi` | `basvuru` | AFTER UPDATE OF durum<br>(yeni durum `Onaylandı` ise) | Hayvanı **Sahiplendirildi** yapar, diğer bekleyen başvuruları **Reddedildi** yapar |
| 2 | `trg_hayvan_durum_log` | `hayvan` | AFTER INSERT OR UPDATE OF durum | Her durum değişikliğini `hayvan_durum_log` tablosuna yazar |
| 3 | `trg_basvuru_eklendi` | `basvuru` | AFTER INSERT<br>(durum `Beklemede` ise) | Hayvan Sahiplendirilebilir ise **Başvuruda** yapar |
| 4a | `trg_basvuru_iptal` | `basvuru` | AFTER DELETE<br>(silinen `Beklemede` ise) | Başka bekleyen başvuru kalmadıysa hayvanı tekrar **Sahiplendirilebilir** yapar |
| 4b | `trg_basvuru_reddedildi` | `basvuru` | AFTER UPDATE OF durum<br>(`Beklemede` → `Reddedildi`) | 4a ile aynı fonksiyon (`fn_basvuru_kapandi`) |

Her trigger bir **trigger fonksiyonu** (`RETURNS trigger`, PL/pgSQL) çağırır:
`fn_basvuru_onaylandi`, `fn_hayvan_durum_logla`, `fn_basvuru_eklendi`, `fn_basvuru_kapandi`.

## 3. Hayvanın yaşam döngüsü

Trigger'lar birlikte hayvanın durumunu otomatik yönetir:

```
                 başvuru eklendi (T3)
 Sahiplendirilebilir ───────────────────────►  Başvuruda
        ▲                                          │
        │  son bekleyen başvuru                    │  başvuru onaylandı (T1)
        │  iptal / red edildi (T4)                 ▼
        └──────────────────────────────────   Sahiplendirildi

 Her ok = hayvan.durum değişti → T2 bunu hayvan_durum_log'a yazar.
```

"Tedavide" durumu sadece personel tarafından elle seçilir; trigger'lar Tedavide olan hayvanın durumuna dokunmaz.

---

## 4. Trigger'lar tek tek

### Trigger 1 — Başvuru onaylanınca sahiplendirme

```sql
CREATE TRIGGER trg_basvuru_onaylandi
AFTER UPDATE OF durum ON basvuru
FOR EACH ROW
WHEN (NEW.durum = 'Onaylandı' AND OLD.durum IS DISTINCT FROM 'Onaylandı')
EXECUTE FUNCTION fn_basvuru_onaylandi();
```

**Ne zaman çalışır:** Personel bir başvuruyu onayladığında, yani `basvuru.durum` `'Onaylandı'` olduğunda.

**Ne yapar** (`fn_basvuru_onaylandi`):
1. Hayvanın durumunu `'Sahiplendirildi'` yapar.
2. Aynı hayvana yapılmış diğer `'Beklemede'` başvuruları `'Reddedildi'` yapar. Bunlara değerlendiren olarak onaylayan personeli yazar, çünkü `chk_degerlendiren` kuralı reddedilen başvuruda değerlendiren ister.

**Önemli tasarım kararları:**
- **`WHEN` koşulu.** Fonksiyon sadece gerçekten "Onaylandı"ya geçişte çalışır. Fonksiyonun içinde diğer başvuruları güncellerken trigger kendini tekrar tetiklemez (sonsuz döngü yok), çünkü onlar "Reddedildi" yapılıyor.
- **Sıra.** Önce hayvan güncellenir, sonra diğer başvurular reddedilir. Redler Trigger 4'ü tetikler; bu sırada hayvan zaten "Sahiplendirildi" olduğu için Trigger 4 hiçbir şey yapmaz. Sıra ters olsaydı hayvan gereksiz yere önce "Sahiplendirilebilir" sonra "Sahiplendirildi" olurdu.
- **AFTER.** Başvuru güncellemesi başarıyla yapıldıktan sonra diğer tablolara dokunulur.

**Ekranda:** Başvuru Değerlendirme → bir başvuruyu aç → **Onayla**. Detay sayfasında hayvanın durumu "Sahiplendirildi" olur, "Aynı hayvana yapılan diğer başvurular" listesindekiler "Reddedildi" görünür. Hayvan vitrinden kalkar.

### Trigger 2 — Hayvan durum geçmişi

```sql
CREATE TRIGGER trg_hayvan_durum_log
AFTER INSERT OR UPDATE OF durum ON hayvan
FOR EACH ROW
EXECUTE FUNCTION fn_hayvan_durum_logla();
```

**Ne zaman çalışır:** Yeni hayvan eklendiğinde ve hayvanın `durum` kolonu güncellendiğinde.

**Ne yapar** (`fn_hayvan_durum_logla`):
- **INSERT:** `hayvan_durum_log`'a `eski_durum = NULL`, `yeni_durum = ilk durum` yazar.
- **UPDATE:** Durum gerçekten değiştiyse (`IS DISTINCT FROM`) eski ve yeni durumu yazar. `degisim_zamani` kolonu varsayılan değerinden (`now()`) gelir.

**Neden önemli:** Bu, **zincirleme trigger** örneğidir. Trigger 1, 3 ve 4 hayvanın durumunu değiştirdiğinde Trigger 2 kendiliğinden çalışır ve değişikliği kayda geçirir. Hayvan elle düzenlendiğinde de (örneğin personel "Tedavide" seçtiğinde) çalışır.

**Ekranda:** Raporlar → **Durum Geçmişi**, ya da Yönetim → Hayvanlar → hayvan detayı → "Durum geçmişi" kartı.

### Trigger 3 — Yeni başvuru gelince "Başvuruda"

```sql
CREATE TRIGGER trg_basvuru_eklendi
AFTER INSERT ON basvuru
FOR EACH ROW
WHEN (NEW.durum = 'Beklemede')
EXECUTE FUNCTION fn_basvuru_eklendi();
```

**Ne yapar:** Hayvanın durumu `'Sahiplendirilebilir'` ise `'Başvuruda'` yapar. Hayvan zaten "Başvuruda" ise (ikinci başvuru) ya da "Tedavide" ise değiştirmez.

**Ekranda:** Sahiplenici olarak bir hayvana **Sahiplen** → başvuruyu gönder. Vitrinde o hayvanın kartında "Başvuru var" rozeti çıkar.

### Trigger 4 — Başvuru iptal veya red olunca geri alma

```sql
CREATE TRIGGER trg_basvuru_iptal
AFTER DELETE ON basvuru
FOR EACH ROW
WHEN (OLD.durum = 'Beklemede')
EXECUTE FUNCTION fn_basvuru_kapandi();

CREATE TRIGGER trg_basvuru_reddedildi
AFTER UPDATE OF durum ON basvuru
FOR EACH ROW
WHEN (NEW.durum = 'Reddedildi' AND OLD.durum = 'Beklemede')
EXECUTE FUNCTION fn_basvuru_kapandi();
```

**Ne yapar** (`fn_basvuru_kapandi`, iki trigger'ın ortak fonksiyonu): Hayvanın **başka bekleyen başvurusu kalmadıysa** ve durumu `'Başvuruda'` ise `'Sahiplendirilebilir'` yapar. Başka bekleyen başvuru varsa hayvan "Başvuruda" kalır.

**Neden gerekli:** Trigger 3'ün tersidir. Bu olmasaydı başvurusu iptal edilen bir hayvan sonsuza kadar "Başvuruda" kalırdı.

**Not:** Silme işleminde `NEW` yoktur, bu yüzden fonksiyon `OLD` satırını kullanır. Aynı fonksiyon UPDATE'te de çalışır, çünkü orada da `OLD` vardır.

**Ekranda:** Sahiplenici Başvurularım → **İptal et**, ya da personel → **Reddet**. Başka bekleyen başvuru yoksa hayvan tekrar "Sahiplendirilebilir" olur.

---

## 5. Test sonuçları

Senaryo bir transaction içinde çalıştırıldı ve sonunda `ROLLBACK` yapıldı, yani gerçek veri değişmedi. Test hayvanı: Şans.

| Adım | İşlem | Hayvanın durumu | Çalışan trigger |
|---|---|---|---|
| 0 | Başlangıç | Sahiplendirilebilir | — |
| 1 | Ayşe başvurdu | **Başvuruda** | T3 → T2 |
| 2 | Deniz başvurdu ve iptal etti (Ayşe hâlâ bekliyor) | Başvuruda (değişmedi) | T4 (bekleyen var, dokunmadı) |
| 3 | Ayşe'nin başvurusu reddedildi | **Sahiplendirilebilir** | T4 → T2 |
| 4 | Ayşe ve Deniz yeniden başvurdu | **Başvuruda** | T3 → T2 |
| 5 | Ayşe'nin başvurusu onaylandı | **Sahiplendirildi**, Deniz'in başvurusu **Reddedildi** (değerlendiren: Elif) | T1 → T2, T4 (dokunmadı) |
| 6 | Yeni hayvan eklendi | Log: `NULL → Sahiplendirilebilir` | T2 |

Durum geçmişine yazılan kayıtlar: Sahiplendirilebilir → Başvuruda → Sahiplendirilebilir → Başvuruda → Sahiplendirildi.

## 6. Sunumda gösterme senaryosu (yaklaşık 3 dakika)

1. **Sahiplenici** (`ayse.yilmaz@mail.com`) olarak giriş yapın, Sahiplendirilebilir bir hayvana başvurun. Vitrinde kartta "Başvuru var" çıkar. *(Trigger 3)*
2. **Personel** (`elif.demir@barinak.com`) olarak giriş yapın: Başvuru Değerlendirme → başvuruyu aç → **Onayla**. Hayvan "Sahiplendirildi" olur. *(Trigger 1)*
3. Raporlar → **Durum Geçmişi**: az önceki iki değişiklik orada. *(Trigger 2)*
4. pgAdmin'de trigger listesini ve `triggers.sql`'deki bir fonksiyonu gösterin.
5. İsterseniz: ikinci bir sahiplenici aynı hayvana başvurur, ilki onaylanınca ikincisinin otomatik reddedildiğini gösterin.

## 7. Bilinmesi gerekenler

- **Geçmiş veri düzeltilmez.** Trigger'lar sadece kurulduktan sonraki değişikliklerde çalışır. Kurulumdan önce oluşmuş tutarsız kayıtlar (örneğin onaylı başvurusu olup hâlâ "Sahiplendirilebilir" görünen hayvan) elle düzeltilmelidir.
- **Uygulama tarafı:** C# kodu bu işleri yapmaz, sadece `basvuru.durum` / `degerlendiren_id` alanlarını günceller. Karar sonrasında hayvanın durumunu veritabanından yeniden okur, böylece trigger'ın etkisi ekranda hemen görünür.
- **Kaldırmak için:** `DROP TRIGGER trg_... ON tablo;` ve `DROP FUNCTION fn_...();`
