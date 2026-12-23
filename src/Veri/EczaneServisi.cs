using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;

namespace EczaneStokSatis
{
    public class Kullanici
    {
        public int Id;
        public string Ad;
        public string Rol;
        public bool YoneticiMi { get { return Rol == "Yonetici"; } }
        /// <summary>İlaç, tedarikçi ve reçete kaydını kalfa değiştiremez.</summary>
        public bool KayitDegistirebilir { get { return Rol != "Kalfa"; } }

        /// <summary>Ekranda gösterilecek Türkçe rol adı.</summary>
        public string RolAdi { get { return RolGoster(Rol); } }

        public static string RolGoster(string rol)
        {
            switch (rol)
            {
                case "Yonetici": return "Yönetici";
                case "Eczaci": return "Eczacı";
                default: return rol;
            }
        }
    }

    /// <summary>Formların kullandığı iş katmanı. Sorgular ve satış akışı burada toplanır.</summary>
    public partial class EczaneServisi
    {
        private readonly VeriTabani vt;
        public EczaneServisi(VeriTabani vt) { this.vt = vt; }

        // ---- Giriş ----
        public Kullanici GirisYap(string ad, string sifre)
        {
            DataTable t = vt.Sorgu("SELECT * FROM Kullanicilar WHERE KullaniciAdi = ?", (ad ?? "").Trim());
            if (t.Rows.Count == 0 || !Sifreleme.Dogrula(sifre ?? "", (string)t.Rows[0]["SifreOzeti"]))
                throw new EczaneException("Kullanıcı adı veya şifre hatalı.");
            DataRow r = t.Rows[0];
            return new Kullanici { Id = Sayi(r["Id"]), Ad = (string)r["KullaniciAdi"], Rol = (string)r["Rol"] };
        }

        // ---- İlaçlar ----
        /// <summary>Ad, barkod ve etken maddede arar. Boş arama tüm ilaçları getirir.</summary>
        public DataTable IlacAra(string aranan)
        {
            DataTable t = vt.Sorgu(
                "SELECT i.Id, i.Barkod, i.Ad, i.EtkenMadde, i.Receteli, i.FiyatKurus, i.KampanyaYuzde, " +
                "i.StokMiktari, i.KritikStok, i.SonKullanma, i.TedarikciId, t.Ad AS Tedarikci, i.AlisKurus " +
                "FROM Ilaclar i LEFT JOIN Tedarikciler t ON t.Id = i.TedarikciId ORDER BY i.Ad");
            // SQLite'ın LIKE'ı İ/ı ve Ş/ş harflerini eşleştirmediği için süzme burada yapılır.
            string a = Sade(aranan);
            if (a == "") return t;
            DataTable s = t.Clone();
            foreach (DataRow r in t.Rows)
                if (Sade(r["Ad"]).Contains(a) || Sade(r["Barkod"]).Contains(a) || Sade(r["EtkenMadde"]).Contains(a))
                    s.ImportRow(r);
            return s;
        }

        /// <summary>Türkçe harf farkını yok sayan arama metni.</summary>
        public static string Sade(object o)
        {
            return (o ?? "").ToString().Trim().ToLower(CultureInfo.GetCultureInfo("tr-TR")).Replace('ı', 'i');
        }

        /// <summary>Barkodu tam eşleşen ilaç (Id, Ad, StokMiktari, SonKullanma); yoksa null.</summary>
        public DataRow IlacBarkodla(string barkod)
        {
            DataTable t = vt.Sorgu("SELECT Id, Ad, StokMiktari, SonKullanma FROM Ilaclar WHERE Barkod = ?", (barkod ?? "").Trim());
            return t.Rows.Count == 0 ? null : t.Rows[0];
        }

        /// <summary>Kayda göre doğru türde nesne üretir. Süresi geçmişse SktGecmisException fırlar.</summary>
        public Ilac IlacGetir(int id)
        {
            DataTable t = vt.Sorgu("SELECT * FROM Ilaclar WHERE Id = ?", id);
            if (t.Rows.Count == 0) throw new EczaneException("İlaç bulunamadı.");
            DataRow r = t.Rows[0];
            Ilac i = IlacOlustur((string)r["Barkod"], (string)r["Ad"], (string)r["EtkenMadde"], Sayi(r["Receteli"]) == 1,
                new Fiyat((long)r["FiyatKurus"]), Sayi(r["KampanyaYuzde"]), Sayi(r["StokMiktari"]),
                Sayi(r["KritikStok"]), Tarih(r["SonKullanma"]));
            i.Id = id;
            i.AlisFiyati = new Fiyat((long)r["AlisKurus"]);
            return i;
        }

        public static Ilac IlacOlustur(string barkod, string ad, string etken, bool receteli, Fiyat fiyat,
                                       int kampanya, int stok, int kritik, DateTime skt)
        {
            if (receteli) return new ReceteliIlac(barkod, ad, etken, fiyat, new Stok(stok), kritik, skt);
            return new ReceteSizIlac(barkod, ad, etken, fiyat, new Stok(stok), kritik, skt, kampanya);
        }

        public int IlacEkle(Ilac i, int? tedarikciId)
        {
            BarkodKontrol(i.Barkod, 0);
            vt.Calistir("INSERT INTO Ilaclar (Barkod, Ad, EtkenMadde, Receteli, FiyatKurus, KampanyaYuzde, " +
                "StokMiktari, KritikStok, SonKullanma, TedarikciId, AlisKurus) VALUES (?,?,?,?,?,?,?,?,?,?,?)",
                i.Barkod, i.Ad, i.EtkenMadde, i is ReceteliIlac, i.ListeFiyati.Kurus, Kampanya(i),
                i.Stok.Miktar, i.KritikStok, i.SonKullanma, tedarikciId, i.AlisFiyati.Kurus);
            return vt.SonId;
        }

        public void IlacGuncelle(int id, Ilac i, int? tedarikciId)
        {
            BarkodKontrol(i.Barkod, id);
            vt.Calistir("UPDATE Ilaclar SET Barkod=?, Ad=?, EtkenMadde=?, Receteli=?, FiyatKurus=?, KampanyaYuzde=?, " +
                "StokMiktari=?, KritikStok=?, SonKullanma=?, TedarikciId=?, AlisKurus=? WHERE Id=?",
                i.Barkod, i.Ad, i.EtkenMadde, i is ReceteliIlac, i.ListeFiyati.Kurus, Kampanya(i),
                i.Stok.Miktar, i.KritikStok, i.SonKullanma, tedarikciId, i.AlisFiyati.Kurus, id);
        }

        public void IlacSil(int id)
        {
            if (vt.Sorgu("SELECT 1 FROM SatisKalemleri WHERE IlacId = ? UNION SELECT 1 FROM ReceteKalemleri WHERE IlacId = ? " +
                         "UNION SELECT 1 FROM SiparisKalemleri WHERE IlacId = ?", id, id, id).Rows.Count > 0)
                throw new EczaneException("Satışta, reçetede veya siparişte kullanılan ilaç silinemez.");
            vt.Islem(delegate
            {
                vt.Calistir("DELETE FROM StokHareketleri WHERE IlacId = ?", id);
                vt.Calistir("DELETE FROM Ilaclar WHERE Id = ?", id);
            });
        }

        /// <summary>Depodan gelen miktarı Stok + Stok ile ekler.</summary>
        public Stok StokGirisi(int ilacId, int adet, Kullanici kullanici = null)
        {
            if (adet <= 0) throw new EczaneException("Giriş adedi sıfırdan büyük olmalıdır.");
            Ilac i = IlacGetir(ilacId);
            Stok yeni = i.Stok + new Stok(adet);
            vt.Islem(delegate
            {
                vt.Calistir("UPDATE Ilaclar SET StokMiktari = ? WHERE Id = ?", yeni.Miktar, ilacId);
                Hareket(ilacId, "Giris", adet, "Elle stok girişi", kullanici);
            });
            return yeni;
        }

        /// <summary>Stok hareketi kaydı. Çağıran işlem (transaction) içinde çalışır.</summary>
        private void Hareket(int ilacId, string tur, int adet, string aciklama, Kullanici kullanici)
        {
            vt.Calistir("INSERT INTO StokHareketleri (Tarih, IlacId, Tur, Adet, Aciklama, KullaniciId) VALUES (?,?,?,?,?,?)",
                Simdi(), ilacId, tur, adet, aciklama, kullanici == null ? (object)null : kullanici.Id);
        }

        private static string Simdi() { return DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"); }

        private void BarkodKontrol(string barkod, int haricId)
        {
            if (vt.Sorgu("SELECT 1 FROM Ilaclar WHERE Barkod = ? AND Id <> ?", barkod, haricId).Rows.Count > 0)
                throw new EczaneException("Bu barkod başka bir ilaçta kayıtlı.");
        }

        private static int Kampanya(Ilac i)
        {
            ReceteSizIlac r = i as ReceteSizIlac;
            return r == null ? 0 : r.KampanyaYuzde;
        }

        // ---- Tedarikçi ve hasta ----
        public DataTable Tedarikciler() { return vt.Sorgu("SELECT Id, Ad, Telefon, Adres FROM Tedarikciler ORDER BY Ad"); }

        public void TedarikciKaydet(Tedarikci t)
        {
            if (vt.Sorgu("SELECT 1 FROM Tedarikciler WHERE Ad = ? AND Id <> ?", t.Ad, t.Id).Rows.Count > 0)
                throw new EczaneException("Bu adla kayıtlı tedarikçi var.");
            if (t.Id == 0) vt.Calistir("INSERT INTO Tedarikciler (Ad, Telefon, Adres) VALUES (?,?,?)", t.Ad, t.Telefon, t.Adres);
            else vt.Calistir("UPDATE Tedarikciler SET Ad=?, Telefon=?, Adres=? WHERE Id=?", t.Ad, t.Telefon, t.Adres, t.Id);
        }

        public void TedarikciSil(int id)
        {
            if (vt.Sorgu("SELECT 1 FROM Ilaclar WHERE TedarikciId = ?", id).Rows.Count > 0)
                throw new EczaneException("İlacı bulunan tedarikçi silinemez.");
            vt.Calistir("DELETE FROM Tedarikciler WHERE Id = ?", id);
        }

        public DataTable Hastalar() { return vt.Sorgu("SELECT Id, Ad, Tc, Telefon, SgkTuru FROM Hastalar ORDER BY Ad"); }

        public int HastaEkle(Hasta h)
        {
            if (vt.Sorgu("SELECT 1 FROM Hastalar WHERE Tc = ?", h.Tc).Rows.Count > 0)
                throw new EczaneException("Bu TC ile kayıtlı hasta var.");
            vt.Calistir("INSERT INTO Hastalar (Ad, Tc, Telefon, SgkTuru) VALUES (?,?,?,?)", h.Ad, h.Tc, h.Telefon, h.SgkTuru.ToString());
            return vt.SonId;
        }

        public Hasta HastaGetir(int id)
        {
            DataTable t = vt.Sorgu("SELECT * FROM Hastalar WHERE Id = ?", id);
            if (t.Rows.Count == 0) throw new EczaneException("Hasta bulunamadı.");
            DataRow r = t.Rows[0];
            Hasta h = new Hasta((string)r["Ad"], (string)r["Tc"], (string)r["Telefon"],
                                (SgkTuru)Enum.Parse(typeof(SgkTuru), (string)r["SgkTuru"]));
            h.Id = id;
            return h;
        }

        // ---- Reçete ----
        public DataTable Receteler()
        {
            return vt.Sorgu("SELECT r.Id, r.ReceteNo, h.Ad AS Hasta, r.Doktor, r.Tarih, " +
                "CASE r.Kullanildi WHEN 1 THEN 'Evet' ELSE 'Hayır' END AS Kullanildi, " +
                "(SELECT group_concat(i.Ad || ' x' || k.Adet, ', ') FROM ReceteKalemleri k JOIN Ilaclar i ON i.Id = k.IlacId " +
                " WHERE k.ReceteId = r.Id) AS Ilaclar FROM Receteler r JOIN Hastalar h ON h.Id = r.HastaId ORDER BY r.Tarih DESC, r.Id DESC");
        }

        public int ReceteEkle(Recete r)
        {
            if (r.Ilaclar.Count == 0) throw new EczaneException("Reçeteye en az bir ilaç ekleyin.");
            if (vt.Sorgu("SELECT 1 FROM Receteler WHERE ReceteNo = ?", r.ReceteNo).Rows.Count > 0)
                throw new EczaneException("Bu reçete no zaten kayıtlı.");
            int id = 0;
            vt.Islem(delegate
            {
                vt.Calistir("INSERT INTO Receteler (ReceteNo, HastaId, Doktor, Tarih) VALUES (?,?,?,?)",
                            r.ReceteNo, r.Hasta.Id, r.Doktor, r.Tarih);
                id = vt.SonId;
                foreach (KeyValuePair<int, int> k in r.Ilaclar)
                    vt.Calistir("INSERT INTO ReceteKalemleri (ReceteId, IlacId, Adet) VALUES (?,?,?)", id, k.Key, k.Value);
            });
            r.Id = id;
            return id;
        }

        public Recete ReceteGetir(string receteNo)
        {
            DataTable t = vt.Sorgu("SELECT * FROM Receteler WHERE ReceteNo = ?", (receteNo ?? "").Trim());
            if (t.Rows.Count == 0) throw new ReceteGerekliException("Reçete bulunamadı: " + receteNo);
            DataRow r = t.Rows[0];
            Recete rec = new Recete((string)r["ReceteNo"], HastaGetir(Sayi(r["HastaId"])), (string)r["Doktor"], Tarih(r["Tarih"]));
            rec.Id = Sayi(r["Id"]);
            rec.Kullanildi = Sayi(r["Kullanildi"]) == 1;
            foreach (DataRow k in vt.Sorgu("SELECT IlacId, Adet FROM ReceteKalemleri WHERE ReceteId = ?", rec.Id).Rows)
                rec.IlacEkle(Sayi(k["IlacId"]), Sayi(k["Adet"]));
            return rec;
        }

        // ---- Satış ----
        /// <summary>
        /// Akış: kontrol -> satış kaydı -> stok düş -> reçeteyi kapat. Tek işlem içinde yapılır.
        /// Kritik stok seviyesine inen ilaçların uyarılarını döndürür.
        /// </summary>
        public List<string> SatisYap(Satis satis, Kullanici kullanici)
        {
            if (satis.Sepet.Count == 0) throw new EczaneException("Sepet boş.");
            List<string> uyarilar = new List<string>();
            Recete recete = null;
            HashSet<int> gorulen = new HashSet<int>();
            foreach (Ilac ilac in satis.Sepet)
            {
                if (!gorulen.Add(ilac.Id)) throw new EczaneException(ilac.Ad + " sepette iki kez var.");
                ilac.SatisKontrol();                       // çok şekilli çağrı
                ReceteliIlac rl = ilac as ReceteliIlac;
                if (rl != null) recete = rl.Recete;
            }

            vt.Islem(delegate
            {
                vt.Calistir("INSERT INTO Satislar (Tarih, KullaniciId, ReceteId, ToplamKurus, OdemeTuru) VALUES (?,?,?,?,?)",
                    satis.Tarih.ToString("yyyy-MM-dd HH:mm:ss"), kullanici.Id,
                    recete == null ? (object)null : recete.Id, satis.Toplam.Kurus, satis.OdemeTuru);
                int satisId = vt.SonId;
                foreach (Ilac ilac in satis.Sepet)
                {
                    int onceki = ilac.Stok.Miktar;
                    bool kritik = ilac.StoktanDus();       // Stok - Stok
                    Fiyat birim = ilac.SatisFiyatiHesapla();
                    // Reçeteli ilaçta liste fiyatı ile hastanın ödediği arasındaki farkı SGK öder.
                    long sgk = ilac is ReceteliIlac ? (ilac.ListeFiyati - birim).Kurus : 0;
                    vt.Calistir("INSERT INTO SatisKalemleri (SatisId, IlacId, Adet, BirimFiyatKurus, SgkKurus, AlisKurus) VALUES (?,?,?,?,?,?)",
                        satisId, ilac.Id, ilac.SepetAdedi, birim.Kurus, sgk, ilac.AlisFiyati.Kurus);
                    Hareket(ilac.Id, "Satis", -ilac.SepetAdedi, "Satış no " + satisId, kullanici);
                    // Stok, sepete eklendikten sonra başka yerden değiştiyse satış geri alınır.
                    if (vt.Calistir("UPDATE Ilaclar SET StokMiktari = ? WHERE Id = ? AND StokMiktari = ?",
                                    ilac.Stok.Miktar, ilac.Id, onceki) != 1)
                        throw new EczaneException(ilac.Ad + " stoğu bu sırada değişti. Sepeti yenileyin.");
                    if (kritik) uyarilar.Add(ilac.Ad + ": kalan " + ilac.Stok + " (kritik seviye " + ilac.KritikStok + ")");
                }
                if (recete != null &&
                    vt.Calistir("UPDATE Receteler SET Kullanildi = 1 WHERE Id = ? AND Kullanildi = 0", recete.Id) != 1)
                    throw new ReceteGerekliException("Reçete bu sırada kullanılmış.");
                satis.Id = satisId;
            });
            satis.Tamamlandi = true;
            return uyarilar;
        }

        // ---- Raporlar ----
        /// <summary>Süresi geçmiş veya verilen gün içinde dolacak ilaçlar. KalanGun eksi ise süresi geçmiştir.</summary>
        public DataTable SktRaporu(int gun)
        {
            return vt.Sorgu("SELECT Barkod, Ad, StokMiktari, SonKullanma, " +
                "CAST(julianday(SonKullanma) - julianday(?) AS INTEGER) AS KalanGun FROM Ilaclar " +
                "WHERE SonKullanma <= ? ORDER BY SonKullanma", DateTime.Today, DateTime.Today.AddDays(gun));
        }

        public DataTable GunlukSatis(DateTime gun)
        {
            return vt.Sorgu("SELECT s.Id AS SatisNo, substr(s.Tarih, 12, 5) AS Saat, k.KullaniciAdi AS Kullanici, " +
                "(SELECT SUM(Adet) FROM SatisKalemleri WHERE SatisId = s.Id) AS Kutu, s.OdemeTuru AS Odeme, " +
                "CASE s.Durum WHEN 'Iade' THEN 'İade edildi' ELSE 'Tamam' END AS Durum, s.ToplamKurus FROM Satislar s " +
                "JOIN Kullanicilar k ON k.Id = s.KullaniciId WHERE substr(s.Tarih, 1, 10) = ? ORDER BY s.Id", gun);
        }

        public DataTable EnCokSatilanlar()
        {
            return EnCokSatilanlar(new DateTime(2000, 1, 1), DateTime.Today, 10);
        }

        public DataTable KritikStoklar()
        {
            return vt.Sorgu("SELECT i.Barkod, i.Ad, i.StokMiktari, i.KritikStok, t.Ad AS Tedarikci, t.Telefon FROM Ilaclar i " +
                "LEFT JOIN Tedarikciler t ON t.Id = i.TedarikciId WHERE i.StokMiktari <= i.KritikStok ORDER BY i.StokMiktari");
        }

        public void Yedekle(string hedef) { vt.Yedekle(hedef); }

        public static int Sayi(object o) { return Convert.ToInt32(o); }
        public static DateTime Tarih(object o)
        {
            return DateTime.ParseExact((string)o, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        }
    }
}
