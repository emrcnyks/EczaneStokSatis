using System;
using System.Collections.Generic;
using System.Data;
using System.IO;

namespace EczaneStokSatis
{
    /// <summary>33 maddelik test senaryosu. Her test boş ve geçici bir veritabanında çalışır.</summary>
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

            // ---- Ek özellikler ----
            Test("İade: stok geri girer, reçete yeniden kullanılabilir, ikinci iade reddedilir", delegate {
                Satis x = Sat("R-1001", 11, 2); Esit(38, Stok(11));
                s.SatisIade(x.Id, k); Esit(40, Stok(11));
                Dogru(s.ReceteGetir("R-1001").GecerliMi());
                Esit(0L, s.DonemOzeti(DateTime.Today, DateTime.Today).Rows[0]["CiroKurus"]);
                Bekle<EczaneException>(delegate { s.SatisIade(x.Id, k); }); });
            Test("Kalfa iade alamaz ve sipariş veremez", delegate {
                Satis x = Sat(null, 1, 1); Kullanici kalfa = s.GirisYap("kalfa", "1234");
                Bekle<EczaneException>(delegate { s.SatisIade(x.Id, kalfa); });
                Siparis sp = new Siparis(1); sp.KalemEkle(new SiparisKalemi(3, "Naproksen", 5, new Fiyat(100)));
                Bekle<EczaneException>(delegate { s.SiparisOlustur(sp, kalfa); }); Esit(119, Stok(1)); });
            Test("Sipariş önerisi kritik stokları getirir; teslim alınınca stok ve alış fiyatı güncellenir", delegate {
                DataTable o = s.SiparisOnerisi(3); Esit(1, o.Rows.Count); Esit(8, EczaneServisi.Sayi(o.Rows[0]["Id"]));
                Esit(21L, o.Rows[0]["Onerilen"]);                     // kritik 10 x 3 - stok 9
                Siparis sp = new Siparis(3); sp.KalemEkle(new SiparisKalemi(8, "Antiasit", 21, new Fiyat(5000)));
                int id = s.SiparisOlustur(sp, k); Esit(0, s.SiparisOnerisi(3).Rows.Count);   // bekleyen siparişte
                Esit(21, s.SiparisTeslimAl(id, k)); Esit(30, Stok(8)); Esit(5000L, s.IlacGetir(8).AlisFiyati.Kurus);
                Bekle<EczaneException>(delegate { s.SiparisTeslimAl(id, k); }); });
            Test("Bekleyen sipariş iptal edilir, teslim alınmış sipariş iptal edilemez", delegate {
                Siparis a = new Siparis(1); a.KalemEkle(new SiparisKalemi(3, "Naproksen", 5, new Fiyat(100)));
                int ia = s.SiparisOlustur(a, k); s.SiparisIptal(ia, k); Esit(45, Stok(3));
                Bekle<EczaneException>(delegate { s.SiparisTeslimAl(ia, k); });
                Siparis b = new Siparis(1); b.KalemEkle(new SiparisKalemi(3, "Naproksen", 5, new Fiyat(100)));
                int ib = s.SiparisOlustur(b, k); s.SiparisTeslimAl(ib, k);
                Bekle<EczaneException>(delegate { s.SiparisIptal(ib, k); }); Esit(50, Stok(3)); });
            Test("Kullanıcı yönetimi yetkileri ve şifre değiştirme", delegate {
                Kullanici y = s.GirisYap("yonetici", "1234");
                Bekle<EczaneException>(delegate { s.KullaniciEkle("yeni", "abcd", "Kalfa", k); });   // eczacı ekleyemez
                int id = s.KullaniciEkle("yeni", "abcd", "Kalfa", y); Esit("Kalfa", s.GirisYap("yeni", "abcd").Rol);
                Bekle<EczaneException>(delegate { s.KullaniciEkle("yeni", "abcd", "Kalfa", y); });     // aynı ad
                Bekle<EczaneException>(delegate { s.KullaniciEkle("kisa", "12", "Kalfa", y); });       // kısa şifre
                Bekle<EczaneException>(delegate { s.KullaniciSil(y.Id, y); });                         // kendini
                Sat(null, 1, 1); Bekle<EczaneException>(delegate { s.KullaniciSil(k.Id, y); });        // satışı var
                Bekle<EczaneException>(delegate { s.KendiSifreniDegistir(k, "yanlis", "5678"); });
                s.KendiSifreniDegistir(k, "1234", "5678"); s.GirisYap("eczaci", "5678");
                s.KullaniciSil(id, y); Bekle<EczaneException>(delegate { s.GirisYap("yeni", "abcd"); }); });
            Test("Dönem raporu: ciro, SGK payı ve kâr (28,40 + 113,60 - 102,24 = 39,76 TL)", delegate {
                Sat("R-1001", 11, 1); DataRow r = s.DonemOzeti(DateTime.Today.AddDays(-2), DateTime.Today).Rows[2];
                Esit(1, r["Satis"]); Esit(2840L, r["CiroKurus"]); Esit(11360L, r["SgkKurus"]); Esit(3976L, r["KarKurus"]);
                Esit(3, s.DonemOzeti(DateTime.Today.AddDays(-2), DateTime.Today).Rows.Count);
                Bekle<EczaneException>(delegate { s.DonemOzeti(DateTime.Today, DateTime.Today.AddDays(-1)); }); });
            Test("Satış ve stok girişi stok hareketlerine yazılır", delegate {
                Sat(null, 1, 3); s.StokGirisi(1, 5, k); DataTable h = s.StokHareketleri(DateTime.Today, DateTime.Today);
                Esit(2, h.Rows.Count); Esit(5L, h.Rows[0]["Adet"]); Esit(-3L, h.Rows[1]["Adet"]); Esit(122, Stok(1)); });
            Test("Zengin örnek veri: 60 ilaç, 25 hasta, 5 tedarikçi, 90 günlük satış; TC'ler geçerli", delegate {
                using (VeriTabani z = new VeriTabani(Path.Combine(klasor, "zengin.db"), true))
                {
                    EczaneServisi zs = new EczaneServisi(z);
                    Esit(60, zs.IlacAra("").Rows.Count); Esit(25, zs.Hastalar().Rows.Count); Esit(5, zs.Tedarikciler().Rows.Count);
                    Dogru(zs.SatisGecmisi(DateTime.Today.AddDays(-89), DateTime.Today.AddDays(-1)).Rows.Count > 500);
                    foreach (DataRow h in zs.Hastalar().Rows) Dogru(Hasta.TcGecerliMi((string)h["Tc"]));
                    Dogru(zs.ReceteGetir("R-1004").GecerliMi()); Esit(2, zs.Pano().BekleyenSiparis);
                } });
            // ---- Telefon okuyucu ----
            Test("Karekod çözülür: barkod, SKT, parti, seri (GS ayraçlı, parantezli, ]d2 önekli)", delegate {
                string gs = Karekod.GS.ToString();
                Karekod a = Karekod.Coz("]d201086900000000112112345ABC" + gs + "1727053110P2405");
                Esit("8690000000011", a.Barkod); Esit("12345ABC", a.SeriNo); Esit("P2405", a.PartiNo);
                Esit(new DateTime(2027, 5, 31), a.SonKullanma.Value); Dogru(a.KarekodMu);
                Karekod b = Karekod.Coz("(01)08690000000011(17)270500(10)L1(21)S9");
                Esit(new DateTime(2027, 5, 31), b.SonKullanma.Value); Esit("L1", b.PartiNo); Esit("S9", b.SeriNo);
                Karekod c = Karekod.Coz("0108690000000011219999X1727053110PX");      // GS'siz okuma
                Esit("9999X", c.SeriNo); Esit("PX", c.PartiNo);
                Karekod d = Karekod.Coz(Karekod.Olustur("8690000000011", "SN1", "P1", new DateTime(2028, 2, 29)));
                Esit(new DateTime(2028, 2, 29), d.SonKullanma.Value); Esit("SN1", d.SeriNo); });
            Test("Düz barkod ve 14 haneli GTIN; hatalı karekod reddedilir", delegate {
                Karekod a = Karekod.Coz(" 8690000000011\r\n"); Esit("8690000000011", a.Barkod); Dogru(!a.KarekodMu);
                Esit("8690000000011", Karekod.Coz("08690000000011").Barkod);
                Bekle<EczaneException>(delegate { Karekod.Coz(""); });
                Bekle<EczaneException>(delegate { Karekod.Coz("010869000000001117271399"); });       // 13. ay
                Bekle<EczaneException>(delegate { Karekod.Coz("01086900000000119912"); }); });     // bilinmeyen alan
            Test("Karekoddan bulunan ilaç: barkodla eşleşme", delegate {
                Esit("İbuprofen 400 mg Tablet", s.IlacBarkodla(Karekod.Coz(Karekod.Olustur("8690000000002", "A", "B", DateTime.Today)).Barkod)["Ad"]);
                Dogru(s.IlacBarkodla("8690000009999") == null); });
            Test("QR kod üretilir ve bağımsız okuyucuyla geri okunur (sürüm 1-10)", delegate {
                foreach (string metin in new string[] { "A", "https://192.168.1.23:8443/t/0a1b2c3d4e5f/",
                    Karekod.Olustur("8690000000011", "SN12345678", "P270599", new DateTime(2027, 5, 31)),
                    new string('x', 150) + "ğüşİöç", new string('7', 211) })
                {
                    bool[,] q = QrKod.Uret(metin);
                    Esit(metin, QrTest.Oku(q));
                }
                Bekle<EczaneException>(delegate { QrKod.Uret(new string('x', 300)); }); });

            Test("Telefonla giriş: eşleşen telefon tanınır, anahtar açık saklanmaz, şifre değişince eşleşme kalkar", delegate {
                Kullanici y = s.GirisYap("yonetici", "1234");
                string a = s.TelefonEslestir(k), b = s.TelefonEslestir(y);
                Dogru(a != b); Esit("eczaci", s.TelefonKullanicisi(a).Ad); Esit("Yonetici", s.TelefonKullanicisi(b).Rol);
                Dogru(s.TelefonKullanicisi("") == null && s.TelefonKullanicisi("yanlis") == null);
                Esit(0, vt.Sorgu("SELECT 1 FROM TelefonEslesmeleri WHERE AnahtarOzeti = ?", a).Rows.Count);
                s.TelefonUnut(b); Dogru(s.TelefonKullanicisi(b) == null);
                s.KendiSifreniDegistir(k, "1234", "5678"); Dogru(s.TelefonKullanicisi(a) == null);
                string c = s.TelefonEslestir(k); s.SifreSifirla(k.Id, "9999", y); Dogru(s.TelefonKullanicisi(c) == null); });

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

    /// <summary>
    /// Testler için basit QR okuyucu: biçim bilgisini doğrular, maskeyi kaldırır, kod sözcüklerini okur,
    /// Reed-Solomon hata kodlarını yeniden hesaplayıp karşılaştırır ve bayt modundaki metni çıkarır.
    /// Hizalama desenlerinin yerleri standarttaki tablodan alınır (üreticideki formülden bağımsız).
    /// </summary>
    internal static class QrTest
    {
        private static readonly int[][] Hiza = { null, new int[0], new[] { 6, 18 }, new[] { 6, 22 }, new[] { 6, 26 }, new[] { 6, 30 },
            new[] { 6, 34 }, new[] { 6, 22, 38 }, new[] { 6, 24, 42 }, new[] { 6, 26, 46 }, new[] { 6, 28, 50 } };
        private static readonly int[] Hata = { 0, 10, 16, 26, 18, 24, 16, 18, 22, 22, 26 }, Blok = { 0, 1, 1, 1, 2, 2, 4, 4, 4, 5, 5 };
        private static readonly int[] HamKod = { 0, 26, 44, 70, 100, 134, 172, 196, 242, 292, 346 };   // toplam kod sözcüğü

        public static string Oku(bool[,] m)
        {
            int n = m.GetLength(0), v = (n - 17) / 4;
            if (v < 1 || v > 10 || v * 4 + 17 != n) throw new Exception("boyut hatalı");
            // Bulucu desenler
            foreach (int[] k in new[] { new[] { 3, 3 }, new[] { n - 4, 3 }, new[] { 3, n - 4 } })
                for (int dy = -3; dy <= 3; dy++)
                    for (int dx = -3; dx <= 3; dx++)
                        if (m[k[1] + dy, k[0] + dx] != (Math.Max(Math.Abs(dx), Math.Abs(dy)) != 2))
                            throw new Exception("bulucu desen hatalı");
            // Biçim bilgisi: iki kopya aynı olmalı ve geçerli bir BCH kod sözcüğü olmalı.
            int b1 = 0, b2 = 0;
            int[][] ilk = { new[] { 8, 0 }, new[] { 8, 1 }, new[] { 8, 2 }, new[] { 8, 3 }, new[] { 8, 4 }, new[] { 8, 5 }, new[] { 8, 7 }, new[] { 8, 8 },
                            new[] { 7, 8 }, new[] { 5, 8 }, new[] { 4, 8 }, new[] { 3, 8 }, new[] { 2, 8 }, new[] { 1, 8 }, new[] { 0, 8 } };
            for (int i = 0; i < 15; i++)
            {
                if (m[ilk[i][1], ilk[i][0]]) b1 |= 1 << i;
                bool ikinci = i < 8 ? m[8, n - 1 - i] : m[n - 15 + i, 8];
                if (ikinci) b2 |= 1 << i;
            }
            if (b1 != b2) throw new Exception("biçim bilgisi kopyaları farklı");
            if (!m[n - 8, 8]) throw new Exception("koyu modül yok");
            int bicim = b1 ^ 0x5412, veri = bicim >> 10, kalan = veri;
            for (int i = 0; i < 10; i++) kalan = (kalan << 1) ^ ((kalan >> 9) * 0x537);
            if ((veri << 10 | kalan) != bicim) throw new Exception("biçim BCH hatalı");
            if ((veri >> 3) != 0) throw new Exception("hata düzeyi M değil");
            int maske = veri & 7;
            if (v >= 7)
            {
                int vb = 0;
                for (int i = 0; i < 18; i++) if (m[i / 3, n - 11 + i % 3]) vb |= 1 << i;
                if ((vb >> 12) != v) throw new Exception("sürüm bilgisi hatalı");
            }

            // Sabit modüller (standarttaki tanıma göre)
            bool[,] sabit = new bool[n, n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    bool f = (x < 9 && y < 9) || (x >= n - 8 && y < 9) || (x < 9 && y >= n - 8) || x == 6 || y == 6;
                    if (v >= 7 && ((x >= n - 11 && x < n - 8 && y < 6) || (y >= n - 11 && y < n - 8 && x < 6))) f = true;
                    int[] h = Hiza[v];
                    for (int i = 0; i < h.Length; i++)
                        for (int j = 0; j < h.Length; j++)
                        {
                            if ((i == 0 && j == 0) || (i == 0 && j == h.Length - 1) || (i == h.Length - 1 && j == 0)) continue;
                            if (Math.Abs(x - h[i]) <= 2 && Math.Abs(y - h[j]) <= 2) f = true;
                        }
                    sabit[y, x] = f;
                }

            List<bool> bitler = new List<bool>();
            bool yukari = false;
            for (int sag = n - 1; sag >= 1; sag -= 2)
            {
                if (sag == 6) sag = 5;               // dikey zamanlama sütunu atlanır
                yukari = !yukari;                    // ilk şerit yukarı, sonra sırayla yön değişir
                for (int d = 0; d < n; d++)
                    for (int j = 0; j < 2; j++)
                    {
                        int x = sag - j, y = yukari ? n - 1 - d : d;
                        if (sabit[y, x]) continue;
                        bool ters;
                        switch (maske)
                        {
                            case 0: ters = (y + x) % 2 == 0; break;
                            case 1: ters = y % 2 == 0; break;
                            case 2: ters = x % 3 == 0; break;
                            case 3: ters = (y + x) % 3 == 0; break;
                            case 4: ters = (y / 2 + x / 3) % 2 == 0; break;
                            case 5: ters = (y * x) % 2 + (y * x) % 3 == 0; break;
                            case 6: ters = ((y * x) % 2 + (y * x) % 3) % 2 == 0; break;
                            default: ters = ((y + x) % 2 + (y * x) % 3) % 2 == 0; break;
                        }
                        bitler.Add(m[y, x] ^ ters);
                    }
            }
            if (bitler.Count / 8 != HamKod[v]) throw new Exception("veri modülü sayısı hatalı: " + bitler.Count);
            byte[] kod = new byte[HamKod[v]];
            for (int i = 0; i < kod.Length * 8; i++) if (bitler[i]) kod[i >> 3] |= (byte)(0x80 >> (i & 7));

            // Harmanlamayı çöz: önce veri sözcükleri sırayla bloklara, sonra hata sözcükleri.
            int blok = Blok[v], hata = Hata[v], veriToplam = HamKod[v] - blok * hata;
            int kisaVeri = veriToplam / blok, uzunBlok = veriToplam % blok;
            List<byte>[] veriB = new List<byte>[blok], hataB = new List<byte>[blok];
            for (int i = 0; i < blok; i++) { veriB[i] = new List<byte>(); hataB[i] = new List<byte>(); }
            int p = 0;
            for (int i = 0; i < kisaVeri + 1; i++)
                for (int j = 0; j < blok; j++)
                    if (i < kisaVeri || j >= blok - uzunBlok) veriB[j].Add(kod[p++]);
            for (int i = 0; i < hata; i++)
                for (int j = 0; j < blok; j++) hataB[j].Add(kod[p++]);

            // Üretecin bölen polinomunu bağımsız hesapla: (x - a^0)(x - a^1)...(x - a^(hata-1))
            byte[] bolen = Bolen(hata);
            List<byte> tumVeri = new List<byte>();
            for (int j = 0; j < blok; j++)
            {
                byte[] beklenen = QrKod.ReedSolomonKalan(veriB[j].ToArray(), bolen);
                for (int i = 0; i < hata; i++) if (beklenen[i] != hataB[j][i]) throw new Exception("Reed-Solomon uyuşmuyor, blok " + j);
                tumVeri.AddRange(veriB[j]);
            }

            int bit = 0;
            Func<int, int> al = delegate(int u) { int x = 0; for (int i = 0; i < u; i++, bit++) x = x << 1 | (tumVeri[bit >> 3] >> (7 - (bit & 7)) & 1); return x; };
            if (al(4) != 4) throw new Exception("bayt modu değil");
            int uzunluk = al(v < 10 ? 8 : 16);
            byte[] metin = new byte[uzunluk];
            for (int i = 0; i < uzunluk; i++) metin[i] = (byte)al(8);
            return System.Text.Encoding.UTF8.GetString(metin);
        }

        private static byte[] Bolen(int derece)
        {
            // Katsayılar yüksekten düşüğe, baştaki 1 hariç.
            int[] g = { 1 };
            int a = 1;
            for (int i = 0; i < derece; i++)
            {
                int[] y = new int[g.Length + 1];
                for (int j = 0; j < g.Length; j++) { y[j] ^= g[j]; y[j + 1] ^= Carp(g[j], a); }
                g = y;
                a = Carp(a, 2);
            }
            byte[] s = new byte[derece];
            for (int i = 0; i < derece; i++) s[i] = (byte)g[i + 1];
            return s;
        }

        private static int Carp(int x, int y)
        {
            int z = 0;
            while (y > 0) { if ((y & 1) != 0) z ^= x; x <<= 1; if ((x & 0x100) != 0) x ^= 0x11D; y >>= 1; }
            return z;
        }
    }
}
