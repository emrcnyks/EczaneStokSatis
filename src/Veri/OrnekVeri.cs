using System;
using System.Collections.Generic;
using System.Data;

namespace EczaneStokSatis
{
    /// <summary>
    /// Uygulamanın ilk kurulumunda temel örnek veriye ek olarak 40 ilaç, 20 hasta, 2 tedarikçi,
    /// açık reçeteler, 90 günlük satış geçmişi ve sipariş kayıtları üretir.
    /// Sabit tohumlu Random kullanıldığı için her kurulumda aynı veri oluşur.
    /// Tüm kişiler, barkodlar ve fiyatlar uydurmadır.
    /// </summary>
    internal static class OrnekVeri
    {
        private const string Zaman = "yyyy-MM-dd HH:mm:ss";

        // Barkod sonu, ad, etken madde, reçeteli, fiyat (kuruş), kampanya %, stok, kritik, SKT (bugünden gün), tedarikçi
        private static readonly object[][] Ilaclar =
        {
            new object[] { 21, "Asetilsalisilik Asit 100 mg Tablet", "Asetilsalisilik asit", 0, 3850, 0, 150, 25, 600, 4 },
            new object[] { 22, "Setirizin 10 mg Tablet", "Setirizin", 0, 6490, 0, 70, 15, 365, 5 },
            new object[] { 23, "Loratadin 10 mg Tablet", "Loratadin", 0, 7120, 5, 42, 12, 280, 1 },
            new object[] { 24, "Ksilometazolin Burun Spreyi", "Ksilometazolin", 0, 5800, 0, 33, 10, 22, 2 },
            new object[] { 25, "Magnezyum 365 mg Tablet", "Magnezyum sitrat", 0, 14500, 15, 25, 8, 410, 4 },
            new object[] { 26, "Omega-3 Kapsül", "Balık yağı", 0, 28900, 20, 20, 6, 330, 5 },
            new object[] { 27, "Demir Şurubu", "Demir(III) hidroksit", 0, 9640, 0, 12, 10, 190, 3 },
            new object[] { 28, "B12 Vitamini 1000 mcg Tablet", "Siyanokobalamin", 0, 11200, 10, 38, 10, 480, 1 },
            new object[] { 29, "Kalsiyum + D3 Efervesan", "Kalsiyum karbonat", 0, 13450, 0, 7, 10, 260, 2 },
            new object[] { 30, "Probiyotik Kapsül", "Lactobacillus", 0, 21000, 25, 30, 8, 14, 5 },
            new object[] { 31, "Gargara Solüsyonu", "Benzidamin", 0, 8700, 0, 26, 8, 300, 3 },
            new object[] { 32, "Suni Gözyaşı Damlası", "Karboksimetilselüloz", 0, 9990, 0, 40, 10, 520, 4 },
            new object[] { 33, "Antiseptik Solüsyon 100 ml", "Povidon iyot", 0, 5200, 0, 60, 15, 700, 1 },
            new object[] { 34, "Steril Yara Örtüsü 10'lu", "Tıbbi malzeme", 0, 4400, 0, 85, 20, 900, 2 },
            new object[] { 35, "Kas Ağrısı Jeli", "Diklofenak dietilamin", 0, 7950, 10, 3, 8, 240, 2 },
            new object[] { 36, "Öksürük Şurubu", "Dekstrometorfan", 0, 9200, 0, 22, 8, 9, 3 },
            new object[] { 37, "Çocuk Ateş Düşürücü Şurup", "Parasetamol", 0, 6800, 0, 45, 12, 350, 4 },
            new object[] { 38, "Laksatif Şurup", "Laktuloz", 0, 8300, 0, 18, 6, 410, 5 },
            new object[] { 39, "İshal Kesici Kapsül", "Loperamid", 0, 4700, 0, 4, 10, 200, 1 },
            new object[] { 40, "Mide Koruyucu Çiğneme Tableti", "Kalsiyum karbonat, magnezyum", 0, 6100, 0, 36, 10, 290, 2 },
            new object[] { 41, "Klaritromisin 500 mg Tablet", "Klaritromisin", 1, 19800, 0, 28, 8, 310, 3 },
            new object[] { 42, "Siprofloksasin 500 mg Tablet", "Siprofloksasin", 1, 14200, 0, 24, 8, 270, 4 },
            new object[] { 43, "Ramipril 5 mg Tablet", "Ramipril", 1, 11900, 0, 55, 12, 430, 5 },
            new object[] { 44, "Losartan 50 mg Tablet", "Losartan potasyum", 1, 10400, 0, 62, 15, 390, 1 },
            new object[] { 45, "Bisoprolol 5 mg Tablet", "Bisoprolol", 1, 9600, 0, 9, 12, 360, 2 },
            new object[] { 46, "Klopidogrel 75 mg Tablet", "Klopidogrel", 1, 18700, 0, 34, 10, 300, 3 },
            new object[] { 47, "Rosuvastatin 10 mg Tablet", "Rosuvastatin", 1, 16800, 0, 41, 10, 410, 4 },
            new object[] { 48, "Gliklazid 60 mg Tablet", "Gliklazid", 1, 8800, 0, 50, 12, 450, 5 },
            new object[] { 49, "Sitagliptin 100 mg Tablet", "Sitagliptin", 1, 41200, 0, 18, 6, 280, 1 },
            new object[] { 50, "Esomeprazol 40 mg Tablet", "Esomeprazol", 1, 15600, 0, 47, 12, 330, 2 },
            new object[] { 51, "Montelukast 10 mg Tablet", "Montelukast", 1, 17300, 0, 26, 8, 20, 3 },
            new object[] { 52, "Flutikazon Burun Spreyi", "Flutikazon", 1, 14800, 0, 15, 6, 260, 4 },
            new object[] { 53, "Essitalopram 10 mg Tablet", "Essitalopram", 1, 13900, 0, 31, 8, 380, 5 },
            new object[] { 54, "Gabapentin 300 mg Kapsül", "Gabapentin", 1, 18200, 0, 2, 6, 300, 1 },
            new object[] { 55, "Prednizolon 5 mg Tablet", "Prednizolon", 1, 5400, 0, 38, 10, 420, 2 },
            new object[] { 56, "Metilprednizolon 16 mg Tablet", "Metilprednizolon", 1, 7700, 0, 29, 8, 12, 3 },
            new object[] { 57, "Allopurinol 300 mg Tablet", "Allopurinol", 1, 6300, 0, 44, 10, 500, 4 },
            new object[] { 58, "Varfarin 5 mg Tablet", "Varfarin", 1, 5900, 0, 20, 6, 340, 5 },
            new object[] { 59, "İnsülin Glarjin Kalem", "İnsülin glarjin", 1, 68500, 0, 11, 5, 120, 1 },
            new object[] { 60, "Tamsulosin 0,4 mg Kapsül", "Tamsulosin", 1, 15800, 0, 23, 8, 370, 2 },
        };

        private static readonly string[] Adlar = { "Elif", "Mustafa", "Hatice", "Ahmet", "Emine", "Hüseyin", "Merve", "Hasan",
            "Selin", "İbrahim", "Büşra", "Murat", "Gizem", "Osman", "Derya", "Kemal", "Esra", "Burak", "Sevgi", "Cem" };
        private static readonly string[] Soyadlar = { "Yılmaz", "Kaya", "Demir", "Çelik", "Şahin", "Yıldız", "Aydın", "Öztürk",
            "Arslan", "Doğan", "Kılıç", "Aslan", "Çetin", "Kara", "Koç", "Kurt", "Özdemir", "Polat", "Erdem", "Güneş" };
        private static readonly string[] Doktorlar = { "Dr. Örnek Hekim", "Dr. Deneme Hekim", "Dr. Selin Numune",
            "Dr. Kerem Misal", "Dr. Aylin Örnek", "Dr. Tamer Deneme" };

        private sealed class IlacBilgi
        {
            public int Id, Kampanya, Tedarikci, Agirlik;
            public bool Receteli;
            public long Fiyat, Alis;
            public DateTime Skt;
        }

        public static void Ekle(VeriTabani vt)
        {
            Random r = new Random(2026);
            DateTime bugun = DateTime.Today;

            vt.Calistir("INSERT INTO Tedarikciler (Ad, Telefon, Adres) VALUES (?,?,?)", "Örnek Ecza Deposu D", "0224 000 00 04", "Bursa");
            vt.Calistir("INSERT INTO Tedarikciler (Ad, Telefon, Adres) VALUES (?,?,?)", "Örnek Ecza Deposu E", "0242 000 00 05", "Antalya");

            foreach (object[] i in Ilaclar)
            {
                long fiyat = Convert.ToInt64(i[4]);
                vt.Calistir("INSERT INTO Ilaclar (Barkod, Ad, EtkenMadde, Receteli, FiyatKurus, KampanyaYuzde, StokMiktari, " +
                    "KritikStok, SonKullanma, TedarikciId, AlisKurus) VALUES (?,?,?,?,?,?,?,?,?,?,?)",
                    "86900000000" + ((int)i[0]).ToString("00"), i[1], i[2], i[3], fiyat, i[5], i[6], i[7],
                    bugun.AddDays((int)i[8]), i[9], fiyat * (66 + (int)i[0] % 10) / 100);
            }

            for (int n = 0; n < 20; n++)
            {
                string sgk = n % 3 == 0 ? "Emekli" : n % 5 == 4 ? "Yok" : "Calisan";
                vt.Calistir("INSERT INTO Hastalar (Ad, Tc, Telefon, SgkTuru) VALUES (?,?,?,?)",
                    Adlar[n] + " " + Soyadlar[(n * 7) % Soyadlar.Length], TcUret(n), "0500 000 01 " + n.ToString("00"), sgk);
            }

            List<IlacBilgi> ilaclar = new List<IlacBilgi>();
            foreach (DataRow d in vt.Sorgu("SELECT Id, Receteli, FiyatKurus, KampanyaYuzde, AlisKurus, SonKullanma, TedarikciId FROM Ilaclar").Rows)
            {
                IlacBilgi b = new IlacBilgi();
                b.Id = EczaneServisi.Sayi(d["Id"]);
                b.Receteli = EczaneServisi.Sayi(d["Receteli"]) == 1;
                b.Fiyat = Convert.ToInt64(d["FiyatKurus"]);
                b.Kampanya = EczaneServisi.Sayi(d["KampanyaYuzde"]);
                b.Alis = Convert.ToInt64(d["AlisKurus"]);
                b.Skt = EczaneServisi.Tarih(d["SonKullanma"]);
                b.Tedarikci = EczaneServisi.Sayi(d["TedarikciId"]);
                b.Agirlik = 1 + r.Next(9);              // bazı ilaçlar daha çok satılsın
                ilaclar.Add(b);
            }

            List<int[]> hastalar = new List<int[]>();     // Id, SGK indirim yüzdesi
            foreach (DataRow d in vt.Sorgu("SELECT Id, SgkTuru FROM Hastalar").Rows)
                hastalar.Add(new int[] { EczaneServisi.Sayi(d["Id"]),
                    ReceteliIlac.SgkIndirimYuzdesi((SgkTuru)Enum.Parse(typeof(SgkTuru), (string)d["SgkTuru"])) });

            AcikReceteler(vt, r, bugun, ilaclar, hastalar);
            SatisGecmisi(vt, r, bugun, ilaclar, hastalar);
            Siparisler(vt, r, bugun, ilaclar);
        }

        /// <summary>Satış ekranında denenebilecek, henüz kullanılmamış geçerli reçeteler (R-1004 ... R-1008).</summary>
        private static void AcikReceteler(VeriTabani vt, Random r, DateTime bugun, List<IlacBilgi> ilaclar, List<int[]> hastalar)
        {
            for (int n = 0; n < 5; n++)
            {
                vt.Calistir("INSERT INTO Receteler (ReceteNo, HastaId, Doktor, Tarih) VALUES (?,?,?,?)",
                    "R-" + (1004 + n), hastalar[5 + n * 3][0], Doktorlar[n % Doktorlar.Length], bugun.AddDays(-r.Next(5)));
                int id = vt.SonId;
                foreach (IlacBilgi i in Sec(r, ilaclar, true, bugun, 1 + r.Next(3)))
                    vt.Calistir("INSERT INTO ReceteKalemleri (ReceteId, IlacId, Adet) VALUES (?,?,?)", id, i.Id, 1 + r.Next(2));
            }
        }

        private static void SatisGecmisi(VeriTabani vt, Random r, DateTime bugun, List<IlacBilgi> ilaclar, List<int[]> hastalar)
        {
            int[] kasiyerler = { 1, 2, 2, 2, 3, 3 };
            int receteNo = 5000;
            for (int g = 89; g >= 0; g--)
            {
                DateTime gun = bugun.AddDays(-g);
                int sayi = 9 + r.Next(9) + (89 - g) / 20;
                if (gun.DayOfWeek == DayOfWeek.Sunday) sayi /= 2;
                else if (gun.DayOfWeek == DayOfWeek.Saturday) sayi = sayi * 3 / 4;

                List<DateTime> saatler = new List<DateTime>();
                for (int n = 0; n < sayi; n++) saatler.Add(gun.AddMinutes(9 * 60 + r.Next(11 * 60)).AddSeconds(r.Next(60)));
                saatler.Sort();

                foreach (DateTime saat in saatler)
                {
                    if (saat > DateTime.Now) break;          // bugünün henüz gelmemiş saatleri
                    bool receteli = r.Next(100) < 30;
                    int[] hasta = hastalar[r.Next(hastalar.Count)];
                    List<IlacBilgi> sepet = Sec(r, ilaclar, receteli, gun, receteli ? 1 + r.Next(2) : 1 + r.Next(3));
                    if (sepet.Count == 0) continue;
                    bool iade = g > 0 && r.Next(100) < 2;

                    object receteId = null;
                    if (receteli)
                    {
                        vt.Calistir("INSERT INTO Receteler (ReceteNo, HastaId, Doktor, Tarih, Kullanildi) VALUES (?,?,?,?,?)",
                            "R-" + (receteNo++), hasta[0], Doktorlar[r.Next(Doktorlar.Length)], gun.AddDays(-r.Next(3)), iade ? 0 : 1);
                        receteId = vt.SonId;
                    }

                    int[] adetler = new int[sepet.Count];
                    long[] birimler = new long[sepet.Count];
                    long toplam = 0;
                    for (int n = 0; n < sepet.Count; n++)
                    {
                        adetler[n] = r.Next(100) < 75 ? 1 : 2 + r.Next(2);
                        birimler[n] = new Fiyat(sepet[n].Fiyat).Indir(receteli ? hasta[1] : sepet[n].Kampanya).Kurus;
                        toplam += birimler[n] * adetler[n];
                        if (receteli)
                            vt.Calistir("INSERT INTO ReceteKalemleri (ReceteId, IlacId, Adet) VALUES (?,?,?)", receteId, sepet[n].Id, adetler[n]);
                    }

                    int kasiyer = kasiyerler[r.Next(kasiyerler.Length)];
                    vt.Calistir("INSERT INTO Satislar (Tarih, KullaniciId, ReceteId, ToplamKurus, OdemeTuru, Durum, IadeTarihi) VALUES (?,?,?,?,?,?,?)",
                        saat.ToString(Zaman), kasiyer, receteId, toplam, r.Next(100) < 58 ? "Kart" : "Nakit",
                        iade ? "Iade" : "Tamam", iade ? saat.AddHours(2).ToString(Zaman) : null);
                    int satisId = vt.SonId;

                    for (int n = 0; n < sepet.Count; n++)
                    {
                        IlacBilgi i = sepet[n];
                        vt.Calistir("INSERT INTO SatisKalemleri (SatisId, IlacId, Adet, BirimFiyatKurus, SgkKurus, AlisKurus) VALUES (?,?,?,?,?,?)",
                            satisId, i.Id, adetler[n], birimler[n], receteli ? i.Fiyat - birimler[n] : 0, i.Alis);
                        Hareket(vt, saat, i.Id, "Satis", -adetler[n], "Satış no " + satisId, kasiyer);
                        if (iade) Hareket(vt, saat.AddHours(2), i.Id, "Iade", adetler[n], "Satış no " + satisId + " iadesi", 2);
                    }
                }
            }
        }

        /// <summary>Haftalık teslim alınmış siparişler ve teslim bekleyen iki sipariş.</summary>
        private static void Siparisler(VeriTabani vt, Random r, DateTime bugun, List<IlacBilgi> ilaclar)
        {
            for (int n = 0; n < 14; n++)
            {
                bool bekliyor = n >= 12;
                int tedarikci = 1 + n % 5;
                DateTime tarih = bekliyor ? bugun.AddDays(n - 13).AddHours(10) : bugun.AddDays(-88 + n * 7).AddHours(11);
                DateTime teslim = tarih.AddDays(2).AddHours(4);
                vt.Calistir("INSERT INTO Siparisler (TedarikciId, Tarih, KullaniciId, Durum, TeslimTarihi) VALUES (?,?,?,?,?)",
                    tedarikci, tarih.ToString(Zaman), 1 + n % 2, bekliyor ? "Bekliyor" : "Teslim", bekliyor ? null : teslim.ToString(Zaman));
                int id = vt.SonId;

                List<IlacBilgi> aday = ilaclar.FindAll(delegate(IlacBilgi i) { return i.Tedarikci == tedarikci; });
                int kalem = Math.Min(aday.Count, 3 + r.Next(4));
                for (int k = 0; k < kalem; k++)
                {
                    IlacBilgi i = aday[r.Next(aday.Count)];
                    aday.Remove(i);
                    int adet = 10 * (2 + r.Next(5));
                    vt.Calistir("INSERT INTO SiparisKalemleri (SiparisId, IlacId, Adet, AlisKurus) VALUES (?,?,?,?)", id, i.Id, adet, i.Alis);
                    if (!bekliyor) Hareket(vt, teslim, i.Id, "Siparis", adet, "Sipariş no " + id, 1 + n % 2);
                }
            }
        }

        /// <summary>Verilen günde son kullanma tarihi geçmemiş, ağırlığa göre seçilmiş farklı ilaçlar.</summary>
        private static List<IlacBilgi> Sec(Random r, List<IlacBilgi> ilaclar, bool receteli, DateTime gun, int adet)
        {
            List<IlacBilgi> aday = ilaclar.FindAll(delegate(IlacBilgi i) { return i.Receteli == receteli && i.Skt >= gun; });
            List<IlacBilgi> secilen = new List<IlacBilgi>();
            while (secilen.Count < adet && aday.Count > 0)
            {
                int toplam = 0;
                foreach (IlacBilgi i in aday) toplam += i.Agirlik;
                int x = r.Next(toplam);
                foreach (IlacBilgi i in aday)
                {
                    x -= i.Agirlik;
                    if (x < 0) { secilen.Add(i); aday.Remove(i); break; }
                }
            }
            return secilen;
        }

        private static void Hareket(VeriTabani vt, DateTime t, int ilacId, string tur, int adet, string aciklama, int kullanici)
        {
            vt.Calistir("INSERT INTO StokHareketleri (Tarih, IlacId, Tur, Adet, Aciklama, KullaniciId) VALUES (?,?,?,?,?,?)",
                t.ToString(Zaman), ilacId, tur, adet, aciklama, kullanici);
        }

        /// <summary>Kontrol basamakları doğru, uydurma TC kimlik numarası üretir.</summary>
        private static string TcUret(int n)
        {
            string ilk9 = (100020137 + n * 1379).ToString();
            int tek = 0, cift = 0;
            for (int i = 0; i < 9; i++) { if (i % 2 == 0) tek += ilk9[i] - '0'; else cift += ilk9[i] - '0'; }
            int onuncu = ((tek * 7 - cift) % 10 + 10) % 10;
            int toplam = tek + cift + onuncu;
            return ilk9 + onuncu + (toplam % 10);
        }
    }
}
