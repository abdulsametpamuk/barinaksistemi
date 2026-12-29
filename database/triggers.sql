-- =====================================================================
--  Hayvan Barınak Sistemi — Trigger'lar (1–4)
--  Açıklama: database/TRIGGERS.md
--
--  Tekrar çalıştırılabilir: fonksiyonlar CREATE OR REPLACE, trigger'lar
--  önce DROP IF EXISTS ile silinip yeniden oluşturulur.
--  Çalıştırma:
--    psql -U postgres -d BarinakDB -f database/triggers.sql
-- =====================================================================

BEGIN;

-- ---------------------------------------------------------------------
-- 2) Hayvan durum geçmişi
--    hayvan.durum her değiştiğinde (ve yeni hayvan eklendiğinde)
--    hayvan_durum_log tablosuna bir satır yazar.
--    Not: 1, 3 ve 4 numaralı trigger'lar hayvan.durum'u değiştirdiğinde
--    bu trigger da otomatik çalışır (zincirleme).
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_hayvan_durum_logla()
RETURNS trigger
LANGUAGE plpgsql
AS $$
BEGIN
    IF TG_OP = 'INSERT' THEN
        INSERT INTO hayvan_durum_log (hayvan_id, eski_durum, yeni_durum)
        VALUES (NEW.hayvan_id, NULL, NEW.durum);
    ELSIF NEW.durum IS DISTINCT FROM OLD.durum THEN
        INSERT INTO hayvan_durum_log (hayvan_id, eski_durum, yeni_durum)
        VALUES (NEW.hayvan_id, OLD.durum, NEW.durum);
    END IF;
    RETURN NULL;   -- AFTER trigger: dönüş değeri kullanılmaz
END;
$$;

DROP TRIGGER IF EXISTS trg_hayvan_durum_log ON hayvan;
CREATE TRIGGER trg_hayvan_durum_log
AFTER INSERT OR UPDATE OF durum ON hayvan
FOR EACH ROW
EXECUTE FUNCTION fn_hayvan_durum_logla();


-- ---------------------------------------------------------------------
-- 1) Başvuru onaylanınca sahiplendirme
--    basvuru.durum 'Onaylandı' olduğunda:
--      a) hayvan.durum -> 'Sahiplendirildi'
--      b) aynı hayvanın diğer 'Beklemede' başvuruları -> 'Reddedildi'
--         (chk_degerlendiren gereği değerlendiren = onaylayan personel)
--    Sıra önemli: önce hayvan güncellenir; böylece (b)'deki redler
--    4 numaralı trigger'ı tetiklediğinde hayvan zaten 'Sahiplendirildi'
--    olduğu için geri alma yapılmaz.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_basvuru_onaylandi()
RETURNS trigger
LANGUAGE plpgsql
AS $$
BEGIN
    UPDATE hayvan
       SET durum = 'Sahiplendirildi'
     WHERE hayvan_id = NEW.hayvan_id
       AND durum <> 'Sahiplendirildi';

    UPDATE basvuru
       SET durum = 'Reddedildi',
           degerlendiren_id = NEW.degerlendiren_id
     WHERE hayvan_id = NEW.hayvan_id
       AND basvuru_id <> NEW.basvuru_id
       AND durum = 'Beklemede';

    RETURN NULL;
END;
$$;

DROP TRIGGER IF EXISTS trg_basvuru_onaylandi ON basvuru;
CREATE TRIGGER trg_basvuru_onaylandi
AFTER UPDATE OF durum ON basvuru
FOR EACH ROW
WHEN (NEW.durum = 'Onaylandı' AND OLD.durum IS DISTINCT FROM 'Onaylandı')
EXECUTE FUNCTION fn_basvuru_onaylandi();


-- ---------------------------------------------------------------------
-- 3) Yeni başvuru gelince hayvan 'Başvuruda'
--    'Beklemede' bir başvuru eklendiğinde hayvan 'Sahiplendirilebilir'
--    ise durumu 'Başvuruda' yapılır. (Tedavide / Sahiplendirildi olan
--    hayvanın durumuna dokunulmaz.)
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_basvuru_eklendi()
RETURNS trigger
LANGUAGE plpgsql
AS $$
BEGIN
    UPDATE hayvan
       SET durum = 'Başvuruda'
     WHERE hayvan_id = NEW.hayvan_id
       AND durum = 'Sahiplendirilebilir';
    RETURN NULL;
END;
$$;

DROP TRIGGER IF EXISTS trg_basvuru_eklendi ON basvuru;
CREATE TRIGGER trg_basvuru_eklendi
AFTER INSERT ON basvuru
FOR EACH ROW
WHEN (NEW.durum = 'Beklemede')
EXECUTE FUNCTION fn_basvuru_eklendi();


-- ---------------------------------------------------------------------
-- 4) Başvuru iptal / red olunca geri alma
--    'Beklemede' bir başvuru silindiğinde (sahiplenici iptali) veya
--    'Reddedildi' yapıldığında: hayvan 'Başvuruda' ise ve başka
--    bekleyen başvurusu kalmadıysa durumu 'Sahiplendirilebilir' olur.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_basvuru_kapandi()
RETURNS trigger
LANGUAGE plpgsql
AS $$
BEGIN
    IF NOT EXISTS (SELECT 1
                     FROM basvuru
                    WHERE hayvan_id = OLD.hayvan_id
                      AND durum = 'Beklemede'
                      AND basvuru_id <> OLD.basvuru_id) THEN
        UPDATE hayvan
           SET durum = 'Sahiplendirilebilir'
         WHERE hayvan_id = OLD.hayvan_id
           AND durum = 'Başvuruda';
    END IF;
    RETURN NULL;
END;
$$;

DROP TRIGGER IF EXISTS trg_basvuru_iptal ON basvuru;
CREATE TRIGGER trg_basvuru_iptal
AFTER DELETE ON basvuru
FOR EACH ROW
WHEN (OLD.durum = 'Beklemede')
EXECUTE FUNCTION fn_basvuru_kapandi();

DROP TRIGGER IF EXISTS trg_basvuru_reddedildi ON basvuru;
CREATE TRIGGER trg_basvuru_reddedildi
AFTER UPDATE OF durum ON basvuru
FOR EACH ROW
WHEN (NEW.durum = 'Reddedildi' AND OLD.durum = 'Beklemede')
EXECUTE FUNCTION fn_basvuru_kapandi();

COMMIT;
