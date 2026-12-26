
USE OtelRezervasyon;

SET SESSION cte_max_recursion_depth = 200000;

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

ANALYZE TABLE RezervasyonTest;

SELECT COUNT(*) AS ToplamSatir FROM RezervasyonTest;


CREATE INDEX idx_test_oda_tarih ON RezervasyonTest (OdaID, GirisTarihi, CikisTarihi);

CREATE INDEX idx_test_tarih ON RezervasyonTest (GirisTarihi, CikisTarihi);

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



CREATE INDEX idx_test_oda_tarih ON RezervasyonTest (OdaID, GirisTarihi, CikisTarihi);
CREATE INDEX idx_test_tarih ON RezervasyonTest (GirisTarihi, CikisTarihi);

ANALYZE TABLE RezervasyonTest;


SHOW INDEX FROM RezervasyonTest;

