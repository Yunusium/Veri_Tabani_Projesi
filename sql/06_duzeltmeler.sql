

USE OtelRezervasyon;

DELIMITER $$


DROP TRIGGER IF EXISTS trg_personel_gorev_kontrol$$
CREATE TRIGGER trg_personel_gorev_kontrol
BEFORE UPDATE ON Personel
FOR EACH ROW
BEGIN
    IF OLD.Gorev <> NEW.Gorev
       AND NEW.Gorev NOT IN ('resepsiyon', 'yonetici')
       AND EXISTS (SELECT 1 FROM Kullanici k WHERE k.PersonelID = OLD.PersonelID) THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'Giris hesabi olan personelin gorevi yalnizca resepsiyon veya yonetici olabilir.';
    END IF;
END$$


DROP TRIGGER IF EXISTS trg_personel_hesap_sil$$
CREATE TRIGGER trg_personel_hesap_sil
BEFORE DELETE ON Personel
FOR EACH ROW
BEGIN
    DELETE FROM Kullanici WHERE PersonelID = OLD.PersonelID;
END$$


DROP TRIGGER IF EXISTS trg_sezon_cakisma_ekle$$
CREATE TRIGGER trg_sezon_cakisma_ekle
BEFORE INSERT ON SezonFiyati
FOR EACH ROW
BEGIN
    IF EXISTS (
        SELECT 1 FROM SezonFiyati s
        WHERE s.OdaTipiID = NEW.OdaTipiID
          AND s.BaslangicTarihi <= NEW.BitisTarihi
          AND s.BitisTarihi >= NEW.BaslangicTarihi
    ) THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'Bu oda tipi icin secilen tarih araligi baska bir sezon fiyatiyla cakisiyor.';
    END IF;
END$$

DROP TRIGGER IF EXISTS trg_sezon_cakisma_guncelle$$
CREATE TRIGGER trg_sezon_cakisma_guncelle
BEFORE UPDATE ON SezonFiyati
FOR EACH ROW
BEGIN
    IF EXISTS (
        SELECT 1 FROM SezonFiyati s
        WHERE s.OdaTipiID = NEW.OdaTipiID
          AND s.SezonFiyatiID <> NEW.SezonFiyatiID
          AND s.BaslangicTarihi <= NEW.BitisTarihi
          AND s.BitisTarihi >= NEW.BaslangicTarihi
    ) THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'Bu oda tipi icin secilen tarih araligi baska bir sezon fiyatiyla cakisiyor.';
    END IF;
END$$

DELIMITER ;
