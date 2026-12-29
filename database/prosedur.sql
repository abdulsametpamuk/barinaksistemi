BEGIN;

CREATE OR REPLACE PROCEDURE sp_basvuru_karar(
    p_basvuru_id  integer,
    p_personel_id integer,
    p_karar       varchar
)
LANGUAGE plpgsql
AS $$
DECLARE
    v_basvuru          basvuru%ROWTYPE;
    v_hayvan           hayvan%ROWTYPE;
    v_personel_barinak integer;
    v_rol              varchar;
BEGIN
    IF p_karar NOT IN ('Onaylandı', 'Reddedildi') THEN
        RAISE EXCEPTION 'Geçersiz karar: "%". Karar "Onaylandı" veya "Reddedildi" olmalı.', p_karar;
    END IF;

    SELECT * INTO v_basvuru FROM basvuru WHERE basvuru_id = p_basvuru_id FOR UPDATE;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'Başvuru bulunamadı (no: %).', p_basvuru_id;
    END IF;
    IF v_basvuru.durum <> 'Beklemede' THEN
        RAISE EXCEPTION 'Bu başvuru zaten değerlendirilmiş (durum: %).', v_basvuru.durum;
    END IF;

    SELECT p.barinak_id, r.ad INTO v_personel_barinak, v_rol
      FROM personel p
      JOIN kullanici k ON k.kullanici_id = p.kullanici_id
      JOIN rol r       ON r.rol_id = k.rol_id
     WHERE p.kullanici_id = p_personel_id;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'Başvuruları yalnızca personel kaydı olan kullanıcılar değerlendirebilir.';
    END IF;

    SELECT * INTO v_hayvan FROM hayvan WHERE hayvan_id = v_basvuru.hayvan_id FOR UPDATE;

    IF v_rol <> 'admin' AND v_hayvan.barinak_id <> v_personel_barinak THEN
        RAISE EXCEPTION 'Sadece kendi barınağınızdaki hayvanların başvurularını değerlendirebilirsiniz.';
    END IF;

    IF p_karar = 'Onaylandı' THEN
        IF v_hayvan.durum = 'Sahiplendirildi' THEN
            RAISE EXCEPTION '% zaten sahiplendirilmiş; başvuru onaylanamaz.', v_hayvan.ad;
        END IF;
        IF EXISTS (SELECT 1 FROM basvuru
                    WHERE hayvan_id = v_basvuru.hayvan_id AND durum = 'Onaylandı') THEN
            RAISE EXCEPTION '% için zaten onaylanmış bir başvuru var.', v_hayvan.ad;
        END IF;
    END IF;

    UPDATE basvuru
       SET durum = p_karar,
           degerlendiren_id = p_personel_id
     WHERE basvuru_id = p_basvuru_id;
END;
$$;

CREATE OR REPLACE PROCEDURE sp_basvuru_olustur(
    p_hayvan_id    integer,
    p_kullanici_id integer,
    INOUT p_basvuru_id integer DEFAULT NULL
)
LANGUAGE plpgsql
AS $$
DECLARE
    v_rol    varchar;
    v_hayvan hayvan%ROWTYPE;
BEGIN
    SELECT r.ad INTO v_rol
      FROM kullanici k JOIN rol r ON r.rol_id = k.rol_id
     WHERE k.kullanici_id = p_kullanici_id;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'Kullanıcı bulunamadı (no: %).', p_kullanici_id;
    END IF;
    IF v_rol <> 'sahiplenici' THEN
        RAISE EXCEPTION 'Başvuruyu yalnızca sahiplenici hesapları yapabilir.';
    END IF;

    SELECT * INTO v_hayvan FROM hayvan WHERE hayvan_id = p_hayvan_id FOR UPDATE;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'Hayvan bulunamadı (no: %).', p_hayvan_id;
    END IF;
    IF v_hayvan.durum NOT IN ('Sahiplendirilebilir', 'Başvuruda') THEN
        RAISE EXCEPTION '% şu an başvuruya açık değil (durum: %).', v_hayvan.ad, v_hayvan.durum;
    END IF;

    IF EXISTS (SELECT 1 FROM basvuru
                WHERE hayvan_id = p_hayvan_id
                  AND kullanici_id = p_kullanici_id
                  AND durum = 'Beklemede') THEN
        RAISE EXCEPTION '% için zaten değerlendirme bekleyen bir başvurunuz var.', v_hayvan.ad;
    END IF;

    INSERT INTO basvuru (hayvan_id, kullanici_id)
    VALUES (p_hayvan_id, p_kullanici_id)
    RETURNING basvuru_id INTO p_basvuru_id;
END;
$$;

DROP FUNCTION IF EXISTS fn_barinak_doluluk(integer);
CREATE FUNCTION fn_barinak_doluluk(p_barinak_id integer DEFAULT NULL)
RETURNS TABLE (
    barinak_id      integer,
    barinak_ad      varchar,
    kapasite        integer,
    barinakta       integer,
    bos_yer         integer,
    tedavide        integer,
    sahiplendirilen integer,
    personel_sayisi integer,
    doluluk_yuzdesi integer
)
LANGUAGE sql
STABLE
AS $$
    SELECT b.barinak_id,
           b.ad,
           b.kapasite,
           h.barinakta,
           GREATEST(b.kapasite - h.barinakta, 0),
           h.tedavide,
           h.sahiplendirilen,
           (SELECT count(*)::int FROM personel p WHERE p.barinak_id = b.barinak_id),
           round(100.0 * h.barinakta / b.kapasite)::int
      FROM barinak b
      CROSS JOIN LATERAL (
            SELECT count(*) FILTER (WHERE x.durum <> 'Sahiplendirildi')::int AS barinakta,
                   count(*) FILTER (WHERE x.durum =  'Tedavide')::int        AS tedavide,
                   count(*) FILTER (WHERE x.durum =  'Sahiplendirildi')::int AS sahiplendirilen
              FROM hayvan x
             WHERE x.barinak_id = b.barinak_id
      ) h
     WHERE p_barinak_id IS NULL OR b.barinak_id = p_barinak_id
     ORDER BY 9 DESC, b.ad;
$$;

CREATE OR REPLACE PROCEDURE sp_hayvan_transfer(
    p_hayvan_id       integer,
    p_yeni_barinak_id integer
)
LANGUAGE plpgsql
AS $$
DECLARE
    v_hayvan   hayvan%ROWTYPE;
    v_hedef    barinak%ROWTYPE;
    v_dolu     integer;
BEGIN
    SELECT * INTO v_hayvan FROM hayvan WHERE hayvan_id = p_hayvan_id FOR UPDATE;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'Hayvan bulunamadı (no: %).', p_hayvan_id;
    END IF;
    IF v_hayvan.durum = 'Sahiplendirildi' THEN
        RAISE EXCEPTION '% sahiplendirilmiş; transfer edilemez.', v_hayvan.ad;
    END IF;
    IF EXISTS (SELECT 1 FROM basvuru
                WHERE hayvan_id = p_hayvan_id AND durum = 'Beklemede') THEN
        RAISE EXCEPTION '% için değerlendirme bekleyen başvuru var; önce başvurular sonuçlandırılmalı.', v_hayvan.ad;
    END IF;

    SELECT * INTO v_hedef FROM barinak WHERE barinak_id = p_yeni_barinak_id FOR UPDATE;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'Hedef barınak bulunamadı (no: %).', p_yeni_barinak_id;
    END IF;
    IF v_hayvan.barinak_id = p_yeni_barinak_id THEN
        RAISE EXCEPTION '% zaten bu barınakta (%).', v_hayvan.ad, v_hedef.ad;
    END IF;

    SELECT count(*) INTO v_dolu
      FROM hayvan
     WHERE barinak_id = p_yeni_barinak_id AND durum <> 'Sahiplendirildi';
    IF v_dolu >= v_hedef.kapasite THEN
        RAISE EXCEPTION '% dolu (% / %); transfer yapılamaz.', v_hedef.ad, v_dolu, v_hedef.kapasite;
    END IF;

    UPDATE hayvan SET barinak_id = p_yeni_barinak_id WHERE hayvan_id = p_hayvan_id;
END;
$$;

COMMIT;
