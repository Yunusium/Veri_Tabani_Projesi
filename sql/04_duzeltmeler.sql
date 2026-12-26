
USE OtelRezervasyon;

DELIMITER $$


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


CREATE OR REPLACE VIEW v_bugun_giris_cikis AS
SELECT 'giris' AS Islem, r.RezervasyonID, CONCAT(m.Ad, ' ', m.Soyad) AS Misafir,
       o.OdaNo, r.GirisTarihi AS Tarih
FROM Rezervasyon r
JOIN Misafir m ON m.MisafirID = r.MisafirID
JOIN Oda o ON o.OdaID = r.OdaID
LEFT JOIN Konaklama k ON k.RezervasyonID = r.RezervasyonID
WHERE r.GirisTarihi = CURDATE()
  AND r.Durum IN ('beklemede', 'onayli')
  AND k.KonaklamaID IS NULL
UNION ALL
SELECT 'cikis', r.RezervasyonID, CONCAT(m.Ad, ' ', m.Soyad),
       o.OdaNo, r.CikisTarihi
FROM Rezervasyon r
JOIN Misafir m ON m.MisafirID = r.MisafirID
JOIN Oda o ON o.OdaID = r.OdaID
JOIN Konaklama k ON k.RezervasyonID = r.RezervasyonID
WHERE r.CikisTarihi = CURDATE()
  AND k.GercekCikis IS NULL$$


DROP TRIGGER IF EXISTS trg_personel_rol_esitle$$
CREATE TRIGGER trg_personel_rol_esitle
AFTER UPDATE ON Personel
FOR EACH ROW
BEGIN
    IF OLD.Gorev <> NEW.Gorev THEN
        UPDATE Kullanici SET Rol = NEW.Gorev WHERE PersonelID = NEW.PersonelID;
    END IF;
END$$

DELIMITER ;
