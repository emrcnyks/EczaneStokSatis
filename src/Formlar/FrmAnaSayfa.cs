using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace EczaneStokSatis
{
    /// <summary>Günün özeti: kartlar, son 14 günün cirosu, kritik stok, son satışlar ve SKT yaklaşanlar.</summary>
    internal class FrmAnaSayfa : SayfaFormu
    {
        private readonly OzetKarti ciro = new OzetKarti("Bugünkü ciro"), satis = new OzetKarti("Bugünkü satış"),
            kritik = new OzetKarti("Kritik stok"), skt = new OzetKarti("Son kullanma (30 gün)"), siparis = new OzetKarti("Bekleyen sipariş");
        private readonly CubukGrafik grafik = new CubukGrafik();
        private readonly DataGridView kritikTablo = Arayuz.Tablo(), sonSatislar = Arayuz.Tablo(), sktTablo = Arayuz.Tablo();

        public FrmAnaSayfa(EczaneServisi s, Kullanici k, Action<string> git) : base(s, k, "Ana sayfa")
        {
            BackColor = Arayuz.Zemin;
            Padding = new Padding(12);

            ciro.Click += delegate { git("gecmis"); };
            satis.Click += delegate { git("gecmis"); };
            kritik.Click += delegate { git(k.KayitDegistirebilir ? "siparis" : "ilac"); };
            skt.Click += delegate { git("ilac"); };
            siparis.Click += delegate { git(k.KayitDegistirebilir ? "siparis" : "recete"); };

            TableLayoutPanel kartlar = Izgara(5, 1);
            kartlar.Controls.AddRange(new Control[] { ciro, satis, kritik, skt, siparis });

            TableLayoutPanel orta = Izgara(2, 1, 62);
            orta.Controls.Add(new Kutu("Son 14 günün cirosu", grafik));
            orta.Controls.Add(new Kutu("Kritik stoktaki ilaçlar", kritikTablo));

            TableLayoutPanel alt = Izgara(2, 1, 62);
            alt.Controls.Add(new Kutu("Son satışlar", sonSatislar));
            alt.Controls.Add(new Kutu("Son kullanma tarihi yaklaşanlar", sktTablo));

            TableLayoutPanel kok = new TableLayoutPanel();
            kok.Dock = DockStyle.Fill;
            kok.ColumnCount = 1;
            kok.RowCount = 3;
            kok.RowStyles.Add(new RowStyle(SizeType.Absolute, 122));
            kok.RowStyles.Add(new RowStyle(SizeType.Percent, 52));
            kok.RowStyles.Add(new RowStyle(SizeType.Percent, 48));
            kok.Controls.Add(kartlar, 0, 0);
            kok.Controls.Add(orta, 0, 1);
            kok.Controls.Add(alt, 0, 2);
            Controls.Add(kok);

            sktTablo.DataBindingComplete += delegate { SktRenklendir(); };
            sonSatislar.DataBindingComplete += delegate { IadeleriSoldur(sonSatislar); sonSatislar.ClearSelection(); };
            kritikTablo.DataBindingComplete += delegate { kritikTablo.ClearSelection(); };
            Load += delegate { Arayuz.Dene(Yenile); };
        }

        /// <summary>Eşit sütunlu ızgara. ilkYuzde verilirse iki sütun ilkYuzde / kalan olarak bölünür.</summary>
        private static TableLayoutPanel Izgara(int sutun, int satir, int ilkYuzde = 0)
        {
            TableLayoutPanel t = new TableLayoutPanel();
            t.Dock = DockStyle.Fill;
            t.Margin = new Padding(0);
            t.ColumnCount = sutun;
            t.RowCount = satir;
            for (int i = 0; i < sutun; i++)
                t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, ilkYuzde > 0 ? (i == 0 ? ilkYuzde : 100 - ilkYuzde) : 100f / sutun));
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            return t;
        }

        private void Yenile()
        {
            PanoOzeti p = Servis.Pano();
            ciro.Ayarla(Arayuz.Tl(p.BugunCiro), "Kâr " + Arayuz.Tl(p.BugunKar) + "  ·  Dün " + Arayuz.Tl(p.DunCiro), Arayuz.Ana);
            satis.Ayarla(p.BugunSatis.ToString(), "bugün tamamlanan satış", Arayuz.Ana);
            kritik.Ayarla(p.KritikStok.ToString(), p.KritikStok > 0 ? "ilaç kritik seviyede, sipariş verin" : "tüm stoklar yeterli",
                          p.KritikStok > 0 ? Arayuz.Uyari : Arayuz.Ana);
            skt.Ayarla(p.SktYaklasan.ToString(), p.SktYaklasan > 0 ? "ilacın süresi doluyor veya geçti" : "yaklaşan son kullanma yok",
                       p.SktYaklasan > 0 ? Arayuz.Tehlike : Arayuz.Ana);
            siparis.Ayarla(p.BekleyenSiparis.ToString(), "Açık reçete: " + p.BekleyenRecete, Arayuz.Ana);

            DataTable d = Servis.DonemOzeti(DateTime.Today.AddDays(-13), DateTime.Today);
            List<string> etiket = new List<string>();
            List<decimal> deger = new List<decimal>();
            foreach (DataRow r in d.Rows)
            {
                etiket.Add(((DateTime)r["Tarih"]).ToString("dd MMM", Arayuz.Tr));
                deger.Add((long)r["CiroKurus"] / 100m);
            }
            grafik.Veri(etiket, deger, delegate(decimal x) { return x.ToString("#,##0", Arayuz.Tr) + " TL"; });

            kritikTablo.DataSource = Servis.KritikStoklar();
            kritikTablo.ClearSelection();
            Arayuz.Gizle(kritikTablo, "Barkod", "Tedarikci", "Telefon");
            Arayuz.Basliklar(kritikTablo, "Ad", "İlaç", "StokMiktari", "Stok", "KritikStok", "Kritik");
            Genislik(kritikTablo, "Ad", 260);

            DataTable son = Arayuz.TlYap(Servis.SatisGecmisi(DateTime.Today.AddDays(-7), DateTime.Today), "ToplamKurus", "Tutar");
            while (son.Rows.Count > 12) son.Rows.RemoveAt(son.Rows.Count - 1);
            sonSatislar.DataSource = Arayuz.TarihYap(son, "Tarih", "dd.MM HH:mm");
            sonSatislar.ClearSelection();
            Arayuz.Gizle(sonSatislar, "ReceteNo", "Hasta");
            Arayuz.Basliklar(sonSatislar, "SatisNo", "No", "Kullanici", "Kullanıcı", "Odeme", "Ödeme");

            sktTablo.DataSource = Arayuz.TarihYap(Servis.SktRaporu(30), "SonKullanma", "dd.MM.yyyy");
            Arayuz.Gizle(sktTablo, "Barkod");
            Arayuz.Basliklar(sktTablo, "Ad", "İlaç", "StokMiktari", "Stok", "SonKullanma", "SKT", "KalanGun", "Kalan gün");
            Genislik(sktTablo, "Ad", 230);
            Genislik(sktTablo, "StokMiktari", 60);
            Genislik(sktTablo, "SonKullanma", 120);
            Genislik(sktTablo, "KalanGun", 70);
        }

        private static void Genislik(DataGridView g, string sutun, int agirlik)
        {
            if (g.Columns.Contains(sutun)) g.Columns[sutun].FillWeight = agirlik;
        }

        private void SktRenklendir()
        {
            foreach (DataGridViewRow r in sktTablo.Rows)
                r.DefaultCellStyle.BackColor = Convert.ToInt32(r.Cells["KalanGun"].Value) <= 7 ? Arayuz.Kirmizi : Arayuz.Sari;
            sktTablo.ClearSelection();
        }

        /// <summary>İade edilmiş satışları soluk ve üstü çizili gösterir.</summary>
        internal static void IadeleriSoldur(DataGridView g)
        {
            if (!g.Columns.Contains("Durum")) return;
            foreach (DataGridViewRow r in g.Rows)
                if ((string)r.Cells["Durum"].Value != "Tamam")
                {
                    r.DefaultCellStyle.ForeColor = Arayuz.Soluk;
                    r.DefaultCellStyle.Font = new Font(Arayuz.YaziTipi, FontStyle.Strikeout);
                }
        }
    }
}
