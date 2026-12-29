-- =====================================================================
--  Hayvan Barınak Sistemi — Örnek veri
--
--  3 rol, 15 kullanıcı (1 admin, 4 personel, 10 sahiplenici), 3 barınak,
--  3 tür, 9 cins, 15 hayvan, 45 fotoğraf, 24 sağlık kaydı,
--  22 başvuru ve 16 hayvan durum geçmişi kaydı.
--
--  Tüm kullanıcıların şifresi: Test123!   (BCrypt hash olarak saklanır)
--    admin       : admin@barinak.com
--    personel    : elif.demir@barinak.com (Kadıköy), zeynep.arslan@barinak.com (Beşiktaş),
--                  can.ozturk@barinak.com (Üsküdar), kerem.aksoy@barinak.com (Beşiktaş)
--    sahiplenici : ayse.yilmaz@mail.com, mehmet.kaya@mail.com, ...
--
--  schema.sql, triggers.sql ve prosedur.sql'den SONRA çalıştırılır:
--    psql -U postgres -d BarinakDB -f database/ornek_veri.sql
--
--  Veri, durumları birbiriyle tutarlı bir anlık görüntüdür (başvuru onaylı
--  hayvan "Sahiplendirildi" vb.). Trigger'lar yükleme sırasında tekrar
--  çalışıp bu durumları değiştirmesin diye her tablo için
--  "DISABLE TRIGGER ALL" kullanılır; bu yüzden postgres (superuser)
--  kullanıcısıyla çalıştırılmalıdır. Yükleme bitince trigger'lar
--  yeniden açılır.
-- =====================================================================

--
--

-- Dumped from database version 18.7
-- Dumped by pg_dump version 18.7

SET statement_timeout = 0;
SET lock_timeout = 0;
SET idle_in_transaction_session_timeout = 0;
SET client_encoding = 'UTF8';
SET standard_conforming_strings = on;
SET check_function_bodies = false;
SET xmloption = content;
SET client_min_messages = warning;
SET row_security = off;

--
-- Data for Name: barinak; Type: TABLE DATA; Schema: public; Owner: -
--

SET SESSION AUTHORIZATION DEFAULT;

ALTER TABLE public.barinak DISABLE TRIGGER ALL;

INSERT INTO public.barinak (barinak_id, ad, adres, kapasite) OVERRIDING SYSTEM VALUE VALUES (1, 'Kadıköy Hayvan Barınağı', 'Caferağa Mah. Moda Cd. No:12, Kadıköy/İstanbul', 40);
INSERT INTO public.barinak (barinak_id, ad, adres, kapasite) OVERRIDING SYSTEM VALUE VALUES (2, 'Beşiktaş Hayvan Barınağı', 'Levazım Mah. Koru Sk. No:5, Beşiktaş/İstanbul', 30);
INSERT INTO public.barinak (barinak_id, ad, adres, kapasite) OVERRIDING SYSTEM VALUE VALUES (3, 'Üsküdar Hayvan Barınağı', 'Bulgurlu Mah. Libadiye Cd. No:88, Üsküdar/İstanbul', 25);

ALTER TABLE public.barinak ENABLE TRIGGER ALL;

--
-- Data for Name: tur; Type: TABLE DATA; Schema: public; Owner: -
--

ALTER TABLE public.tur DISABLE TRIGGER ALL;

INSERT INTO public.tur (tur_id, ad) OVERRIDING SYSTEM VALUE VALUES (1, 'Kedi');
INSERT INTO public.tur (tur_id, ad) OVERRIDING SYSTEM VALUE VALUES (2, 'Köpek');
INSERT INTO public.tur (tur_id, ad) OVERRIDING SYSTEM VALUE VALUES (7, 'Kuş');

ALTER TABLE public.tur ENABLE TRIGGER ALL;

--
-- Data for Name: cins; Type: TABLE DATA; Schema: public; Owner: -
--

ALTER TABLE public.cins DISABLE TRIGGER ALL;

INSERT INTO public.cins (cins_id, tur_id, ad) OVERRIDING SYSTEM VALUE VALUES (1, 1, 'Melez');
INSERT INTO public.cins (cins_id, tur_id, ad) OVERRIDING SYSTEM VALUE VALUES (2, 1, 'Ankara');
INSERT INTO public.cins (cins_id, tur_id, ad) OVERRIDING SYSTEM VALUE VALUES (3, 1, 'Van');
INSERT INTO public.cins (cins_id, tur_id, ad) OVERRIDING SYSTEM VALUE VALUES (4, 1, 'Tekir');
INSERT INTO public.cins (cins_id, tur_id, ad) OVERRIDING SYSTEM VALUE VALUES (5, 2, 'Melez');
INSERT INTO public.cins (cins_id, tur_id, ad) OVERRIDING SYSTEM VALUE VALUES (6, 2, 'Terrier');
INSERT INTO public.cins (cins_id, tur_id, ad) OVERRIDING SYSTEM VALUE VALUES (7, 2, 'Golden');
INSERT INTO public.cins (cins_id, tur_id, ad) OVERRIDING SYSTEM VALUE VALUES (8, 2, 'Kangal');
INSERT INTO public.cins (cins_id, tur_id, ad) OVERRIDING SYSTEM VALUE VALUES (13, 7, 'Güvercin');

ALTER TABLE public.cins ENABLE TRIGGER ALL;

--
-- Data for Name: hayvan; Type: TABLE DATA; Schema: public; Owner: -
--

ALTER TABLE public.hayvan DISABLE TRIGGER ALL;

INSERT INTO public.hayvan (hayvan_id, barinak_id, cins_id, ad, cinsiyet, dogum_tarihi, durum) OVERRIDING SYSTEM VALUE VALUES (1, 1, 3, 'Pamuk', 'D', '2023-04-10', 'Sahiplendirildi');
INSERT INTO public.hayvan (hayvan_id, barinak_id, cins_id, ad, cinsiyet, dogum_tarihi, durum) OVERRIDING SYSTEM VALUE VALUES (2, 1, 8, 'Karabaş', 'E', '2021-06-01', 'Başvuruda');
INSERT INTO public.hayvan (hayvan_id, barinak_id, cins_id, ad, cinsiyet, dogum_tarihi, durum) OVERRIDING SYSTEM VALUE VALUES (5, 1, 7, 'Bal', 'D', '2022-11-03', 'Tedavide');
INSERT INTO public.hayvan (hayvan_id, barinak_id, cins_id, ad, cinsiyet, dogum_tarihi, durum) OVERRIDING SYSTEM VALUE VALUES (6, 1, 5, 'Şans', 'E', NULL, 'Sahiplendirilebilir');
INSERT INTO public.hayvan (hayvan_id, barinak_id, cins_id, ad, cinsiyet, dogum_tarihi, durum) OVERRIDING SYSTEM VALUE VALUES (7, 2, 2, 'Kar', 'D', '2022-01-12', 'Sahiplendirildi');
INSERT INTO public.hayvan (hayvan_id, barinak_id, cins_id, ad, cinsiyet, dogum_tarihi, durum) OVERRIDING SYSTEM VALUE VALUES (8, 2, 6, 'Fıstık', 'E', '2023-09-30', 'Başvuruda');
INSERT INTO public.hayvan (hayvan_id, barinak_id, cins_id, ad, cinsiyet, dogum_tarihi, durum) OVERRIDING SYSTEM VALUE VALUES (9, 2, 4, 'Zeytin', 'E', '2025-03-05', 'Sahiplendirilebilir');
INSERT INTO public.hayvan (hayvan_id, barinak_id, cins_id, ad, cinsiyet, dogum_tarihi, durum) OVERRIDING SYSTEM VALUE VALUES (10, 2, 5, 'Boncuk', 'D', '2020-07-18', 'Sahiplendirilebilir');
INSERT INTO public.hayvan (hayvan_id, barinak_id, cins_id, ad, cinsiyet, dogum_tarihi, durum) OVERRIDING SYSTEM VALUE VALUES (11, 2, 1, 'Paşa', 'E', NULL, 'Tedavide');
INSERT INTO public.hayvan (hayvan_id, barinak_id, cins_id, ad, cinsiyet, dogum_tarihi, durum) OVERRIDING SYSTEM VALUE VALUES (13, 3, 3, 'Lokum', 'D', '2024-10-01', 'Başvuruda');
INSERT INTO public.hayvan (hayvan_id, barinak_id, cins_id, ad, cinsiyet, dogum_tarihi, durum) OVERRIDING SYSTEM VALUE VALUES (14, 3, 7, 'Max', 'E', '2024-01-14', 'Sahiplendirildi');
INSERT INTO public.hayvan (hayvan_id, barinak_id, cins_id, ad, cinsiyet, dogum_tarihi, durum) OVERRIDING SYSTEM VALUE VALUES (15, 3, 4, 'Mırmır', 'D', '2023-12-25', 'Başvuruda');
INSERT INTO public.hayvan (hayvan_id, barinak_id, cins_id, ad, cinsiyet, dogum_tarihi, durum) OVERRIDING SYSTEM VALUE VALUES (12, 1, 8, 'Aslan', 'E', '2019-05-22', 'Sahiplendirildi');
INSERT INTO public.hayvan (hayvan_id, barinak_id, cins_id, ad, cinsiyet, dogum_tarihi, durum) OVERRIDING SYSTEM VALUE VALUES (4, 1, 1, 'Minnoş', 'D', '2025-08-20', 'Sahiplendirildi');
INSERT INTO public.hayvan (hayvan_id, barinak_id, cins_id, ad, cinsiyet, dogum_tarihi, durum) OVERRIDING SYSTEM VALUE VALUES (3, 1, 4, 'Duman', 'E', '2024-02-15', 'Başvuruda');

ALTER TABLE public.hayvan ENABLE TRIGGER ALL;

--
-- Data for Name: rol; Type: TABLE DATA; Schema: public; Owner: -
--

ALTER TABLE public.rol DISABLE TRIGGER ALL;

INSERT INTO public.rol (rol_id, ad) OVERRIDING SYSTEM VALUE VALUES (1, 'admin');
INSERT INTO public.rol (rol_id, ad) OVERRIDING SYSTEM VALUE VALUES (2, 'personel');
INSERT INTO public.rol (rol_id, ad) OVERRIDING SYSTEM VALUE VALUES (3, 'sahiplenici');

ALTER TABLE public.rol ENABLE TRIGGER ALL;

--
-- Data for Name: kullanici; Type: TABLE DATA; Schema: public; Owner: -
--

ALTER TABLE public.kullanici DISABLE TRIGGER ALL;

INSERT INTO public.kullanici (kullanici_id, rol_id, email, sifre_hash, ad, soyad, telefon) OVERRIDING SYSTEM VALUE VALUES (1, 1, 'admin@barinak.com', '$2a$10$YeciJfqpBoY5ei0L/Mb2lOAuZ1.Ykw1m.4jjq24hXXYNS6bXvmYAW', 'Sistem', 'Yöneticisi', '0555 000 00 01');
INSERT INTO public.kullanici (kullanici_id, rol_id, email, sifre_hash, ad, soyad, telefon) OVERRIDING SYSTEM VALUE VALUES (2, 2, 'elif.demir@barinak.com', '$2a$10$YeciJfqpBoY5ei0L/Mb2lOAuZ1.Ykw1m.4jjq24hXXYNS6bXvmYAW', 'Elif', 'Demir', '0555 000 00 02');
INSERT INTO public.kullanici (kullanici_id, rol_id, email, sifre_hash, ad, soyad, telefon) OVERRIDING SYSTEM VALUE VALUES (4, 2, 'zeynep.arslan@barinak.com', '$2a$10$YeciJfqpBoY5ei0L/Mb2lOAuZ1.Ykw1m.4jjq24hXXYNS6bXvmYAW', 'Zeynep', 'Arslan', '0555 000 00 04');
INSERT INTO public.kullanici (kullanici_id, rol_id, email, sifre_hash, ad, soyad, telefon) OVERRIDING SYSTEM VALUE VALUES (5, 2, 'can.ozturk@barinak.com', '$2a$10$YeciJfqpBoY5ei0L/Mb2lOAuZ1.Ykw1m.4jjq24hXXYNS6bXvmYAW', 'Can', 'Öztürk', '0555 000 00 05');
INSERT INTO public.kullanici (kullanici_id, rol_id, email, sifre_hash, ad, soyad, telefon) OVERRIDING SYSTEM VALUE VALUES (6, 3, 'ayse.yilmaz@mail.com', '$2a$10$YeciJfqpBoY5ei0L/Mb2lOAuZ1.Ykw1m.4jjq24hXXYNS6bXvmYAW', 'Ayşe', 'Yılmaz', '0555 000 00 06');
INSERT INTO public.kullanici (kullanici_id, rol_id, email, sifre_hash, ad, soyad, telefon) OVERRIDING SYSTEM VALUE VALUES (7, 3, 'mehmet.kaya@mail.com', '$2a$10$YeciJfqpBoY5ei0L/Mb2lOAuZ1.Ykw1m.4jjq24hXXYNS6bXvmYAW', 'Mehmet', 'Kaya', '0555 000 00 07');
INSERT INTO public.kullanici (kullanici_id, rol_id, email, sifre_hash, ad, soyad, telefon) OVERRIDING SYSTEM VALUE VALUES (8, 3, 'selin.koc@mail.com', '$2a$10$YeciJfqpBoY5ei0L/Mb2lOAuZ1.Ykw1m.4jjq24hXXYNS6bXvmYAW', 'Selin', 'Koç', '0555 000 00 08');
INSERT INTO public.kullanici (kullanici_id, rol_id, email, sifre_hash, ad, soyad, telefon) OVERRIDING SYSTEM VALUE VALUES (9, 3, 'emre.aydin@mail.com', '$2a$10$YeciJfqpBoY5ei0L/Mb2lOAuZ1.Ykw1m.4jjq24hXXYNS6bXvmYAW', 'Emre', 'Aydın', '0555 000 00 09');
INSERT INTO public.kullanici (kullanici_id, rol_id, email, sifre_hash, ad, soyad, telefon) OVERRIDING SYSTEM VALUE VALUES (10, 3, 'deniz.celik@mail.com', '$2a$10$YeciJfqpBoY5ei0L/Mb2lOAuZ1.Ykw1m.4jjq24hXXYNS6bXvmYAW', 'Deniz', 'Çelik', NULL);
INSERT INTO public.kullanici (kullanici_id, rol_id, email, sifre_hash, ad, soyad, telefon) OVERRIDING SYSTEM VALUE VALUES (11, 3, 'ozan.yildiz@mail.com', '$2a$10$YeciJfqpBoY5ei0L/Mb2lOAuZ1.Ykw1m.4jjq24hXXYNS6bXvmYAW', 'Ozan', 'Yıldız', '0555 000 00 11');
INSERT INTO public.kullanici (kullanici_id, rol_id, email, sifre_hash, ad, soyad, telefon) OVERRIDING SYSTEM VALUE VALUES (12, 3, 'burak.sahin@mail.com', '$2a$10$YeciJfqpBoY5ei0L/Mb2lOAuZ1.Ykw1m.4jjq24hXXYNS6bXvmYAW', 'Burak', 'Şahin', '0555 000 00 12');
INSERT INTO public.kullanici (kullanici_id, rol_id, email, sifre_hash, ad, soyad, telefon) OVERRIDING SYSTEM VALUE VALUES (13, 2, 'kerem.aksoy@barinak.com', '$2a$10$YeciJfqpBoY5ei0L/Mb2lOAuZ1.Ykw1m.4jjq24hXXYNS6bXvmYAW', 'Kerem', 'Aksoy', '0555 000 00 13');
INSERT INTO public.kullanici (kullanici_id, rol_id, email, sifre_hash, ad, soyad, telefon) OVERRIDING SYSTEM VALUE VALUES (14, 3, 'murat.gunes@mail.com', '$2a$10$YeciJfqpBoY5ei0L/Mb2lOAuZ1.Ykw1m.4jjq24hXXYNS6bXvmYAW', 'Murat', 'Güneş', '0555 000 00 14');
INSERT INTO public.kullanici (kullanici_id, rol_id, email, sifre_hash, ad, soyad, telefon) OVERRIDING SYSTEM VALUE VALUES (16, 3, 'hakan.polat@mail.com', '$2a$10$YeciJfqpBoY5ei0L/Mb2lOAuZ1.Ykw1m.4jjq24hXXYNS6bXvmYAW', 'Hakan', 'Polat', NULL);
INSERT INTO public.kullanici (kullanici_id, rol_id, email, sifre_hash, ad, soyad, telefon) OVERRIDING SYSTEM VALUE VALUES (17, 3, 'gizem.kurt@mail.com', '$2a$10$YeciJfqpBoY5ei0L/Mb2lOAuZ1.Ykw1m.4jjq24hXXYNS6bXvmYAW', 'Gizem', 'Kurt', NULL);

ALTER TABLE public.kullanici ENABLE TRIGGER ALL;

--
-- Data for Name: personel; Type: TABLE DATA; Schema: public; Owner: -
--

ALTER TABLE public.personel DISABLE TRIGGER ALL;

INSERT INTO public.personel (kullanici_id, barinak_id, gorev) VALUES (2, 1, 'Sahiplendirme Sorumlusu');
INSERT INTO public.personel (kullanici_id, barinak_id, gorev) VALUES (4, 2, 'Sahiplendirme Sorumlusu');
INSERT INTO public.personel (kullanici_id, barinak_id, gorev) VALUES (5, 3, 'Sahiplendirme Sorumlusu');
INSERT INTO public.personel (kullanici_id, barinak_id, gorev) VALUES (13, 2, 'Veteriner');

ALTER TABLE public.personel ENABLE TRIGGER ALL;

--
-- Data for Name: basvuru; Type: TABLE DATA; Schema: public; Owner: -
--

ALTER TABLE public.basvuru DISABLE TRIGGER ALL;

INSERT INTO public.basvuru (basvuru_id, hayvan_id, kullanici_id, degerlendiren_id, tarih, durum) OVERRIDING SYSTEM VALUE VALUES (1, 1, 6, 2, '2026-09-05 14:30:00', 'Onaylandı');
INSERT INTO public.basvuru (basvuru_id, hayvan_id, kullanici_id, degerlendiren_id, tarih, durum) OVERRIDING SYSTEM VALUE VALUES (2, 1, 7, 2, '2026-09-06 10:15:00', 'Reddedildi');
INSERT INTO public.basvuru (basvuru_id, hayvan_id, kullanici_id, degerlendiren_id, tarih, durum) OVERRIDING SYSTEM VALUE VALUES (5, 3, 9, 2, '2026-10-10 09:20:00', 'Reddedildi');
INSERT INTO public.basvuru (basvuru_id, hayvan_id, kullanici_id, degerlendiren_id, tarih, durum) OVERRIDING SYSTEM VALUE VALUES (6, 7, 10, 4, '2026-08-14 13:00:00', 'Onaylandı');
INSERT INTO public.basvuru (basvuru_id, hayvan_id, kullanici_id, degerlendiren_id, tarih, durum) OVERRIDING SYSTEM VALUE VALUES (7, 8, 11, NULL, '2026-11-25 18:10:00', 'Beklemede');
INSERT INTO public.basvuru (basvuru_id, hayvan_id, kullanici_id, degerlendiren_id, tarih, durum) OVERRIDING SYSTEM VALUE VALUES (8, 10, 7, 4, '2026-10-02 15:40:00', 'Reddedildi');
INSERT INTO public.basvuru (basvuru_id, hayvan_id, kullanici_id, degerlendiren_id, tarih, durum) OVERRIDING SYSTEM VALUE VALUES (9, 13, 8, NULL, '2026-11-26 12:30:00', 'Beklemede');
INSERT INTO public.basvuru (basvuru_id, hayvan_id, kullanici_id, degerlendiren_id, tarih, durum) OVERRIDING SYSTEM VALUE VALUES (10, 13, 9, NULL, '2026-11-27 17:05:00', 'Beklemede');
INSERT INTO public.basvuru (basvuru_id, hayvan_id, kullanici_id, degerlendiren_id, tarih, durum) OVERRIDING SYSTEM VALUE VALUES (11, 14, 9, 5, '2026-07-21 10:00:00', 'Onaylandı');
INSERT INTO public.basvuru (basvuru_id, hayvan_id, kullanici_id, degerlendiren_id, tarih, durum) OVERRIDING SYSTEM VALUE VALUES (3, 2, 6, 2, '2026-11-20 16:45:00', 'Onaylandı');
INSERT INTO public.basvuru (basvuru_id, hayvan_id, kullanici_id, degerlendiren_id, tarih, durum) OVERRIDING SYSTEM VALUE VALUES (4, 2, 8, 2, '2026-11-22 11:00:00', 'Reddedildi');
INSERT INTO public.basvuru (basvuru_id, hayvan_id, kullanici_id, degerlendiren_id, tarih, durum) OVERRIDING SYSTEM VALUE VALUES (13, 10, 6, NULL, '2026-12-05 16:24:20.579689', 'Beklemede');
INSERT INTO public.basvuru (basvuru_id, hayvan_id, kullanici_id, degerlendiren_id, tarih, durum) OVERRIDING SYSTEM VALUE VALUES (14, 9, 6, NULL, '2026-12-06 16:24:50.118128', 'Beklemede');
INSERT INTO public.basvuru (basvuru_id, hayvan_id, kullanici_id, degerlendiren_id, tarih, durum) OVERRIDING SYSTEM VALUE VALUES (15, 3, 6, 2, '2026-12-06 16:29:31.759416', 'Onaylandı');
INSERT INTO public.basvuru (basvuru_id, hayvan_id, kullanici_id, degerlendiren_id, tarih, durum) OVERRIDING SYSTEM VALUE VALUES (29, 15, 6, NULL, '2026-12-27 20:32:26.189581', 'Beklemede');
INSERT INTO public.basvuru (basvuru_id, hayvan_id, kullanici_id, degerlendiren_id, tarih, durum) OVERRIDING SYSTEM VALUE VALUES (30, 12, 6, 2, '2026-12-27 20:32:35.424787', 'Onaylandı');
INSERT INTO public.basvuru (basvuru_id, hayvan_id, kullanici_id, degerlendiren_id, tarih, durum) OVERRIDING SYSTEM VALUE VALUES (31, 4, 6, 2, '2026-12-27 20:44:55.511404', 'Onaylandı');
INSERT INTO public.basvuru (basvuru_id, hayvan_id, kullanici_id, degerlendiren_id, tarih, durum) OVERRIDING SYSTEM VALUE VALUES (32, 4, 11, 2, '2026-12-27 20:46:08.71536', 'Reddedildi');
INSERT INTO public.basvuru (basvuru_id, hayvan_id, kullanici_id, degerlendiren_id, tarih, durum) OVERRIDING SYSTEM VALUE VALUES (33, 3, 6, NULL, '2026-12-28 15:41:57.234898', 'Beklemede');
INSERT INTO public.basvuru (basvuru_id, hayvan_id, kullanici_id, degerlendiren_id, tarih, durum) OVERRIDING SYSTEM VALUE VALUES (34, 3, 11, NULL, '2026-12-28 15:42:55.468122', 'Beklemede');
INSERT INTO public.basvuru (basvuru_id, hayvan_id, kullanici_id, degerlendiren_id, tarih, durum) OVERRIDING SYSTEM VALUE VALUES (35, 2, 16, NULL, '2026-12-28 15:48:58.800443', 'Beklemede');
INSERT INTO public.basvuru (basvuru_id, hayvan_id, kullanici_id, degerlendiren_id, tarih, durum) OVERRIDING SYSTEM VALUE VALUES (36, 2, 17, NULL, '2026-12-28 15:49:40.698113', 'Beklemede');

ALTER TABLE public.basvuru ENABLE TRIGGER ALL;

--
-- Data for Name: hayvan_durum_log; Type: TABLE DATA; Schema: public; Owner: -
--

ALTER TABLE public.hayvan_durum_log DISABLE TRIGGER ALL;

INSERT INTO public.hayvan_durum_log (log_id, hayvan_id, eski_durum, yeni_durum, degisim_zamani) OVERRIDING SYSTEM VALUE VALUES (1, 1, NULL, 'Sahiplendirilebilir', '2026-08-01 09:00:00');
INSERT INTO public.hayvan_durum_log (log_id, hayvan_id, eski_durum, yeni_durum, degisim_zamani) OVERRIDING SYSTEM VALUE VALUES (2, 1, 'Sahiplendirilebilir', 'Başvuruda', '2026-09-05 14:30:00');
INSERT INTO public.hayvan_durum_log (log_id, hayvan_id, eski_durum, yeni_durum, degisim_zamani) OVERRIDING SYSTEM VALUE VALUES (3, 1, 'Başvuruda', 'Sahiplendirildi', '2026-09-08 11:00:00');
INSERT INTO public.hayvan_durum_log (log_id, hayvan_id, eski_durum, yeni_durum, degisim_zamani) OVERRIDING SYSTEM VALUE VALUES (4, 3, NULL, 'Sahiplendirilebilir', '2026-09-10 10:00:00');
INSERT INTO public.hayvan_durum_log (log_id, hayvan_id, eski_durum, yeni_durum, degisim_zamani) OVERRIDING SYSTEM VALUE VALUES (5, 3, 'Sahiplendirilebilir', 'Başvuruda', '2026-10-10 09:20:00');
INSERT INTO public.hayvan_durum_log (log_id, hayvan_id, eski_durum, yeni_durum, degisim_zamani) OVERRIDING SYSTEM VALUE VALUES (6, 3, 'Başvuruda', 'Sahiplendirilebilir', '2026-10-12 16:00:00');
INSERT INTO public.hayvan_durum_log (log_id, hayvan_id, eski_durum, yeni_durum, degisim_zamani) OVERRIDING SYSTEM VALUE VALUES (7, 5, NULL, 'Sahiplendirilebilir', '2026-07-15 09:30:00');
INSERT INTO public.hayvan_durum_log (log_id, hayvan_id, eski_durum, yeni_durum, degisim_zamani) OVERRIDING SYSTEM VALUE VALUES (8, 5, 'Sahiplendirilebilir', 'Tedavide', '2026-11-10 14:00:00');
INSERT INTO public.hayvan_durum_log (log_id, hayvan_id, eski_durum, yeni_durum, degisim_zamani) OVERRIDING SYSTEM VALUE VALUES (9, 14, NULL, 'Sahiplendirilebilir', '2026-05-30 10:00:00');
INSERT INTO public.hayvan_durum_log (log_id, hayvan_id, eski_durum, yeni_durum, degisim_zamani) OVERRIDING SYSTEM VALUE VALUES (10, 14, 'Sahiplendirilebilir', 'Başvuruda', '2026-07-21 10:00:00');
INSERT INTO public.hayvan_durum_log (log_id, hayvan_id, eski_durum, yeni_durum, degisim_zamani) OVERRIDING SYSTEM VALUE VALUES (11, 14, 'Başvuruda', 'Sahiplendirildi', '2026-07-24 15:30:00');
INSERT INTO public.hayvan_durum_log (log_id, hayvan_id, eski_durum, yeni_durum, degisim_zamani) OVERRIDING SYSTEM VALUE VALUES (27, 15, 'Sahiplendirilebilir', 'Başvuruda', '2026-12-27 20:32:26.189581');
INSERT INTO public.hayvan_durum_log (log_id, hayvan_id, eski_durum, yeni_durum, degisim_zamani) OVERRIDING SYSTEM VALUE VALUES (28, 12, 'Sahiplendirilebilir', 'Başvuruda', '2026-12-27 20:32:35.424787');
INSERT INTO public.hayvan_durum_log (log_id, hayvan_id, eski_durum, yeni_durum, degisim_zamani) OVERRIDING SYSTEM VALUE VALUES (29, 12, 'Başvuruda', 'Sahiplendirildi', '2026-12-27 20:33:13.624541');
INSERT INTO public.hayvan_durum_log (log_id, hayvan_id, eski_durum, yeni_durum, degisim_zamani) OVERRIDING SYSTEM VALUE VALUES (30, 4, 'Başvuruda', 'Sahiplendirildi', '2026-12-27 20:46:29.818785');
INSERT INTO public.hayvan_durum_log (log_id, hayvan_id, eski_durum, yeni_durum, degisim_zamani) OVERRIDING SYSTEM VALUE VALUES (31, 3, 'Sahiplendirilebilir', 'Başvuruda', '2026-12-28 15:41:57.234898');

ALTER TABLE public.hayvan_durum_log ENABLE TRIGGER ALL;

--
-- Data for Name: hayvan_foto; Type: TABLE DATA; Schema: public; Owner: -
--

ALTER TABLE public.hayvan_foto DISABLE TRIGGER ALL;

INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (1, 1, '/uploads/hayvanlar/pamuk_1.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (2, 1, '/uploads/hayvanlar/pamuk_2.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (3, 2, '/uploads/hayvanlar/karabas_1.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (4, 2, '/uploads/hayvanlar/karabas_2.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (5, 3, '/uploads/hayvanlar/duman_1.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (6, 4, '/uploads/hayvanlar/minnos_1.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (7, 5, '/uploads/hayvanlar/bal_1.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (8, 6, '/uploads/hayvanlar/sans_1.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (9, 7, '/uploads/hayvanlar/kar_1.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (10, 7, '/uploads/hayvanlar/kar_2.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (11, 8, '/uploads/hayvanlar/fistik_1.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (12, 9, '/uploads/hayvanlar/zeytin_1.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (13, 10, '/uploads/hayvanlar/boncuk_1.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (14, 12, '/uploads/hayvanlar/aslan_1.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (15, 12, '/uploads/hayvanlar/aslan_2.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (16, 13, '/uploads/hayvanlar/lokum_1.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (17, 14, '/uploads/hayvanlar/max_1.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (18, 15, '/uploads/hayvanlar/mirmir_1.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (20, 1, '/uploads/hayvanlar/1_12e413be7cb14c849eeb4f9c2738779e.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (21, 2, '/uploads/hayvanlar/2_802bd1cd6df4453c891c149a216d0076.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (22, 3, '/uploads/hayvanlar/3_bfd4463b63b94426b38a654402b6c4f0.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (23, 3, '/uploads/hayvanlar/3_40cb3c7c4ad848b08e23eaf6d560af1c.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (24, 4, '/uploads/hayvanlar/4_8c457277ea46402689b47c7687ba0107.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (25, 4, '/uploads/hayvanlar/4_a39c083b21844bf896112f38f8e89218.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (26, 5, '/uploads/hayvanlar/5_6702b8d2937345e8819de0c849ab006f.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (27, 5, '/uploads/hayvanlar/5_32ae6f00e25c43fcbc6b70cb8da5574e.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (28, 6, '/uploads/hayvanlar/6_808cb3c268d242839d9209e85a6aba3b.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (29, 6, '/uploads/hayvanlar/6_f65f31dc29ea439aadec1ddf0cf5949c.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (30, 7, '/uploads/hayvanlar/7_c2a999267a8f40ebb4957cbba11d4834.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (31, 8, '/uploads/hayvanlar/8_d22411cc7ce941d3a1f84645e1cb009b.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (32, 8, '/uploads/hayvanlar/8_d97b4874837145aeb84fb9a3f0847b17.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (33, 9, '/uploads/hayvanlar/9_94c24bedf3f54cacaebd37a106b4d32b.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (34, 9, '/uploads/hayvanlar/9_5d8f832da4304e26b9ad6d44317871ea.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (35, 10, '/uploads/hayvanlar/10_3f3a06c3696b456e828637513da1e514.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (36, 10, '/uploads/hayvanlar/10_bf21dbd5afb545f8b4002e62b2f92b5f.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (37, 11, '/uploads/hayvanlar/11_d35fe03197614866a267216d78ddca60.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (38, 11, '/uploads/hayvanlar/11_2a12824c5185448eb38d14a287542a4c.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (39, 11, '/uploads/hayvanlar/11_8a8fa9ab1dfd4855b7486125f1415438.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (40, 12, '/uploads/hayvanlar/12_c68241236db1445ab038b48acb9260c7.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (41, 13, '/uploads/hayvanlar/13_89c10478b423415f9a947bc037bdc857.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (42, 13, '/uploads/hayvanlar/13_5bdc3971426441f5b38314865e2bea07.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (43, 14, '/uploads/hayvanlar/14_ac440879eeae4c4f91197ce591c39169.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (44, 14, '/uploads/hayvanlar/14_3090bdb4d328431ba0b8d068d28109e8.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (45, 15, '/uploads/hayvanlar/15_b69104c9441f42c5b225f04a3ed88a99.jpg');
INSERT INTO public.hayvan_foto (foto_id, hayvan_id, url) OVERRIDING SYSTEM VALUE VALUES (46, 15, '/uploads/hayvanlar/15_73254959eaf94b03a6f06c633ad9878e.jpg');

ALTER TABLE public.hayvan_foto ENABLE TRIGGER ALL;

--
-- Data for Name: saglik_kaydi; Type: TABLE DATA; Schema: public; Owner: -
--

ALTER TABLE public.saglik_kaydi DISABLE TRIGGER ALL;

INSERT INTO public.saglik_kaydi (kayit_id, hayvan_id, tarih, tip, aciklama) OVERRIDING SYSTEM VALUE VALUES (1, 1, '2026-08-02', 'Muayene', 'Barınağa giriş muayenesi, genel durumu iyi');
INSERT INTO public.saglik_kaydi (kayit_id, hayvan_id, tarih, tip, aciklama) OVERRIDING SYSTEM VALUE VALUES (2, 1, '2026-08-05', 'Aşı', 'Karma aşı (FVRCP)');
INSERT INTO public.saglik_kaydi (kayit_id, hayvan_id, tarih, tip, aciklama) OVERRIDING SYSTEM VALUE VALUES (3, 1, '2026-08-20', 'Ameliyat', 'Kısırlaştırma operasyonu');
INSERT INTO public.saglik_kaydi (kayit_id, hayvan_id, tarih, tip, aciklama) OVERRIDING SYSTEM VALUE VALUES (4, 2, '2026-10-01', 'Muayene', 'Giriş muayenesi');
INSERT INTO public.saglik_kaydi (kayit_id, hayvan_id, tarih, tip, aciklama) OVERRIDING SYSTEM VALUE VALUES (5, 2, '2026-10-03', 'Aşı', 'Kuduz aşısı');
INSERT INTO public.saglik_kaydi (kayit_id, hayvan_id, tarih, tip, aciklama) OVERRIDING SYSTEM VALUE VALUES (6, 2, '2026-10-17', 'Aşı', 'Karma aşı (DHPPi)');
INSERT INTO public.saglik_kaydi (kayit_id, hayvan_id, tarih, tip, aciklama) OVERRIDING SYSTEM VALUE VALUES (7, 3, '2026-09-12', 'Aşı', 'Kuduz aşısı');
INSERT INTO public.saglik_kaydi (kayit_id, hayvan_id, tarih, tip, aciklama) OVERRIDING SYSTEM VALUE VALUES (8, 4, '2026-10-25', 'Muayene', 'Yavru kontrolü, parazit tedavisi uygulandı');
INSERT INTO public.saglik_kaydi (kayit_id, hayvan_id, tarih, tip, aciklama) OVERRIDING SYSTEM VALUE VALUES (9, 5, '2026-11-10', 'Muayene', 'Arka sol bacakta topallama');
INSERT INTO public.saglik_kaydi (kayit_id, hayvan_id, tarih, tip, aciklama) OVERRIDING SYSTEM VALUE VALUES (11, 6, '2026-11-02', 'Aşı', 'Kuduz aşısı');
INSERT INTO public.saglik_kaydi (kayit_id, hayvan_id, tarih, tip, aciklama) OVERRIDING SYSTEM VALUE VALUES (12, 7, '2026-06-15', 'Aşı', 'Karma aşı (FVRCP)');
INSERT INTO public.saglik_kaydi (kayit_id, hayvan_id, tarih, tip, aciklama) OVERRIDING SYSTEM VALUE VALUES (13, 7, '2026-07-01', 'Ameliyat', 'Kısırlaştırma operasyonu');
INSERT INTO public.saglik_kaydi (kayit_id, hayvan_id, tarih, tip, aciklama) OVERRIDING SYSTEM VALUE VALUES (14, 8, '2026-09-08', 'Aşı', 'Kuduz aşısı');
INSERT INTO public.saglik_kaydi (kayit_id, hayvan_id, tarih, tip, aciklama) OVERRIDING SYSTEM VALUE VALUES (15, 10, '2026-08-30', 'Muayene', 'Yaşlılık kontrolü, diş taşı temizliği önerildi');
INSERT INTO public.saglik_kaydi (kayit_id, hayvan_id, tarih, tip, aciklama) OVERRIDING SYSTEM VALUE VALUES (16, 11, '2026-11-18', 'Muayene', 'Hapşırma ve göz akıntısı');
INSERT INTO public.saglik_kaydi (kayit_id, hayvan_id, tarih, tip, aciklama) OVERRIDING SYSTEM VALUE VALUES (17, 11, '2026-11-18', 'Tedavi', 'Üst solunum yolu enfeksiyonu, 7 gün antibiyotik');
INSERT INTO public.saglik_kaydi (kayit_id, hayvan_id, tarih, tip, aciklama) OVERRIDING SYSTEM VALUE VALUES (18, 12, '2026-05-04', 'Aşı', 'Kuduz aşısı');
INSERT INTO public.saglik_kaydi (kayit_id, hayvan_id, tarih, tip, aciklama) OVERRIDING SYSTEM VALUE VALUES (19, 13, '2026-10-10', 'Aşı', 'Karma aşı (FVRCP)');
INSERT INTO public.saglik_kaydi (kayit_id, hayvan_id, tarih, tip, aciklama) OVERRIDING SYSTEM VALUE VALUES (20, 14, '2026-06-01', 'Aşı', 'Kuduz aşısı');
INSERT INTO public.saglik_kaydi (kayit_id, hayvan_id, tarih, tip, aciklama) OVERRIDING SYSTEM VALUE VALUES (21, 14, '2026-06-20', 'Ameliyat', 'Kısırlaştırma operasyonu');
INSERT INTO public.saglik_kaydi (kayit_id, hayvan_id, tarih, tip, aciklama) OVERRIDING SYSTEM VALUE VALUES (22, 5, '2026-12-05', 'Aşı', 'kuduz aşısı yapıldı cano');
INSERT INTO public.saglik_kaydi (kayit_id, hayvan_id, tarih, tip, aciklama) OVERRIDING SYSTEM VALUE VALUES (24, 3, '2026-12-06', 'Tedavi', 'isal tedavisi yapıldı');
INSERT INTO public.saglik_kaydi (kayit_id, hayvan_id, tarih, tip, aciklama) OVERRIDING SYSTEM VALUE VALUES (26, 12, '2026-12-27', 'Aşı', 'İç dış parazit');
INSERT INTO public.saglik_kaydi (kayit_id, hayvan_id, tarih, tip, aciklama) OVERRIDING SYSTEM VALUE VALUES (27, 12, '2026-12-27', 'Tedavi', NULL);

ALTER TABLE public.saglik_kaydi ENABLE TRIGGER ALL;

--
-- Name: barinak_barinak_id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public.barinak_barinak_id_seq', 6, true);

--
-- Name: basvuru_basvuru_id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public.basvuru_basvuru_id_seq', 36, true);

--
-- Name: cins_cins_id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public.cins_cins_id_seq', 13, true);

--
-- Name: hayvan_durum_log_log_id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public.hayvan_durum_log_log_id_seq', 32, true);

--
-- Name: hayvan_foto_foto_id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public.hayvan_foto_foto_id_seq', 48, true);

--
-- Name: hayvan_hayvan_id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public.hayvan_hayvan_id_seq', 20, true);

--
-- Name: kullanici_kullanici_id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public.kullanici_kullanici_id_seq', 17, true);

--
-- Name: rol_rol_id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public.rol_rol_id_seq', 3, true);

--
-- Name: saglik_kaydi_kayit_id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public.saglik_kaydi_kayit_id_seq', 27, true);

--
-- Name: tur_tur_id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public.tur_tur_id_seq', 7, true);

--
-- PostgreSQL database dump complete
--

