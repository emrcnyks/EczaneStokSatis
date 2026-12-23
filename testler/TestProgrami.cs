using System;
using System.Collections.Generic;
using System.Data;
using System.IO;

namespace EczaneStokSatis
{
    /// <summary>20 maddelik test senaryosu. Her test boş ve geçici bir veritabanında çalışır.</summary>
    internal static class TestProgrami
    {
        private static int no, basarisiz;
        private static string klasor;
        private static VeriTabani vt;
        private static EczaneServisi s;
        private static Kullanici k;

        private static int Main()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            klasor = Path.Combine(Path.GetTempPath(), "eczane_test_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(klasor);

            Test("Kurulumda 20 ilaç, 5 hasta, 3 tedarikçi var", delegate {
                Esit(20, s.IlacAra("").Rows.Count); Esit(5, s.Hastalar().Rows.Count); Esit(3, s.Tedarikciler().Rows.Count); });
            Test("Yanlış şifreyle giriş reddedilir", delegate { Bekle<EczaneException>(delegate { s.GirisYap("eczaci", "yanlis"); }); });
            Test("Reçeteli ilaç reçetesiz satılamaz", delegate { Bekle<ReceteGerekliException>(delegate { Sat(null, 11, 1); }); Esit(40, Stok(11)); });
            Test("Geçerli reçeteyle satış yapılır, SGK indirimi uygulanır (142 TL -> 28,40 TL)", delegate {
                Satis x = Sat("R-1001", 11, 1); Esit(2840L, x.Toplam.Kurus); Esit(39, Stok(11)); });
            Test("Reçetede yazmayan ilaç satılamaz", delegate { Bekle<ReceteGerekliException>(delegate { Sat("R-1001", 13, 1); }); });
            Test("Reçetede yazandan fazla kutu satılamaz", delegate { Bekle<ReceteGerekliException>(delegate { Sat("R-1001", 11, 3); }); });
            Test("Süresi dolmuş reçete reddedilir", delegate { Bekle<ReceteGerekliException>(delegate { Sat("R-1003", 19, 1); }); });
            Test("Aynı reçete ikinci kez kullanılamaz", delegate { Sat("R-1001", 11, 1); Bekle<ReceteGerekliException>(delegate { Sat("R-1001", 16, 1); }); });
            Test("Son kullanma tarihi geçmiş ilaç satılamaz", delegate { Bekle<SktGecmisException>(delegate { Sat("R-1002", 20, 1); }); });
            Test("Kurucu, süresi geçmiş ilacı reddeder; bugün dolan kabul edilir", delegate {
                Bekle<SktGecmisException>(delegate { Yeni("X1", 10, DateTime.Today.AddDays(-1)); }); Yeni("X1", 10, DateTime.Today); });
            Test("Stok yetersizse satış yapılmaz ve hiçbir kayıt değişmez", delegate {
                Bekle<StokYetersizException>(delegate { Sat(null, 8, 10); }); Esit(9, Stok(8)); Esit(0, s.GunlukSatis(DateTime.Today).Rows.Count); });
            Test("Negatif ve sıfır adet engellenir", delegate {
                Bekle<EczaneException>(delegate { Sat(null, 1, -2); }); Bekle<EczaneException>(delegate { Sat(null, 1, 0); });
                Bekle<EczaneException>(delegate { new Stok(-1); }); Esit(120, Stok(1)); });
            Test("Kampanya indirimi uygulanır (78,50 TL, %10 -> 70,65 TL)", delegate { Esit(7065L, s.IlacGetir(2).SatisFiyatiHesapla().Kurus); });
            Test("List<Ilac> ile çok şekilli toplam doğru hesaplanır", delegate {
                Recete r = s.ReceteGetir("R-1001"); List<Ilac> l = new List<Ilac>();
                l.Add(s.IlacGetir(1)); l.Add(s.IlacGetir(2)); ReceteliIlac a = (ReceteliIlac)s.IlacGetir(11); a.Recete = r; a.SepetAdedi = 2; l.Add(a);
                Esit(4500L + 7065L + 2 * 2840L, Satis.ToplamHesapla(l).Kurus); });
            Test("Fiyat ve Stok operatörleri doğru çalışır", delegate {
                Fiyat a = new Fiyat(500), b = new Fiyat(300);
                Dogru(a + b == new Fiyat(800)); Dogru(a - b == new Fiyat(200)); Dogru(a > b && b < a && a != b);
                Stok p = new Stok(5), q = new Stok(2);
                Dogru(p + q == new Stok(7)); Dogru(p - q == new Stok(3)); Dogru(p > q && q < p && p != q);
                Bekle<StokYetersizException>(delegate { GC.KeepAlive(q - p); }); });
            Test("Kritik seviyeye inen ilaç için uyarı verilir", delegate {
                Satis x; List<string> u = SatVeUyar(null, 10, 19, out x); Esit(1, u.Count); Esit(8, Stok(10)); });
            Test("Satış kapanınca Dispose işlem logu yazar", delegate {
                Satis x = Sat(null, 1, 1); string log = File.ReadAllText(Path.Combine(klasor, "log" + no + ".txt"));
                Dogru(log.Contains("TAMAMLANDI") && log.Contains("satış no: " + x.Id)); });
            Test("30 günlük SKT raporu doğru ilaçları getirir", delegate {
                DataTable t = s.SktRaporu(30); Esit(6, t.Rows.Count); Esit(-12L, t.Rows[0]["KalanGun"]); Esit(28L, t.Rows[5]["KalanGun"]); });
            Test("Ad, barkod ve etken maddeye göre arama (Türkçe harflerle)", delegate {
                Esit(1, s.IlacAra("İBUPROFEN").Rows.Count); Esit(1, s.IlacAra("ibu").Rows.Count);
                Esit(1, s.IlacAra("8690000000011").Rows.Count); Esit(1, s.IlacAra("askorbik").Rows.Count); Esit(0, s.IlacAra("' OR 1=1 --").Rows.Count); });
            Test("Hasta kurucuları ve TC doğrulaması", delegate {
                Hasta h = new Hasta("Deneme", "10000000146"); Dogru(h.SgkTuru == SgkTuru.Yok && h.Telefon == "");
                Dogru(new Hasta("Deneme", "10000000146", "0500", SgkTuru.Emekli).SgkTuru == SgkTuru.Emekli);
                Bekle<EczaneException>(delegate { new Hasta("Deneme", "12345678901"); }); });

            Console.WriteLine();
            Console.WriteLine("Sonuç: " + (no - basarisiz) + "/" + no + " başarılı");
            Directory.Delete(klasor, true);
            return basarisiz;
        }

        private static void Test(string ad, Action govde)
        {
            no++;
            using (vt = new VeriTabani(Path.Combine(klasor, "t" + no + ".db")))
            {
                s = new EczaneServisi(vt);
                k = s.GirisYap("eczaci", "1234");
                try { govde(); Console.WriteLine("[GEÇTİ] " + no.ToString("00") + " " + ad); }
                catch (Exception e) { basarisiz++; Console.WriteLine("[KALDI] " + no.ToString("00") + " " + ad + " -> " + e.GetType().Name + ": " + e.Message); }
            }
        }

        private static Satis Sat(string receteNo, int ilacId, int adet) { Satis x; SatVeUyar(receteNo, ilacId, adet, out x); return x; }

        private static List<string> SatVeUyar(string receteNo, int ilacId, int adet, out Satis satis)
        {
            using (satis = new Satis("eczaci", Path.Combine(klasor, "log" + no + ".txt")))
            {
                Ilac i = s.IlacGetir(ilacId);
                i.SepetAdedi = adet;
                if (receteNo != null) ((ReceteliIlac)i).Recete = s.ReceteGetir(receteNo);
                satis.Sepet.Add(i);
                return s.SatisYap(satis, k);
            }
        }

        private static Ilac Yeni(string barkod, int stok, DateTime skt)
        {
            return new ReceteSizIlac(barkod, "Deneme", "Deneme", new Fiyat(100), new Stok(stok), 1, skt, 0);
        }

        private static int Stok(int id) { return EczaneServisi.Sayi(vt.Sorgu("SELECT StokMiktari FROM Ilaclar WHERE Id = ?", id).Rows[0][0]); }
        private static void Esit(object beklenen, object gelen) { if (!beklenen.Equals(gelen)) throw new Exception("beklenen " + beklenen + ", gelen " + gelen); }
        private static void Dogru(bool b) { if (!b) throw new Exception("koşul sağlanmadı"); }
        private static void Bekle<T>(Action a) where T : Exception
        {
            try { a(); } catch (T) { return; }
            throw new Exception(typeof(T).Name + " bekleniyordu");
        }
    }
}
