-- Otel Rezervasyon ve Konaklama Yönetim Sistemi
-- 03_nesneler.sql : trigger, stored procedure, view, transaction ve indeksler
-- Önce 01_tablolar.sql ve 02_ornek_veri.sql çalıştırılmış olmalı.
-- Bu dosya tek seferde çalıştırılabilir (MySQL Workbench DELIMITER'ı kendisi yönetir).

USE OtelRezervasyon;

DELIMITER $$

-- ============================================================
-- 1. TRIGGER GRUBU
-- ============================================================

-- 1a. Çakışan rezervasyonu engelle (yeni kayıt)
DROP TRIGGER IF EXISTS trg_rezervasyon_cakisma_ekle$$
CREATE TRIGGER trg_rezervasyon_cakisma_ekle
BEFORE INSERT ON Rezervasyon
FOR EACH ROW
BEGIN
    IF NEW.Durum <> 'iptal' AND EXISTS (
        SELECT 1
        FROM Rezervasyon r
        WHERE r.OdaID = NEW.OdaID
          AND r.Durum <> 'iptal'
          AND r.GirisTarihi < NEW.CikisTarihi
          AND r.CikisTarihi > NEW.GirisTarihi
    ) THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'Bu oda secilen tarihlerde zaten rezerve edilmis.';
    END IF;
END$$

-- 1b. Çakışan rezervasyonu engelle (güncelleme: tarih, oda veya durum değişirse)
DROP TRIGGER IF EXISTS trg_rezervasyon_cakisma_guncelle$$
CREATE TRIGGER trg_rezervasyon_cakisma_guncelle
BEFORE UPDATE ON Rezervasyon
FOR EACH ROW
BEGIN
    IF NEW.Durum <> 'iptal' AND EXISTS (
        SELECT 1
        FROM Rezervasyon r
        WHERE r.OdaID = NEW.OdaID
          AND r.RezervasyonID <> NEW.RezervasyonID
          AND r.Durum <> 'iptal'
          AND r.GirisTarihi < NEW.CikisTarihi
          AND r.CikisTarihi > NEW.GirisTarihi
    ) THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'Bu oda secilen tarihlerde zaten rezerve edilmis.';
    END IF;
END$$

-- 2a. Check-in yapılınca oda "dolu" olur
DROP TRIGGER IF EXISTS trg_konaklama_checkin$$
CREATE TRIGGER trg_konaklama_checkin
AFTER INSERT ON Konaklama
FOR EACH ROW
BEGIN
    UPDATE Oda
    SET Durum = 'dolu'
    WHERE OdaID = (SELECT r.OdaID FROM Rezervasyon r WHERE r.RezervasyonID = NEW.RezervasyonID);
END$$

-- 2b. Check-out yapılınca oda "temizlikte" olur
DROP TRIGGER IF EXISTS trg_konaklama_checkout$$
CREATE TRIGGER trg_konaklama_checkout
AFTER UPDATE ON Konaklama
FOR EACH ROW
BEGIN
    IF OLD.GercekCikis IS NULL AND NEW.GercekCikis IS NOT NULL THEN
        UPDATE Oda
        SET Durum = 'temizlikte'
        WHERE OdaID = (SELECT r.OdaID FROM Rezervasyon r WHERE r.RezervasyonID = NEW.RezervasyonID);
    END IF;
END$$

-- 3. Rezervasyon ve ödeme değişikliklerini IslemLog'a yaz
DROP TRIGGER IF EXISTS trg_log_rezervasyon_ekle$$
CREATE TRIGGER trg_log_rezervasyon_ekle
AFTER INSERT ON Rezervasyon
FOR EACH ROW
BEGIN
    INSERT INTO IslemLog (TabloAdi, IslemTuru, KayitID, EskiDeger, YeniDeger, IslemZamani)
    VALUES ('Rezervasyon', 'INSERT', NEW.RezervasyonID, NULL,
            CONCAT('OdaID=', NEW.OdaID, '; Giris=', NEW.GirisTarihi, '; Cikis=', NEW.CikisTarihi, '; Durum=', NEW.Durum),
            NOW());
END$$

DROP TRIGGER IF EXISTS trg_log_rezervasyon_guncelle$$
CREATE TRIGGER trg_log_rezervasyon_guncelle
AFTER UPDATE ON Rezervasyon
FOR EACH ROW
BEGIN
    INSERT INTO IslemLog (TabloAdi, IslemTuru, KayitID, EskiDeger, YeniDeger, IslemZamani)
    VALUES ('Rezervasyon', 'UPDATE', NEW.RezervasyonID,
            CONCAT('OdaID=', OLD.OdaID, '; Giris=', OLD.GirisTarihi, '; Cikis=', OLD.CikisTarihi, '; Durum=', OLD.Durum),
            CONCAT('OdaID=', NEW.OdaID, '; Giris=', NEW.GirisTarihi, '; Cikis=', NEW.CikisTarihi, '; Durum=', NEW.Durum),
            NOW());
END$$

DROP TRIGGER IF EXISTS trg_log_rezervasyon_sil$$
CREATE TRIGGER trg_log_rezervasyon_sil
AFTER DELETE ON Rezervasyon
FOR EACH ROW
BEGIN
    INSERT INTO IslemLog (TabloAdi, IslemTuru, KayitID, EskiDeger, YeniDeger, IslemZamani)
    VALUES ('Rezervasyon', 'DELETE', OLD.RezervasyonID,
            CONCAT('OdaID=', OLD.OdaID, '; Giris=', OLD.GirisTarihi, '; Cikis=', OLD.CikisTarihi, '; Durum=', OLD.Durum),
            NULL, NOW());
END$$

DROP TRIGGER IF EXISTS trg_log_odeme_ekle$$
CREATE TRIGGER trg_log_odeme_ekle
AFTER INSERT ON Odeme
FOR EACH ROW
BEGIN
    INSERT INTO IslemLog (TabloAdi, IslemTuru, KayitID, EskiDeger, YeniDeger, IslemZamani)
    VALUES ('Odeme', 'INSERT', NEW.OdemeID, NULL,
            CONCAT('KonaklamaID=', NEW.KonaklamaID, '; Tutar=', NEW.Tutar, '; Tur=', NEW.OdemeTuru),
            NOW());
END$$

DROP TRIGGER IF EXISTS trg_log_odeme_guncelle$$
CREATE TRIGGER trg_log_odeme_guncelle
AFTER UPDATE ON Odeme
FOR EACH ROW
BEGIN
    INSERT INTO IslemLog (TabloAdi, IslemTuru, KayitID, EskiDeger, YeniDeger, IslemZamani)
    VALUES ('Odeme', 'UPDATE', NEW.OdemeID,
            CONCAT('KonaklamaID=', OLD.KonaklamaID, '; Tutar=', OLD.Tutar, '; Tur=', OLD.OdemeTuru),
            CONCAT('KonaklamaID=', NEW.KonaklamaID, '; Tutar=', NEW.Tutar, '; Tur=', NEW.OdemeTuru),
            NOW());
END$$

DROP TRIGGER IF EXISTS trg_log_odeme_sil$$
CREATE TRIGGER trg_log_odeme_sil
AFTER DELETE ON Odeme
FOR EACH ROW
BEGIN
    INSERT INTO IslemLog (TabloAdi, IslemTuru, KayitID, EskiDeger, YeniDeger, IslemZamani)
    VALUES ('Odeme', 'DELETE', OLD.OdemeID,
            CONCAT('KonaklamaID=', OLD.KonaklamaID, '; Tutar=', OLD.Tutar, '; Tur=', OLD.OdemeTuru),
            NULL, NOW());
END$$


-- ============================================================
-- 2. STORED PROCEDURE GRUBU
-- ============================================================

-- 2a. Verilen tarih aralığı ve oda tipi (0/NULL ise tüm tipler) için boş odaları listele
DROP PROCEDURE IF EXISTS sp_bos_odalar$$
CREATE PROCEDURE sp_bos_odalar(IN p_giris DATE, IN p_cikis DATE, IN p_oda_tipi_id INT)
BEGIN
    IF p_cikis <= p_giris THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'Cikis tarihi giris tarihinden sonra olmali.';
    END IF;

    SELECT o.OdaID, o.OdaNo, o.Kat, t.OdaTipiID, t.TipAdi, t.Kapasite, t.TemelFiyat
    FROM Oda o
    JOIN OdaTipi t ON t.OdaTipiID = o.OdaTipiID
    WHERE (p_oda_tipi_id IS NULL OR p_oda_tipi_id = 0 OR o.OdaTipiID = p_oda_tipi_id)
      AND o.Durum <> 'bakimda'
      AND NOT EXISTS (
          SELECT 1
          FROM Rezervasyon r
          WHERE r.OdaID = o.OdaID
            AND r.Durum <> 'iptal'
            AND r.GirisTarihi < p_cikis
            AND r.CikisTarihi > p_giris
      )
    ORDER BY o.OdaNo;
END$$

-- 2b. Bir konaklamanın toplam tutarı = her gece için sezon fiyatı + ek hizmetler
--     Sezon fiyatı yoksa oda tipinin temel fiyatı kullanılır.
DROP PROCEDURE IF EXISTS sp_konaklama_tutari$$
CREATE PROCEDURE sp_konaklama_tutari(IN p_konaklama_id INT, OUT p_toplam DECIMAL(10,2))
BEGIN
    DECLARE v_gece DECIMAL(10,2) DEFAULT 0;
    DECLARE v_hizmet DECIMAL(10,2) DEFAULT 0;

    -- Konaklanan her gece (giriş dahil, çıkış hariç) için bir satır üretir
    WITH RECURSIVE geceler (rez_id, tarih, cikis) AS (
        SELECT r.RezervasyonID, r.GirisTarihi, r.CikisTarihi
        FROM Konaklama k
        JOIN Rezervasyon r ON r.RezervasyonID = k.RezervasyonID
        WHERE k.KonaklamaID = p_konaklama_id
        UNION ALL
        SELECT rez_id, tarih + INTERVAL 1 DAY, cikis
        FROM geceler
        WHERE tarih + INTERVAL 1 DAY < cikis
    )
    SELECT COALESCE(SUM(COALESCE(s.GecelikFiyat, t.TemelFiyat)), 0)
    INTO v_gece
    FROM geceler g
    JOIN Rezervasyon r ON r.RezervasyonID = g.rez_id
    JOIN Oda o ON o.OdaID = r.OdaID
    JOIN OdaTipi t ON t.OdaTipiID = o.OdaTipiID
    LEFT JOIN SezonFiyati s
           ON s.OdaTipiID = t.OdaTipiID
          AND g.tarih BETWEEN s.BaslangicTarihi AND s.BitisTarihi;

    SELECT COALESCE(SUM(kh.Adet * e.BirimFiyat), 0)
    INTO v_hizmet
    FROM KonaklamaHizmeti kh
    JOIN EkHizmet e ON e.EkHizmetID = kh.EkHizmetID
    WHERE kh.KonaklamaID = p_konaklama_id;

    SET p_toplam = v_gece + v_hizmet;
END$$

-- 2c. Aylık doluluk oranı ve gelir raporu
DROP PROCEDURE IF EXISTS sp_aylik_rapor$$
CREATE PROCEDURE sp_aylik_rapor(IN p_yil INT, IN p_ay INT)
BEGIN
    DECLARE v_bas DATE;
    DECLARE v_bit DATE;
    DECLARE v_dolu_gece INT DEFAULT 0;
    DECLARE v_oda_sayisi INT DEFAULT 0;
    DECLARE v_gelir DECIMAL(12,2) DEFAULT 0;
    DECLARE v_kapasite INT DEFAULT 0;

    SET v_bas = STR_TO_DATE(CONCAT(p_yil, '-', LPAD(p_ay, 2, '0'), '-01'), '%Y-%m-%d');
    SET v_bit = DATE_ADD(LAST_DAY(v_bas), INTERVAL 1 DAY);

    -- Ayın içinde kalan dolu geceler (onaylı ve tamamlanmış rezervasyonlar)
    SELECT COALESCE(SUM(DATEDIFF(LEAST(r.CikisTarihi, v_bit), GREATEST(r.GirisTarihi, v_bas))), 0)
    INTO v_dolu_gece
    FROM Rezervasyon r
    WHERE r.Durum IN ('onayli', 'tamamlandi')
      AND r.GirisTarihi < v_bit
      AND r.CikisTarihi > v_bas;

    SELECT COUNT(*) INTO v_oda_sayisi FROM Oda;
    SET v_kapasite = v_oda_sayisi * DAY(LAST_DAY(v_bas));

    SELECT COALESCE(SUM(Tutar), 0)
    INTO v_gelir
    FROM Odeme
    WHERE OdemeTarihi >= v_bas AND OdemeTarihi < v_bit;

    SELECT p_yil AS Yil,
           p_ay AS Ay,
           v_dolu_gece AS DoluGece,
           v_kapasite AS KapasiteGece,
           IF(v_kapasite > 0, ROUND(v_dolu_gece / v_kapasite * 100, 2), 0.00) AS DolulukOrani,
           v_gelir AS Gelir;
END$$


-- ============================================================
-- 3. CHECK-OUT TRANSACTION
-- ============================================================
-- Konaklamayı kapatır, kalan tutarı ödeme olarak kaydeder, rezervasyonu tamamlar.
-- Oda durumu (temizlikte) trg_konaklama_checkout tetikleyicisi tarafından aynı
-- transaction içinde güncellenir. Herhangi bir adım hata verirse ROLLBACK yapılır.
DROP PROCEDURE IF EXISTS sp_checkout$$
CREATE PROCEDURE sp_checkout(IN p_rezervasyon_id INT, IN p_odeme_turu VARCHAR(10))
BEGIN
    DECLARE v_konaklama_id INT DEFAULT NULL;
    DECLARE v_toplam DECIMAL(10,2) DEFAULT 0;
    DECLARE v_odenen DECIMAL(10,2) DEFAULT 0;
    DECLARE v_kalan DECIMAL(10,2) DEFAULT 0;

    DECLARE EXIT HANDLER FOR SQLEXCEPTION
    BEGIN
        ROLLBACK;
        RESIGNAL;
    END;

    START TRANSACTION;

    SELECT KonaklamaID
    INTO v_konaklama_id
    FROM Konaklama
    WHERE RezervasyonID = p_rezervasyon_id
      AND GercekCikis IS NULL
    FOR UPDATE;

    IF v_konaklama_id IS NULL THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'Bu rezervasyon icin acik bir konaklama bulunamadi.';
    END IF;

    CALL sp_konaklama_tutari(v_konaklama_id, v_toplam);

    SELECT COALESCE(SUM(Tutar), 0)
    INTO v_odenen
    FROM Odeme
    WHERE KonaklamaID = v_konaklama_id;

    SET v_kalan = v_toplam - v_odenen;

    UPDATE Konaklama
    SET GercekCikis = GREATEST(NOW(), DATE_ADD(GercekGiris, INTERVAL 1 SECOND))
    WHERE KonaklamaID = v_konaklama_id;

    IF v_kalan > 0 THEN
        INSERT INTO Odeme (KonaklamaID, Tutar, OdemeTuru, OdemeTarihi)
        VALUES (v_konaklama_id, v_kalan, p_odeme_turu, NOW());
    ELSEIF p_odeme_turu NOT IN ('nakit', 'kart') THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'Gecersiz odeme turu.';
    END IF;

    UPDATE Rezervasyon
    SET Durum = 'tamamlandi'
    WHERE RezervasyonID = p_rezervasyon_id;

    COMMIT;
END$$

DELIMITER ;


-- ============================================================
-- 4. VIEW'LAR
-- ============================================================

-- 4a. Bugün giriş ve çıkış yapacak misafirler
CREATE OR REPLACE VIEW v_bugun_giris_cikis AS
SELECT 'giris' AS Islem, r.RezervasyonID, CONCAT(m.Ad, ' ', m.Soyad) AS Misafir,
       o.OdaNo, r.GirisTarihi AS Tarih
FROM Rezervasyon r
JOIN Misafir m ON m.MisafirID = r.MisafirID
JOIN Oda o ON o.OdaID = r.OdaID
WHERE r.GirisTarihi = CURDATE()
  AND r.Durum IN ('beklemede', 'onayli')
UNION ALL
SELECT 'cikis', r.RezervasyonID, CONCAT(m.Ad, ' ', m.Soyad),
       o.OdaNo, r.CikisTarihi
FROM Rezervasyon r
JOIN Misafir m ON m.MisafirID = r.MisafirID
JOIN Oda o ON o.OdaID = r.OdaID
WHERE r.CikisTarihi = CURDATE()
  AND r.Durum = 'onayli';

-- 4b. Oda bazında güncel durum ve son temizlik tarihi
CREATE OR REPLACE VIEW v_oda_durumu AS
SELECT o.OdaID, o.OdaNo, o.Kat, t.TipAdi, o.Durum,
       (SELECT MAX(tk.Tarih) FROM TemizlikKaydi tk WHERE tk.OdaID = o.OdaID) AS SonTemizlik
FROM Oda o
JOIN OdaTipi t ON t.OdaTipiID = o.OdaTipiID;


-- ============================================================
-- 5. İNDEKSLER
-- ============================================================
-- Oda numarası (Oda.OdaNo) ve misafir e-postası (Misafir.Eposta) UNIQUE
-- olduğu için zaten indeksli. Tarih sorguları için ek indeksler:
-- Bu dosya bir kez çalıştırılmalı (aynı isimle tekrar çalışmaz).
CREATE INDEX idx_rezervasyon_tarih ON Rezervasyon (GirisTarihi, CikisTarihi);
CREATE INDEX idx_rezervasyon_oda_tarih ON Rezervasyon (OdaID, GirisTarihi, CikisTarihi);


-- ============================================================
-- 6. TEST SORGULARI (çalıştırmak için başındaki -- işaretlerini kaldırın)
-- ============================================================
-- CALL sp_bos_odalar('2026-12-10', '2026-12-13', 1);
-- CALL sp_konaklama_tutari(1, @t); SELECT @t;
-- CALL sp_aylik_rapor(2026, 8);
-- SELECT * FROM v_bugun_giris_cikis;
-- SELECT * FROM v_oda_durumu;
--
-- Çakışma testi (hata vermeli):
-- INSERT INTO Rezervasyon (MisafirID, OdaID, GirisTarihi, CikisTarihi, KisiSayisi, Durum)
-- VALUES (1, 1, '2026-08-01', '2026-08-03', 1, 'onayli');
--
-- Başarısız check-out testi (ROLLBACK, geçersiz ödeme türü CHECK'e takılır):
-- CALL sp_checkout(<açık bir konaklamanın RezervasyonID'si>, 'bitcoin');
