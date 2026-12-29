using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;

namespace EczaneStokSatis
{
    /// <summary>Ana sayfadaki özet kartlarının değerleri. Para alanları kuruştur.</summary>
    public class PanoOzeti
    {
        public long BugunCiro, BugunKar, DunCiro;
        public int BugunSatis, KritikStok, SktYaklasan, BekleyenRecete, BekleyenSiparis;
    }

    /// <summary>Satış geçmişi ve iade, sipariş, kullanıcı yönetimi ve dönem raporları.</summary>
    public partial class EczaneServisi
    {
        /// <summary>Satıştan sonra bu kadar gün içinde iade alınabilir.</summary>
        public const int IadeGunu = 30;

        public string VeritabaniDosyasi { get { return vt.Dosya; } }

        // Kâr = hastadan alınan + SGK'nın ödediği - alış fiyatı
        private const string KarSql = "k.Adet * (k.BirimFiyatKurus + k.SgkKurus - k.AlisKurus)";
        private const string DonemSql = "s.Durum = 'Tamam' AND substr(s.Tarih, 1, 10) BETWEEN ? AND ?";

        // ---- Ana sayfa ----
        public PanoOzeti Pano()
        {
            DateTime bugun = DateTime.Today;
            PanoOzeti p = new PanoOzeti();
            DataRow r = vt.Sorgu("SELECT COUNT(*) AS Adet, IFNULL(SUM(ToplamKurus), 0) AS Ciro FROM Satislar s WHERE " + DonemSql,
                                 bugun, bugun).Rows[0];
            p.BugunSatis = Sayi(r["Adet"]);
            p.BugunCiro = Convert.ToInt64(r["Ciro"]);
            p.DunCiro = Convert.ToInt64(vt.Sorgu("SELECT IFNULL(SUM(ToplamKurus), 0) FROM Satislar s WHERE " + DonemSql,
                                                 bugun.AddDays(-1), bugun.AddDays(-1)).Rows[0][0]);
            p.BugunKar = Convert.ToInt64(vt.Sorgu("SELECT IFNULL(SUM(" + KarSql + "), 0) FROM SatisKalemleri k " +
                "JOIN Satislar s ON s.Id = k.SatisId WHERE " + DonemSql, bugun, bugun).Rows[0][0]);
            p.KritikStok = Sayi(vt.Sorgu("SELECT COUNT(*) FROM Ilaclar WHERE StokMiktari <= KritikStok").Rows[0][0]);
            p.SktYaklasan = Sayi(vt.Sorgu("SELECT COUNT(*) FROM Ilaclar WHERE SonKullanma <= ?", bugun.AddDays(30)).Rows[0][0]);
            p.BekleyenRecete = Sayi(vt.Sorgu("SELECT COUNT(*) FROM Receteler WHERE Kullanildi = 0 AND Tarih >= ?",
                                             bugun.AddDays(-Recete.GecerlilikGunu)).Rows[0][0]);
            p.BekleyenSiparis = Sayi(vt.Sorgu("SELECT COUNT(*) FROM Siparisler WHERE Durum = 'Bekliyor'").Rows[0][0]);
            return p;
        }

        // ---- Satış geçmişi, iade ve fiş ----
        public DataTable SatisGecmisi(DateTime bas, DateTime bit)
        {
            return vt.Sorgu("SELECT s.Id AS SatisNo, substr(s.Tarih, 1, 16) AS Tarih, u.KullaniciAdi AS Kullanici, " +
                "IFNULL(h.Ad, '') AS Hasta, IFNULL(r.ReceteNo, '') AS ReceteNo, s.OdemeTuru AS Odeme, " +
                "(SELECT SUM(Adet) FROM SatisKalemleri WHERE SatisId = s.Id) AS Kutu, s.ToplamKurus, " +
                "CASE s.Durum WHEN 'Iade' THEN 'İade edildi' ELSE 'Tamam' END AS Durum " +
                "FROM Satislar s JOIN Kullanicilar u ON u.Id = s.KullaniciId LEFT JOIN Receteler r ON r.Id = s.ReceteId " +
                "LEFT JOIN Hastalar h ON h.Id = r.HastaId WHERE substr(s.Tarih, 1, 10) BETWEEN ? AND ? ORDER BY s.Id DESC", bas, bit);
        }

        public DataTable SatisKalemleriGetir(int satisId)
        {
            return vt.Sorgu("SELECT i.Barkod, i.Ad, k.Adet, k.BirimFiyatKurus, k.Adet * k.BirimFiyatKurus AS TutarKurus, " +
                "k.Adet * k.SgkKurus AS SgkKurus FROM SatisKalemleri k JOIN Ilaclar i ON i.Id = k.IlacId WHERE k.SatisId = ? ORDER BY k.Id", satisId);
        }

        /// <summary>Fiş başlığı: satış, kasiyer, varsa reçete ve hasta.</summary>
        public DataRow FisBasligi(int satisId)
        {
            DataTable t = vt.Sorgu("SELECT s.Id, s.Tarih, s.ToplamKurus, s.OdemeTuru, s.Durum, u.KullaniciAdi, " +
                "IFNULL(r.ReceteNo, '') AS ReceteNo, IFNULL(h.Ad, '') AS Hasta FROM Satislar s " +
                "JOIN Kullanicilar u ON u.Id = s.KullaniciId LEFT JOIN Receteler r ON r.Id = s.ReceteId " +
                "LEFT JOIN Hastalar h ON h.Id = r.HastaId WHERE s.Id = ?", satisId);
            if (t.Rows.Count == 0) throw new EczaneException("Satış bulunamadı.");
            return t.Rows[0];
        }

        /// <summary>
        /// Satışı iade alır: ilaçlar stoğa geri girer, reçete yeniden kullanılabilir olur, satış raporlardan çıkar.
        /// Hepsi tek işlemde yapılır.
        /// </summary>
        public void SatisIade(int satisId, Kullanici kullanici)
        {
            if (!kullanici.KayitDegistirebilir) throw new EczaneException("İadeyi eczacı veya yönetici alabilir.");
            DataTable t = vt.Sorgu("SELECT Durum, Tarih, ReceteId FROM Satislar WHERE Id = ?", satisId);
            if (t.Rows.Count == 0) throw new EczaneException("Satış bulunamadı.");
            DataRow s = t.Rows[0];
            if ((string)s["Durum"] == "Iade") throw new EczaneException("Bu satış zaten iade edilmiş.");
            DateTime tarih = Tarih(((string)s["Tarih"]).Substring(0, 10));
            if ((DateTime.Today - tarih).Days > IadeGunu)
                throw new EczaneException(IadeGunu + " günden eski satış iade alınamaz.");

            vt.Islem(delegate
            {
                foreach (DataRow k in vt.Sorgu("SELECT IlacId, Adet FROM SatisKalemleri WHERE SatisId = ?", satisId).Rows)
                {
                    int adet = Sayi(k["Adet"]);
                    vt.Calistir("UPDATE Ilaclar SET StokMiktari = StokMiktari + ? WHERE Id = ?", adet, Sayi(k["IlacId"]));
                    Hareket(Sayi(k["IlacId"]), "Iade", adet, "Satış no " + satisId + " iadesi", kullanici);
                }
                if (s["ReceteId"] != DBNull.Value)
                    vt.Calistir("UPDATE Receteler SET Kullanildi = 0 WHERE Id = ?", Sayi(s["ReceteId"]));
                if (vt.Calistir("UPDATE Satislar SET Durum = 'Iade', IadeTarihi = ? WHERE Id = ? AND Durum = 'Tamam'", Simdi(), satisId) != 1)
                    throw new EczaneException("Satış bu sırada değişti. Listeyi yenileyin.");
            });
        }

        // ---- Sipariş ve mal kabul ----
        public DataTable TedarikciIlaclari(int tedarikciId)
        {
            return vt.Sorgu("SELECT Id, Ad, StokMiktari, KritikStok, AlisKurus FROM Ilaclar WHERE TedarikciId = ? ORDER BY Ad", tedarikciId);
        }

        /// <summary>
        /// Tedarikçinin kritik seviyedeki, bekleyen siparişte olmayan ilaçları.
        /// Önerilen adet stoğu kritik seviyenin üç katına çıkarır.
        /// </summary>
        public DataTable SiparisOnerisi(int tedarikciId)
        {
            return vt.Sorgu("SELECT Id, Ad, StokMiktari, KritikStok, AlisKurus, max(KritikStok * 3 - StokMiktari, 1) AS Onerilen " +
                "FROM Ilaclar WHERE TedarikciId = ? AND StokMiktari <= KritikStok AND Id NOT IN (SELECT k.IlacId FROM SiparisKalemleri k " +
                "JOIN Siparisler s ON s.Id = k.SiparisId WHERE s.Durum = 'Bekliyor') ORDER BY Ad", tedarikciId);
        }

        public int SiparisOlustur(Siparis s, Kullanici kullanici)
        {
            if (!kullanici.KayitDegistirebilir) throw new EczaneException("Siparişi eczacı veya yönetici verebilir.");
            if (s.Kalemler.Count == 0) throw new EczaneException("Siparişe en az bir ilaç ekleyin.");
            int id = 0;
            vt.Islem(delegate
            {
                vt.Calistir("INSERT INTO Siparisler (TedarikciId, Tarih, KullaniciId) VALUES (?,?,?)", s.TedarikciId, Simdi(), kullanici.Id);
                id = vt.SonId;
                foreach (SiparisKalemi k in s.Kalemler)
                    vt.Calistir("INSERT INTO SiparisKalemleri (SiparisId, IlacId, Adet, AlisKurus) VALUES (?,?,?,?)",
                                id, k.IlacId, k.Adet, k.AlisFiyati.Kurus);
            });
            s.Id = id;
            return id;
        }

        public DataTable Siparisler()
        {
            return vt.Sorgu("SELECT s.Id AS SiparisNo, substr(s.Tarih, 1, 16) AS Tarih, t.Ad AS Tedarikci, " +
                "CASE s.Durum WHEN 'Bekliyor' THEN 'Bekliyor' WHEN 'Teslim' THEN 'Teslim alındı' ELSE 'İptal edildi' END AS Durum, " +
                "(SELECT COUNT(*) FROM SiparisKalemleri WHERE SiparisId = s.Id) AS Kalem, " +
                "(SELECT SUM(Adet * AlisKurus) FROM SiparisKalemleri WHERE SiparisId = s.Id) AS ToplamKurus, " +
                "IFNULL(substr(s.TeslimTarihi, 1, 16), '') AS Teslim, u.KullaniciAdi AS Kullanici FROM Siparisler s " +
                "JOIN Tedarikciler t ON t.Id = s.TedarikciId JOIN Kullanicilar u ON u.Id = s.KullaniciId ORDER BY s.Id DESC");
        }

        public DataTable SiparisKalemleriGetir(int siparisId)
        {
            return vt.Sorgu("SELECT i.Barkod, i.Ad, k.Adet, k.AlisKurus, k.Adet * k.AlisKurus AS TutarKurus, i.StokMiktari " +
                "FROM SiparisKalemleri k JOIN Ilaclar i ON i.Id = k.IlacId WHERE k.SiparisId = ? ORDER BY i.Ad", siparisId);
        }

        /// <summary>Mal kabul: kalemler stoğa girer, ilacın alış fiyatı siparişteki fiyatla güncellenir. Girilen kutu sayısını döndürür.</summary>
        public int SiparisTeslimAl(int siparisId, Kullanici kullanici)
        {
            if (!kullanici.KayitDegistirebilir) throw new EczaneException("Mal kabulü eczacı veya yönetici yapabilir.");
            int toplam = 0;
            vt.Islem(delegate
            {
                if (vt.Calistir("UPDATE Siparisler SET Durum = 'Teslim', TeslimTarihi = ? WHERE Id = ? AND Durum = 'Bekliyor'",
                                Simdi(), siparisId) != 1)
                    throw new EczaneException("Yalnızca bekleyen sipariş teslim alınabilir.");
                foreach (DataRow k in vt.Sorgu("SELECT IlacId, Adet, AlisKurus FROM SiparisKalemleri WHERE SiparisId = ?", siparisId).Rows)
                {
                    int adet = Sayi(k["Adet"]);
                    vt.Calistir("UPDATE Ilaclar SET StokMiktari = StokMiktari + ?, AlisKurus = ? WHERE Id = ?",
                                adet, Convert.ToInt64(k["AlisKurus"]), Sayi(k["IlacId"]));
                    Hareket(Sayi(k["IlacId"]), "Siparis", adet, "Sipariş no " + siparisId, kullanici);
                    toplam += adet;
                }
            });
            return toplam;
        }

        public void SiparisIptal(int siparisId, Kullanici kullanici)
        {
            if (!kullanici.KayitDegistirebilir) throw new EczaneException("Siparişi eczacı veya yönetici iptal edebilir.");
            if (vt.Calistir("UPDATE Siparisler SET Durum = 'Iptal' WHERE Id = ? AND Durum = 'Bekliyor'", siparisId) != 1)
                throw new EczaneException("Yalnızca bekleyen sipariş iptal edilebilir.");
        }

        // ---- Kullanıcılar ----
        public DataTable Kullanicilar()
        {
            return vt.Sorgu("SELECT u.Id, u.KullaniciAdi, u.Rol, (SELECT COUNT(*) FROM Satislar WHERE KullaniciId = u.Id) AS SatisSayisi " +
                            "FROM Kullanicilar u ORDER BY u.Id");
        }

        public int KullaniciEkle(string ad, string sifre, string rol, Kullanici yapan)
        {
            YoneticiGerekli(yapan);
            ad = (ad ?? "").Trim();
            if (ad.Length < 3 || ad.Contains(" ")) throw new EczaneException("Kullanıcı adı en az 3 harf olmalı ve boşluk içermemelidir.");
            SifreKontrol(sifre);
            if (rol != "Yonetici" && rol != "Eczaci" && rol != "Kalfa") throw new EczaneException("Geçersiz rol.");
            if (vt.Sorgu("SELECT 1 FROM Kullanicilar WHERE KullaniciAdi = ?", ad).Rows.Count > 0)
                throw new EczaneException("Bu kullanıcı adı alınmış.");
            vt.Calistir("INSERT INTO Kullanicilar (KullaniciAdi, SifreOzeti, Rol) VALUES (?,?,?)", ad, Sifreleme.OzetOlustur(sifre), rol);
            return vt.SonId;
        }

        /// <summary>Yöneticinin başka bir kullanıcının şifresini sıfırlaması.</summary>
        public void SifreSifirla(int id, string yeni, Kullanici yapan)
        {
            YoneticiGerekli(yapan);
            SifreKontrol(yeni);
            vt.Calistir("UPDATE Kullanicilar SET SifreOzeti = ? WHERE Id = ?", Sifreleme.OzetOlustur(yeni), id);
            EslesmeleriSil(id);
        }

        // ---- Telefonla (QR) giriş ----
        /// <summary>Telefon için yeni bir anahtar üretir. Anahtar yalnızca telefonda, özeti veritabanında durur.</summary>
        public string TelefonEslestir(Kullanici k)
        {
            string anahtar = Sifreleme.AnahtarUret();
            vt.Calistir("INSERT INTO TelefonEslesmeleri (AnahtarOzeti, KullaniciId, Tarih) VALUES (?,?,?)",
                Sifreleme.AnahtarOzeti(anahtar), k.Id, Simdi());
            return anahtar;
        }

        /// <summary>Anahtarın ait olduğu kullanıcı; eşleşme yoksa null.</summary>
        public Kullanici TelefonKullanicisi(string anahtar)
        {
            DataTable t = vt.Sorgu("SELECT k.Id, k.KullaniciAdi, k.Rol FROM TelefonEslesmeleri e " +
                "JOIN Kullanicilar k ON k.Id = e.KullaniciId WHERE e.AnahtarOzeti = ?", Sifreleme.AnahtarOzeti(anahtar));
            if (t.Rows.Count == 0) return null;
            DataRow r = t.Rows[0];
            return new Kullanici { Id = Sayi(r["Id"]), Ad = (string)r["KullaniciAdi"], Rol = (string)r["Rol"] };
        }

        public void TelefonUnut(string anahtar)
        {
            vt.Calistir("DELETE FROM TelefonEslesmeleri WHERE AnahtarOzeti = ?", Sifreleme.AnahtarOzeti(anahtar));
        }

        /// <summary>Şifre değişince kullanıcının bütün telefonları yeniden eşleşmek zorundadır.</summary>
        private void EslesmeleriSil(int kullaniciId)
        {
            vt.Calistir("DELETE FROM TelefonEslesmeleri WHERE KullaniciId = ?", kullaniciId);
        }

        /// <summary>Kullanıcının kendi şifresini değiştirmesi; mevcut şifre doğrulanır.</summary>
        public void KendiSifreniDegistir(Kullanici k, string mevcut, string yeni)
        {
            try { GirisYap(k.Ad, mevcut); }
            catch (EczaneException) { throw new EczaneException("Mevcut şifre hatalı."); }
            SifreKontrol(yeni);
            vt.Calistir("UPDATE Kullanicilar SET SifreOzeti = ? WHERE Id = ?", Sifreleme.OzetOlustur(yeni), k.Id);
            EslesmeleriSil(k.Id);
        }

        public void KullaniciSil(int id, Kullanici yapan)
        {
            YoneticiGerekli(yapan);
            if (id == yapan.Id) throw new EczaneException("Kendi hesabınızı silemezsiniz.");
            if (vt.Sorgu("SELECT 1 FROM Satislar WHERE KullaniciId = ? UNION SELECT 1 FROM Siparisler WHERE KullaniciId = ? " +
                         "UNION SELECT 1 FROM StokHareketleri WHERE KullaniciId = ?", id, id, id).Rows.Count > 0)
                throw new EczaneException("İşlem kaydı olan kullanıcı silinemez.");
            vt.Calistir("DELETE FROM Kullanicilar WHERE Id = ?", id);
        }

        private static void YoneticiGerekli(Kullanici k)
        {
            if (k == null || !k.YoneticiMi) throw new EczaneException("Bu işlemi yalnızca yönetici yapabilir.");
        }

        private static void SifreKontrol(string sifre)
        {
            if (string.IsNullOrEmpty(sifre) || sifre.Length < 4) throw new EczaneException("Şifre en az 4 karakter olmalıdır.");
        }

        // ---- Dönem raporları (iade edilen satışlar dahil edilmez) ----
        /// <summary>Aralıktaki her gün için bir satır; satış olmayan günler sıfırla gelir.</summary>
        public DataTable DonemOzeti(DateTime bas, DateTime bit)
        {
            bas = bas.Date; bit = bit.Date;
            if (bit < bas) throw new EczaneException("Bitiş tarihi başlangıçtan önce olamaz.");
            if ((bit - bas).Days > 366) throw new EczaneException("En fazla bir yıllık aralık seçin.");
            DataTable v = vt.Sorgu("SELECT substr(s.Tarih, 1, 10) AS Gun, COUNT(DISTINCT s.Id) AS Satis, SUM(k.Adet) AS Kutu, " +
                "SUM(k.Adet * k.BirimFiyatKurus) AS Ciro, SUM(k.Adet * k.SgkKurus) AS Sgk, SUM(" + KarSql + ") AS Kar " +
                "FROM Satislar s JOIN SatisKalemleri k ON k.SatisId = s.Id WHERE " + DonemSql + " GROUP BY Gun", bas, bit);

            DataTable t = new DataTable();
            t.Columns.Add("Tarih", typeof(DateTime));
            t.Columns.Add("Gun", typeof(string));
            t.Columns.Add("Satis", typeof(int));
            t.Columns.Add("Kutu", typeof(int));
            t.Columns.Add("CiroKurus", typeof(long));
            t.Columns.Add("SgkKurus", typeof(long));
            t.Columns.Add("KarKurus", typeof(long));
            Dictionary<string, DataRow> gunler = new Dictionary<string, DataRow>();
            foreach (DataRow r in v.Rows) gunler[(string)r["Gun"]] = r;
            CultureInfo tr = CultureInfo.GetCultureInfo("tr-TR");
            for (DateTime g = bas; g <= bit; g = g.AddDays(1))
            {
                DataRow b;
                string ad = g.ToString("dd.MM.yyyy ddd", tr);
                if (!gunler.TryGetValue(g.ToString("yyyy-MM-dd"), out b)) t.Rows.Add(g, ad, 0, 0, 0L, 0L, 0L);
                else t.Rows.Add(g, ad, Sayi(b["Satis"]), Sayi(b["Kutu"]),
                    Convert.ToInt64(b["Ciro"]), Convert.ToInt64(b["Sgk"]), Convert.ToInt64(b["Kar"]));
            }
            return t;
        }

        public DataTable EnCokSatilanlar(DateTime bas, DateTime bit, int adet)
        {
            return vt.Sorgu("SELECT i.Ad, SUM(k.Adet) AS ToplamAdet, SUM(k.Adet * k.BirimFiyatKurus) AS ToplamKurus, SUM(" + KarSql + ") AS KarKurus " +
                "FROM SatisKalemleri k JOIN Satislar s ON s.Id = k.SatisId JOIN Ilaclar i ON i.Id = k.IlacId WHERE " + DonemSql +
                " GROUP BY i.Id ORDER BY ToplamAdet DESC, i.Ad LIMIT ?", bas, bit, adet);
        }

        public DataTable KullaniciSatislari(DateTime bas, DateTime bit)
        {
            return vt.Sorgu("SELECT u.KullaniciAdi AS Kullanici, u.Rol, COUNT(DISTINCT s.Id) AS Satis, SUM(k.Adet) AS Kutu, " +
                "SUM(k.Adet * k.BirimFiyatKurus) AS CiroKurus FROM Satislar s JOIN SatisKalemleri k ON k.SatisId = s.Id " +
                "JOIN Kullanicilar u ON u.Id = s.KullaniciId WHERE " + DonemSql + " GROUP BY u.Id ORDER BY CiroKurus DESC", bas, bit);
        }

        /// <summary>Reçeteli/reçetesiz ve nakit/kart kırılımı.</summary>
        public DataTable SatisDagilimi(DateTime bas, DateTime bit)
        {
            string ortak = "COUNT(DISTINCT s.Id) AS Satis, SUM(k.Adet) AS Kutu, SUM(k.Adet * k.BirimFiyatKurus) AS CiroKurus, " +
                "SUM(k.Adet * k.SgkKurus) AS SgkKurus, SUM(" + KarSql + ") AS KarKurus FROM Satislar s " +
                "JOIN SatisKalemleri k ON k.SatisId = s.Id JOIN Ilaclar i ON i.Id = k.IlacId WHERE " + DonemSql;
            return vt.Sorgu("SELECT 'İlaç türü' AS Grup, CASE i.Receteli WHEN 1 THEN 'Reçeteli' ELSE 'Reçetesiz' END AS Ad, " + ortak +
                " GROUP BY i.Receteli UNION ALL SELECT 'Ödeme', s.OdemeTuru, " + ortak + " GROUP BY s.OdemeTuru", bas, bit, bas, bit);
        }

        public DataTable StokDegeri()
        {
            return vt.Sorgu("SELECT Barkod, Ad, StokMiktari, AlisKurus, FiyatKurus, StokMiktari * AlisKurus AS AlisDegeriKurus, " +
                "StokMiktari * FiyatKurus AS SatisDegeriKurus FROM Ilaclar ORDER BY AlisDegeriKurus DESC");
        }

        public DataTable StokHareketleri(DateTime bas, DateTime bit)
        {
            return vt.Sorgu("SELECT substr(h.Tarih, 1, 16) AS Tarih, i.Ad AS Ilac, CASE h.Tur WHEN 'Giris' THEN 'Stok girişi' " +
                "WHEN 'Satis' THEN 'Satış' WHEN 'Iade' THEN 'İade' ELSE 'Sipariş teslimi' END AS Tur, h.Adet, h.Aciklama, " +
                "IFNULL(u.KullaniciAdi, '') AS Kullanici FROM StokHareketleri h JOIN Ilaclar i ON i.Id = h.IlacId " +
                "LEFT JOIN Kullanicilar u ON u.Id = h.KullaniciId WHERE substr(h.Tarih, 1, 10) BETWEEN ? AND ? " +
                "ORDER BY h.Tarih DESC, h.Id DESC", bas, bit);
        }
    }
}
