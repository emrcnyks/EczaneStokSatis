using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace EczaneStokSatis
{
    /// <summary>
    /// Raporlar: soldan rapor seçilir, üstten tarih aralığı verilir. Her rapor CSV olarak Excel'e aktarılabilir.
    /// İade edilen satışlar satış raporlarına dahil edilmez.
    /// </summary>
    internal class FrmRapor : SayfaFormu
    {
        /// <summary>Bu kadar gün veya daha az kaldıysa satır kırmızı, 30 güne kadar sarı olur.</summary>
        private const int KirmiziGun = 7, SariGun = 30;

        private readonly DataGridView tablo = Arayuz.Tablo();
        private readonly CubukGrafik grafik = new CubukGrafik();
        private readonly Panel grafikKutusu = new Panel();
        private readonly DateTimePicker bas = Arayuz.Tarih(DateTime.Today.AddDays(-29)), bit = Arayuz.Tarih(DateTime.Today);
        private readonly Label ozet = Arayuz.Yazi("");
        private readonly FlowLayoutPanel tarihSeridi;
        private readonly Dictionary<string, MenuDugmesi> dugmeler = new Dictionary<string, MenuDugmesi>();
        private readonly Dictionary<string, Action> raporlar = new Dictionary<string, Action>();
        private readonly Dictionary<string, bool> tarihli = new Dictionary<string, bool>();
        private string aktif;

        public FrmRapor(EczaneServisi s, Kullanici k) : base(s, k, "Raporlar")
        {
            FlowLayoutPanel liste = new FlowLayoutPanel();
            liste.Dock = DockStyle.Left;
            liste.Width = 214;
            liste.FlowDirection = FlowDirection.TopDown;
            liste.WrapContents = false;
            liste.BackColor = Color.FromArgb(249, 250, 251);
            liste.Padding = new Padding(0, 8, 0, 0);

            Ekle(liste, "donem", Ikon.Rapor, "Dönem özeti", true, Donem);
            Ekle(liste, "cok", Ikon.Satis, "En çok satılanlar", true, EnCok);
            Ekle(liste, "kullanici", Ikon.Kullanici, "Kullanıcıya göre", true, KullaniciRaporu);
            Ekle(liste, "dagilim", Ikon.Para, "Tür ve ödeme", true, Dagilim);
            Ekle(liste, "gunluk", Ikon.Takvim, "Günlük satış (bitiş günü)", true, Gunluk);
            Ekle(liste, "skt", Ikon.Uyari, "SKT (30 gün)", false, Skt);
            Ekle(liste, "kritik", Ikon.Ilac, "Kritik stok", false, Kritik);
            Ekle(liste, "deger", Ikon.Yedek, "Stok değeri", false, StokDegeri);
            Ekle(liste, "hareket", Ikon.Gecmis, "Stok hareketleri", true, Hareketler);

            grafikKutusu.Dock = DockStyle.Top;
            grafikKutusu.Height = 230;
            grafikKutusu.Padding = new Padding(8, 4, 16, 4);
            grafikKutusu.Controls.Add(grafik);

            ozet.ForeColor = Arayuz.Metin;
            ozet.Font = new Font("Segoe UI Semibold", 9.5f);
            tarihSeridi = Arayuz.Serit(Arayuz.Yazi("Başlangıç:"), bas, Arayuz.Yazi("Bitiş:"), bit,
                Arayuz.Dugme("Göster", delegate { Calistir(); }),
                Arayuz.IkinciDugme("Bugün", delegate { Aralik(DateTime.Today); }),
                Arayuz.IkinciDugme("Son 7 gün", delegate { Aralik(DateTime.Today.AddDays(-6)); }),
                Arayuz.IkinciDugme("Son 30 gün", delegate { Aralik(DateTime.Today.AddDays(-29)); }),
                Arayuz.IkinciDugme("Bu ay", delegate { Aralik(new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1)); }));
            FlowLayoutPanel ozetSeridi = Arayuz.Serit(ozet);
            ozetSeridi.Height = 40;
            Button aktar = Arayuz.IkinciDugme("Excel'e aktar (CSV)", delegate { Arayuz.CsvAktar(tablo, "rapor_" + aktif); });
            Panel ust = new Panel();
            ust.Dock = DockStyle.Top;
            ust.Height = 50;
            FlowLayoutPanel sag = new FlowLayoutPanel();
            sag.Dock = DockStyle.Right;
            sag.Width = 190;
            sag.Padding = new Padding(0, 7, 8, 0);
            sag.BackColor = Color.White;
            sag.Controls.Add(aktar);
            ust.Controls.Add(tarihSeridi);
            ust.Controls.Add(sag);

            Controls.Add(tablo);
            Controls.Add(grafikKutusu);
            Controls.Add(ozetSeridi);
            Controls.Add(Arayuz.Cizgi(DockStyle.Top));
            Controls.Add(ust);
            Controls.Add(Arayuz.Cizgi(DockStyle.Left));
            Controls.Add(liste);

            tablo.DataBindingComplete += delegate { Renklendir(); };
            Load += delegate { Sec("donem"); };
        }

        private void Ekle(FlowLayoutPanel liste, string anahtar, string ikon, string yazi, bool tarihGerekir, Action rapor)
        {
            MenuDugmesi d = new MenuDugmesi(ikon, yazi, false);
            d.Width = 214;
            d.Click += delegate { Sec(anahtar); };
            liste.Controls.Add(d);
            dugmeler[anahtar] = d;
            raporlar[anahtar] = rapor;
            tarihli[anahtar] = tarihGerekir;
        }

        private void Sec(string anahtar)
        {
            aktif = anahtar;
            foreach (KeyValuePair<string, MenuDugmesi> d in dugmeler) d.Value.Secili = d.Key == anahtar;
            foreach (Control c in tarihSeridi.Controls) c.Enabled = tarihli[anahtar];
            Calistir();
        }

        private void Aralik(DateTime baslangic)
        {
            bas.Value = baslangic;
            bit.Value = DateTime.Today;
            Calistir();
        }

        private void Calistir()
        {
            if (bit.Value.Date < bas.Value.Date && tarihli[aktif])
            {
                Arayuz.Dene(delegate { throw new EczaneException("Bitiş tarihi başlangıçtan önce olamaz."); });
                return;
            }
            grafikKutusu.Visible = aktif == "donem";
            Arayuz.Dene(raporlar[aktif]);
        }

        private string AralikYazisi()
        {
            return bas.Value.ToString("dd.MM.yyyy") + " – " + bit.Value.ToString("dd.MM.yyyy");
        }

        private void Goster(DataTable t, string yazi)
        {
            tablo.DataSource = t;
            ozet.Text = yazi;
            tablo.ClearSelection();       // seçim rengi kırmızı/sarıyı örtmesin
            Renklendir();
        }

        private static long Topla(DataTable t, string sutun)
        {
            long x = 0;
            foreach (DataRow r in t.Rows) if (r[sutun] != DBNull.Value) x += Convert.ToInt64(r[sutun]);
            return x;
        }

        // ---- Raporlar ----
        private void Donem()
        {
            DataTable t = Servis.DonemOzeti(bas.Value, bit.Value);
            long ciro = Topla(t, "CiroKurus"), sgk = Topla(t, "SgkKurus"), kar = Topla(t, "KarKurus"), satis = Topla(t, "Satis");
            List<string> etiket = new List<string>();
            List<decimal> deger = new List<decimal>();
            foreach (DataRow r in t.Rows)
            {
                etiket.Add(((DateTime)r["Tarih"]).ToString("dd MMM", Arayuz.Tr));
                deger.Add((long)r["CiroKurus"] / 100m);
            }
            grafik.Veri(etiket, deger, delegate(decimal x) { return x.ToString("#,##0", Arayuz.Tr) + " TL"; });

            t = Arayuz.TlYap(Arayuz.TlYap(Arayuz.TlYap(t, "CiroKurus", "Ciro"), "SgkKurus", "SGK payı"), "KarKurus", "Kâr");
            Goster(t, AralikYazisi() + "   Satış: " + satis + "   Ciro: " + Arayuz.Tl(ciro) + "   SGK payı: " + Arayuz.Tl(sgk) +
                      "   Kâr: " + Arayuz.Tl(kar) + "   Günlük ortalama ciro: " + Arayuz.Tl(ciro / Math.Max(1, t.Rows.Count)));
            Arayuz.Gizle(tablo, "Tarih");
            Arayuz.Basliklar(tablo, "Gun", "Gün", "Satis", "Satış");
        }

        private void EnCok()
        {
            DataTable t = Servis.EnCokSatilanlar(bas.Value, bit.Value, 20);
            t = Arayuz.TlYap(Arayuz.TlYap(t, "ToplamKurus", "Ciro"), "KarKurus", "Kâr");
            Goster(t, AralikYazisi() + "   En çok satılan 20 ilaç (kutu adedine göre)");
            Arayuz.Basliklar(tablo, "Ad", "İlaç", "ToplamAdet", "Kutu");
        }

        private void KullaniciRaporu()
        {
            DataTable t = Arayuz.TlYap(Servis.KullaniciSatislari(bas.Value, bit.Value), "CiroKurus", "Ciro");
            foreach (DataRow r in t.Rows) r["Rol"] = Kullanici.RolGoster((string)r["Rol"]);
            Goster(t, AralikYazisi() + "   Kullanıcı başına satış ve ciro");
            Arayuz.Basliklar(tablo, "Kullanici", "Kullanıcı", "Satis", "Satış");
        }

        private void Dagilim()
        {
            DataTable t = Servis.SatisDagilimi(bas.Value, bit.Value);
            t = Arayuz.TlYap(Arayuz.TlYap(Arayuz.TlYap(t, "CiroKurus", "Ciro"), "SgkKurus", "SGK payı"), "KarKurus", "Kâr");
            Goster(t, AralikYazisi() + "   Reçeteli/reçetesiz ve nakit/kart kırılımı. Satış sayısı her grupta ayrı sayılır.");
            Arayuz.Basliklar(tablo, "Ad", "Kırılım", "Satis", "Satış");
        }

        private void Gunluk()
        {
            DataTable t = Servis.GunlukSatis(bit.Value);
            long ciro = 0;
            int tamam = 0;
            foreach (DataRow r in t.Rows)
                if ((string)r["Durum"] == "Tamam") { ciro += Convert.ToInt64(r["ToplamKurus"]); tamam++; }
            Goster(Arayuz.TlYap(t, "ToplamKurus", "Tutar"), bit.Value.ToString("dd.MM.yyyy dddd", Arayuz.Tr) + ": " + tamam + " satış, ciro " + Arayuz.Tl(ciro));
            Arayuz.Basliklar(tablo, "SatisNo", "Satış no", "Kullanici", "Kullanıcı", "Odeme", "Ödeme");
        }

        private void Skt()
        {
            Goster(Arayuz.TarihYap(Servis.SktRaporu(SariGun), "SonKullanma", "dd.MM.yyyy"), "Kırmızı: süresi geçmiş veya " + KirmiziGun + " gün ve altı.   Sarı: " + SariGun + " gün içinde dolacak.");
            Arayuz.Basliklar(tablo, "StokMiktari", "Stok", "SonKullanma", "Son kullanma", "KalanGun", "Kalan gün");
        }

        private void Kritik()
        {
            DataTable t = Servis.KritikStoklar();
            Goster(t, t.Rows.Count + " ilaç kritik seviyede. Sipariş vermek için Siparişler sayfasında \"Kritik stokları ekle\" düğmesini kullanın.");
            Arayuz.Basliklar(tablo, "StokMiktari", "Stok", "KritikStok", "Kritik seviye", "Tedarikci", "Tedarikçi");
        }

        private void StokDegeri()
        {
            DataTable t = Servis.StokDegeri();
            long alis = Topla(t, "AlisDegeriKurus"), satis = Topla(t, "SatisDegeriKurus"), kutu = Topla(t, "StokMiktari");
            t = Arayuz.TlYap(Arayuz.TlYap(Arayuz.TlYap(Arayuz.TlYap(t, "AlisKurus", "Alış"), "FiyatKurus", "Satış fiyatı"),
                "AlisDegeriKurus", "Stok alış değeri"), "SatisDegeriKurus", "Stok satış değeri");
            Goster(t, kutu + " kutu   Alış değeri: " + Arayuz.Tl(alis) + "   Satış değeri: " + Arayuz.Tl(satis) +
                      "   Olası brüt kâr: " + Arayuz.Tl(satis - alis));
            Arayuz.Basliklar(tablo, "StokMiktari", "Stok");
        }

        private void Hareketler()
        {
            DataTable t = Arayuz.TarihYap(Servis.StokHareketleri(bas.Value, bit.Value), "Tarih", "dd.MM.yyyy HH:mm");
            long giren = 0, cikan = 0;
            foreach (DataRow r in t.Rows) { long a = Convert.ToInt64(r["Adet"]); if (a > 0) giren += a; else cikan -= a; }
            Goster(t, AralikYazisi() + "   " + t.Rows.Count + " hareket   Giren: " + giren + " kutu   Çıkan: " + cikan + " kutu");
            Arayuz.Basliklar(tablo, "Ilac", "İlaç", "Tur", "Tür", "Aciklama", "Açıklama", "Kullanici", "Kullanıcı");
            if (tablo.Columns.Contains("Ilac")) tablo.Columns["Ilac"].FillWeight = 200;
        }

        private void Renklendir()
        {
            if (aktif == "skt" && tablo.Columns.Contains("KalanGun"))
                foreach (DataGridViewRow g in tablo.Rows)
                    g.DefaultCellStyle.BackColor = Convert.ToInt32(g.Cells["KalanGun"].Value) <= KirmiziGun ? Arayuz.Kirmizi : Arayuz.Sari;
            if (aktif == "hareket" && tablo.Columns.Contains("Adet"))
                foreach (DataGridViewRow g in tablo.Rows)
                    g.Cells["Adet"].Style.ForeColor = Convert.ToInt64(g.Cells["Adet"].Value) < 0 ? Arayuz.Tehlike : Arayuz.Ana;
            if (aktif == "gunluk") FrmAnaSayfa.IadeleriSoldur(tablo);
        }
    }
}
