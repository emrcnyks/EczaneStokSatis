-- Sipariş, mal kabul ve stok hareketleri tabloları.
-- IF NOT EXISTS sayesinde eski veritabanlarında da güvenle çalışır.

CREATE TABLE IF NOT EXISTS Siparisler (
    Id           INTEGER PRIMARY KEY AUTOINCREMENT,
    TedarikciId  INTEGER NOT NULL REFERENCES Tedarikciler(Id),
    Tarih        TEXT NOT NULL,
    KullaniciId  INTEGER NOT NULL REFERENCES Kullanicilar(Id),
    Durum        TEXT NOT NULL DEFAULT 'Bekliyor' CHECK (Durum IN ('Bekliyor','Teslim','Iptal')),
    TeslimTarihi TEXT
);

CREATE TABLE IF NOT EXISTS SiparisKalemleri (
    SiparisId INTEGER NOT NULL REFERENCES Siparisler(Id) ON DELETE CASCADE,
    IlacId    INTEGER NOT NULL REFERENCES Ilaclar(Id),
    Adet      INTEGER NOT NULL CHECK (Adet > 0),
    AlisKurus INTEGER NOT NULL CHECK (AlisKurus >= 0),
    PRIMARY KEY (SiparisId, IlacId)
);

-- Her stok değişikliğinin izi. Adet girişte artı, çıkışta eksidir.
CREATE TABLE IF NOT EXISTS StokHareketleri (
    Id          INTEGER PRIMARY KEY AUTOINCREMENT,
    Tarih       TEXT NOT NULL,
    IlacId      INTEGER NOT NULL REFERENCES Ilaclar(Id),
    Tur         TEXT NOT NULL CHECK (Tur IN ('Giris','Satis','Iade','Siparis')),
    Adet        INTEGER NOT NULL,
    Aciklama    TEXT NOT NULL DEFAULT '',
    KullaniciId INTEGER REFERENCES Kullanicilar(Id)
);

-- QR ile giriş için eşleştirilmiş telefonlar. Anahtarın kendisi değil, SHA-256 özeti tutulur.
CREATE TABLE IF NOT EXISTS TelefonEslesmeleri (
    AnahtarOzeti TEXT PRIMARY KEY,
    KullaniciId  INTEGER NOT NULL REFERENCES Kullanicilar(Id) ON DELETE CASCADE,
    Tarih        TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS IX_StokHareketleri_Tarih ON StokHareketleri(Tarih);
CREATE INDEX IF NOT EXISTS IX_SatisKalemleri_Ilac ON SatisKalemleri(IlacId);
