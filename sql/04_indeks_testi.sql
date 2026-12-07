-- Otel Rezervasyon ve Konaklama Yönetim Sistemi
-- 04_indeks_testi.sql : indeksli ve indekssiz sorgu süre karşılaştırması
--
-- Örnek veri yalnızca 200 satır olduğu için MySQL indeks olmadan da hızlı tarar,
-- fark görünmez. Bu yüzden test, ana tablolara dokunmadan 200.000 satırlık ayrı
-- bir tabloda (RezervasyonTest) yapılıyor. Trigger ve FK yok.
--
-- Süreler EXPLAIN ANALYZE çıktısındaki "actual time" değerinden okunur.

USE OtelRezervasyon;

SET SESSION cte_max_recursion_depth = 200000;

-- ============================================================
-- 1. TEST TABLOSU VE VERİSİ
-- ============================================================
DROP TABLE IF EXISTS RezervasyonTest;
CREATE TABLE RezervasyonTest (
    Id          INT AUTO_INCREMENT PRIMARY KEY,
    OdaID       INT         NOT NULL,
    GirisTarihi DATE        NOT NULL,
    CikisTarihi DATE        NOT NULL,
    Durum       VARCHAR(20) NOT NULL
) ENGINE=InnoDB;

INSERT INTO RezervasyonTest (OdaID, GirisTarihi, CikisTarihi, Durum)
WITH RECURSIVE seq (n) AS (
    SELECT 1
    UNION ALL
    SELECT n + 1 FROM seq WHERE n < 200000
)
SELECT
    (n MOD 20) + 1,
    DATE_ADD('2024-01-01', INTERVAL ((n * 37) MOD 1800) DAY),
    DATE_ADD('2024-01-01', INTERVAL ((n * 37) MOD 1800) + 1 + (n MOD 5) DAY),
    'onayli'
FROM seq;

-- İstatistikleri güncelle ki optimizer doğru plan seçsin
ANALYZE TABLE RezervasyonTest;

SELECT COUNT(*) AS ToplamSatir FROM RezervasyonTest;


-- ============================================================
-- 2. İNDEKSLİ DURUM
-- ============================================================
-- Tarih aralığı ve oda sorgusu için bileşik indeks
CREATE INDEX idx_test_oda_tarih ON RezervasyonTest (OdaID, GirisTarihi, CikisTarihi);
-- Yalnızca tarihe göre arama için indeks
CREATE INDEX idx_test_tarih ON RezervasyonTest (GirisTarihi, CikisTarihi);

ANALYZE TABLE RezervasyonTest;

-- Sorgu A: Bir odanın belirli tarih aralığında çakışan rezervasyonları (trigger'ın yaptığı kontrol)
EXPLAIN ANALYZE
SELECT COUNT(*)
FROM RezervasyonTest
WHERE OdaID = 5
  AND GirisTarihi < '2025-06-10'
  AND CikisTarihi > '2025-06-01';

-- Sorgu B: Belirli bir ayda giriş yapan tüm rezervasyonlar
EXPLAIN ANALYZE
SELECT COUNT(*)
FROM RezervasyonTest
WHERE GirisTarihi BETWEEN '2025-01-01' AND '2025-01-31';


-- ============================================================
-- 3. İNDEKSSİZ DURUM
-- ============================================================
-- Aynı sorguları indeks olmadan çalıştırıyoruz.
-- Yalnızca RezervasyonTest üzerindeki indeksler kaldırılır.
DROP INDEX idx_test_oda_tarih ON RezervasyonTest;
DROP INDEX idx_test_tarih ON RezervasyonTest;

ANALYZE TABLE RezervasyonTest;

EXPLAIN ANALYZE
SELECT COUNT(*)
FROM RezervasyonTest
WHERE OdaID = 5
  AND GirisTarihi < '2025-06-10'
  AND CikisTarihi > '2025-06-01';

EXPLAIN ANALYZE
SELECT COUNT(*)
FROM RezervasyonTest
WHERE GirisTarihi BETWEEN '2025-01-01' AND '2025-01-31';


-- ============================================================
-- 4. İNDEKSLERİ GERİ EKLE
-- ============================================================
CREATE INDEX idx_test_oda_tarih ON RezervasyonTest (OdaID, GirisTarihi, CikisTarihi);
CREATE INDEX idx_test_tarih ON RezervasyonTest (GirisTarihi, CikisTarihi);

ANALYZE TABLE RezervasyonTest;

-- Kontrol: indeksler geri geldi mi?
SHOW INDEX FROM RezervasyonTest;

-- ============================================================
-- 5. TEMİZLİK (raporu yazdıktan sonra çalıştırabilirsiniz)
-- ============================================================
-- DROP TABLE IF EXISTS RezervasyonTest;
