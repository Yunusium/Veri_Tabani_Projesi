

USE OtelRezervasyon;

DELIMITER $$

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

    SELECT COALESCE(SUM(DATEDIFF(LEAST(r.CikisTarihi, v_bit), GREATEST(r.GirisTarihi, v_bas))), 0)
    INTO v_dolu_gece
    FROM Rezervasyon r
    WHERE r.Durum IN ('onayli', 'tamamlandi')
      AND r.GirisTarihi < v_bit
      AND r.CikisTarihi > v_bas
      AND NOT (
          r.Durum = 'onayli'
          AND r.CikisTarihi <= CURDATE()
          AND NOT EXISTS (SELECT 1 FROM Konaklama k WHERE k.RezervasyonID = r.RezervasyonID)
      );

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

DELIMITER ;
