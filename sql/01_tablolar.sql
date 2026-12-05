 CHECK içinde geçen sütunlarda bu eylemleri kabul etmiyor.

DROP DATABASE IF EXISTS OtelRezervasyon;
CREATE DATABASE OtelRezervasyon
    CHARACTER SET utf8mb4
    COLLATE utf8mb4_unicode_ci;
USE OtelRezervasyon;



CREATE TABLE OdaTipi (
    OdaTipiID   INT AUTO_INCREMENT PRIMARY KEY,
    TipAdi      VARCHAR(30)    NOT NULL,          
    Kapasite    INT            NOT NULL,
    Aciklama    VARCHAR(255),
    TemelFiyat  DECIMAL(10,2)  NOT NULL,
    CONSTRAINT uq_odatipi_tipadi   UNIQUE (TipAdi),
    CONSTRAINT chk_odatipi_kapasite CHECK (Kapasite > 0),
    CONSTRAINT chk_odatipi_fiyat    CHECK (TemelFiyat >= 0)
) ENGINE=InnoDB;

CREATE TABLE Oda (
    OdaID      INT AUTO_INCREMENT PRIMARY KEY,
    OdaTipiID  INT          NOT NULL,
    OdaNo      VARCHAR(10)  NOT NULL,
    Kat        INT          NOT NULL,
    Durum      VARCHAR(20)  NOT NULL DEFAULT 'bos',
    CONSTRAINT uq_oda_odano UNIQUE (OdaNo),
    CONSTRAINT fk_oda_odatipi FOREIGN KEY (OdaTipiID) REFERENCES OdaTipi (OdaTipiID),
    CONSTRAINT chk_oda_durum CHECK (Durum IN ('bos', 'dolu', 'temizlikte', 'bakimda'))
) ENGINE=InnoDB;


CREATE TABLE SezonFiyati (
    SezonFiyatiID    INT AUTO_INCREMENT PRIMARY KEY,
    OdaTipiID        INT           NOT NULL,
    BaslangicTarihi  DATE          NOT NULL,
    BitisTarihi      DATE          NOT NULL,
    GecelikFiyat     DECIMAL(10,2) NOT NULL,
    CONSTRAINT fk_sezonfiyati_odatipi FOREIGN KEY (OdaTipiID) REFERENCES OdaTipi (OdaTipiID),
    CONSTRAINT chk_sezonfiyati_tarih CHECK (BitisTarihi >= BaslangicTarihi),
    CONSTRAINT chk_sezonfiyati_fiyat CHECK (GecelikFiyat > 0)
) ENGINE=InnoDB;




CREATE TABLE Misafir (
    MisafirID    INT AUTO_INCREMENT PRIMARY KEY,
    Ad           VARCHAR(50)  NOT NULL,
    Soyad        VARCHAR(50)  NOT NULL,
    KimlikNo     VARCHAR(20)  NOT NULL,           
    Telefon      VARCHAR(20),
    Eposta       VARCHAR(100) NOT NULL,
    DogumTarihi  DATE,
    CONSTRAINT uq_misafir_kimlikno UNIQUE (KimlikNo),
    CONSTRAINT uq_misafir_eposta   UNIQUE (Eposta)
) ENGINE=InnoDB;

CREATE TABLE Personel (
    PersonelID        INT AUTO_INCREMENT PRIMARY KEY,
    Ad                VARCHAR(50) NOT NULL,
    Soyad             VARCHAR(50) NOT NULL,
    Gorev             VARCHAR(20) NOT NULL,
    IseGirisTarihi    DATE        NOT NULL,
    CONSTRAINT chk_personel_gorev CHECK (Gorev IN ('resepsiyon', 'kat_gorevlisi', 'yonetici'))
) ENGINE=InnoDB;


CREATE TABLE Kullanici (
    KullaniciID   INT AUTO_INCREMENT PRIMARY KEY,
    MisafirID     INT,
    PersonelID    INT,
    KullaniciAdi  VARCHAR(100) NOT NULL,
    SifreHash     VARCHAR(255) NOT NULL,
    Rol           VARCHAR(20)  NOT NULL,
    CONSTRAINT uq_kullanici_kullaniciadi UNIQUE (KullaniciAdi),
    CONSTRAINT uq_kullanici_misafir      UNIQUE (MisafirID),
    CONSTRAINT uq_kullanici_personel     UNIQUE (PersonelID),
    CONSTRAINT fk_kullanici_misafir  FOREIGN KEY (MisafirID)  REFERENCES Misafir (MisafirID),
    CONSTRAINT fk_kullanici_personel FOREIGN KEY (PersonelID) REFERENCES Personel (PersonelID),
    CONSTRAINT chk_kullanici_rol CHECK (Rol IN ('misafir', 'resepsiyon', 'yonetici')),
    CONSTRAINT chk_kullanici_baglanti CHECK (
        (Rol = 'misafir' AND MisafirID IS NOT NULL AND PersonelID IS NULL)
        OR (Rol IN ('resepsiyon', 'yonetici') AND PersonelID IS NOT NULL AND MisafirID IS NULL)
    )
) ENGINE=InnoDB;




CREATE TABLE Rezervasyon (
    RezervasyonID    INT AUTO_INCREMENT PRIMARY KEY,
    MisafirID        INT         NOT NULL,
    OdaID            INT         NOT NULL,
    GirisTarihi      DATE        NOT NULL,
    CikisTarihi      DATE        NOT NULL,
    KisiSayisi       INT         NOT NULL,
    Durum            VARCHAR(20) NOT NULL DEFAULT 'beklemede',
    OlusturmaTarihi  DATETIME    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT fk_rezervasyon_misafir FOREIGN KEY (MisafirID) REFERENCES Misafir (MisafirID),
    CONSTRAINT fk_rezervasyon_oda     FOREIGN KEY (OdaID)     REFERENCES Oda (OdaID),
    CONSTRAINT chk_rezervasyon_tarih  CHECK (CikisTarihi > GirisTarihi),
    CONSTRAINT chk_rezervasyon_kisi   CHECK (KisiSayisi > 0),
    CONSTRAINT chk_rezervasyon_durum  CHECK (Durum IN ('beklemede', 'onayli', 'iptal', 'tamamlandi'))
) ENGINE=InnoDB;

CREATE TABLE Konaklama (
    KonaklamaID    INT AUTO_INCREMENT PRIMARY KEY,
    RezervasyonID  INT      NOT NULL,
    PersonelID     INT      NOT NULL,              
    GercekGiris    DATETIME NOT NULL,
    GercekCikis    DATETIME,                      
    CONSTRAINT uq_konaklama_rezervasyon UNIQUE (RezervasyonID),
    CONSTRAINT fk_konaklama_rezervasyon FOREIGN KEY (RezervasyonID) REFERENCES Rezervasyon (RezervasyonID),
    CONSTRAINT fk_konaklama_personel    FOREIGN KEY (PersonelID)    REFERENCES Personel (PersonelID),
    CONSTRAINT chk_konaklama_zaman CHECK (GercekCikis IS NULL OR GercekCikis > GercekGiris)
) ENGINE=InnoDB;




CREATE TABLE EkHizmet (
    EkHizmetID  INT AUTO_INCREMENT PRIMARY KEY,
    HizmetAdi   VARCHAR(50)   NOT NULL,
    BirimFiyat  DECIMAL(10,2) NOT NULL,
    CONSTRAINT uq_ekhizmet_hizmetadi UNIQUE (HizmetAdi),
    CONSTRAINT chk_ekhizmet_fiyat CHECK (BirimFiyat >= 0)
) ENGINE=InnoDB;

CREATE TABLE KonaklamaHizmeti (
    KonaklamaHizmetiID  INT AUTO_INCREMENT PRIMARY KEY,
    KonaklamaID         INT  NOT NULL,
    EkHizmetID          INT  NOT NULL,
    Adet                INT  NOT NULL DEFAULT 1,
    Tarih               DATE NOT NULL,
    CONSTRAINT fk_konhiz_konaklama FOREIGN KEY (KonaklamaID) REFERENCES Konaklama (KonaklamaID),
    CONSTRAINT fk_konhiz_ekhizmet  FOREIGN KEY (EkHizmetID)  REFERENCES EkHizmet (EkHizmetID),
    CONSTRAINT chk_konhiz_adet CHECK (Adet > 0)
) ENGINE=InnoDB;

CREATE TABLE Odeme (
    OdemeID      INT AUTO_INCREMENT PRIMARY KEY,
    KonaklamaID  INT           NOT NULL,
    Tutar        DECIMAL(10,2) NOT NULL,
    OdemeTuru    VARCHAR(10)   NOT NULL,
    OdemeTarihi  DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT fk_odeme_konaklama FOREIGN KEY (KonaklamaID) REFERENCES Konaklama (KonaklamaID),
    CONSTRAINT chk_odeme_tutar CHECK (Tutar > 0),
    CONSTRAINT chk_odeme_turu  CHECK (OdemeTuru IN ('nakit', 'kart'))
) ENGINE=InnoDB;



CREATE TABLE TemizlikKaydi (
    TemizlikKaydiID  INT AUTO_INCREMENT PRIMARY KEY,
    OdaID            INT         NOT NULL,
    PersonelID       INT         NOT NULL,
    Tarih            DATETIME    NOT NULL,
    Durum            VARCHAR(20) NOT NULL DEFAULT 'bekliyor',
    CONSTRAINT fk_temizlik_oda     FOREIGN KEY (OdaID)      REFERENCES Oda (OdaID),
    CONSTRAINT fk_temizlik_personel FOREIGN KEY (PersonelID) REFERENCES Personel (PersonelID),
    CONSTRAINT chk_temizlik_durum CHECK (Durum IN ('bekliyor', 'tamamlandi'))
) ENGINE=InnoDB;


CREATE TABLE IslemLog (
    IslemLogID   INT AUTO_INCREMENT PRIMARY KEY,
    TabloAdi     VARCHAR(50) NOT NULL,
    IslemTuru    VARCHAR(10) NOT NULL,
    KayitID      INT         NOT NULL,
    EskiDeger    TEXT,
    YeniDeger    TEXT,
    IslemZamani  DATETIME    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT chk_islemlog_tur CHECK (IslemTuru IN ('INSERT', 'UPDATE', 'DELETE'))
) ENGINE=InnoDB;
