-- Eczane Stok ve Satış Sistemi - tablolar (SQLite)
-- Para alanları kuruş (INTEGER), tarihler 'yyyy-MM-dd' metni olarak tutulur.

CREATE TABLE Kullanicilar (
    Id           INTEGER PRIMARY KEY AUTOINCREMENT,
    KullaniciAdi TEXT NOT NULL UNIQUE,
    SifreOzeti   TEXT NOT NULL,
    Rol          TEXT NOT NULL CHECK (Rol IN ('Yonetici','Eczaci','Kalfa'))
);

CREATE TABLE Tedarikciler (
    Id      INTEGER PRIMARY KEY AUTOINCREMENT,
    Ad      TEXT NOT NULL UNIQUE,
    Telefon TEXT NOT NULL DEFAULT '',
    Adres   TEXT NOT NULL DEFAULT ''
);

CREATE TABLE Ilaclar (
    Id            INTEGER PRIMARY KEY AUTOINCREMENT,
    Barkod        TEXT NOT NULL UNIQUE,
    Ad            TEXT NOT NULL,
    EtkenMadde    TEXT NOT NULL,
    Receteli      INTEGER NOT NULL CHECK (Receteli IN (0,1)),
    FiyatKurus    INTEGER NOT NULL CHECK (FiyatKurus >= 0),
    KampanyaYuzde INTEGER NOT NULL DEFAULT 0 CHECK (KampanyaYuzde BETWEEN 0 AND 90),
    StokMiktari   INTEGER NOT NULL CHECK (StokMiktari >= 0),
    KritikStok    INTEGER NOT NULL DEFAULT 10 CHECK (KritikStok >= 0),
    SonKullanma   TEXT NOT NULL,
    TedarikciId   INTEGER REFERENCES Tedarikciler(Id),
    AlisKurus     INTEGER NOT NULL DEFAULT 0 CHECK (AlisKurus >= 0)
);

CREATE TABLE Hastalar (
    Id      INTEGER PRIMARY KEY AUTOINCREMENT,
    Ad      TEXT NOT NULL,
    Tc      TEXT NOT NULL UNIQUE CHECK (length(Tc) = 11),
    Telefon TEXT NOT NULL DEFAULT '',
    SgkTuru TEXT NOT NULL DEFAULT 'Yok' CHECK (SgkTuru IN ('Yok','Calisan','Emekli'))
);

CREATE TABLE Receteler (
    Id         INTEGER PRIMARY KEY AUTOINCREMENT,
    ReceteNo   TEXT NOT NULL UNIQUE,
    HastaId    INTEGER NOT NULL REFERENCES Hastalar(Id),
    Doktor     TEXT NOT NULL,
    Tarih      TEXT NOT NULL,
    Kullanildi INTEGER NOT NULL DEFAULT 0 CHECK (Kullanildi IN (0,1))
);

CREATE TABLE ReceteKalemleri (
    ReceteId INTEGER NOT NULL REFERENCES Receteler(Id) ON DELETE CASCADE,
    IlacId   INTEGER NOT NULL REFERENCES Ilaclar(Id),
    Adet     INTEGER NOT NULL CHECK (Adet > 0),
    PRIMARY KEY (ReceteId, IlacId)
);

CREATE TABLE Satislar (
    Id          INTEGER PRIMARY KEY AUTOINCREMENT,
    Tarih       TEXT NOT NULL,
    KullaniciId INTEGER NOT NULL REFERENCES Kullanicilar(Id),
    ReceteId    INTEGER REFERENCES Receteler(Id),
    ToplamKurus INTEGER NOT NULL CHECK (ToplamKurus >= 0),
    OdemeTuru   TEXT NOT NULL DEFAULT 'Nakit' CHECK (OdemeTuru IN ('Nakit','Kart')),
    Durum       TEXT NOT NULL DEFAULT 'Tamam' CHECK (Durum IN ('Tamam','Iade')),
    IadeTarihi  TEXT
);

CREATE TABLE SatisKalemleri (
    Id              INTEGER PRIMARY KEY AUTOINCREMENT,
    SatisId         INTEGER NOT NULL REFERENCES Satislar(Id),
    IlacId          INTEGER NOT NULL REFERENCES Ilaclar(Id),
    Adet            INTEGER NOT NULL CHECK (Adet > 0),
    BirimFiyatKurus INTEGER NOT NULL CHECK (BirimFiyatKurus >= 0),
    SgkKurus        INTEGER NOT NULL DEFAULT 0,   -- kutu başına SGK'nın ödediği kısım
    AlisKurus       INTEGER NOT NULL DEFAULT 0    -- satış anındaki alış fiyatı (kâr hesabı)
);

CREATE INDEX IX_Satislar_Tarih ON Satislar(Tarih);
CREATE INDEX IX_SatisKalemleri_Satis ON SatisKalemleri(SatisId);
