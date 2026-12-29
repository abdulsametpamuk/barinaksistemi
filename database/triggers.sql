BEGIN;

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
    RETURN NULL;
END;
$$;

DROP TRIGGER IF EXISTS trg_hayvan_durum_log ON hayvan;
CREATE TRIGGER trg_hayvan_durum_log
AFTER INSERT OR UPDATE OF durum ON hayvan
FOR EACH ROW
EXECUTE FUNCTION fn_hayvan_durum_logla();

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
