using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace EczaneStokSatis
{
    /// <summary>Tedarikçiye sipariş verme, kritik stok önerisi, mal kabul (teslim alma) ve iptal.</summary>
    internal class FrmSiparis : SayfaFormu
    {
        private readonly DataGridView siparisler = Arayuz.Tablo(), kalemler = Arayuz.Tablo(), taslakTablo = Arayuz.Tablo();
        private readonly ComboBox tedarikci = Arayuz.Liste(), ilac = Arayuz.Liste();
        private readonly NumericUpDown adet = Arayuz.Sayi(1, 10000, 10);
        private readonly TextBox alis = new TextBox();
        private readonly Label toplam = Arayuz.Yazi(""), kalemBaslik = Arayuz.Baslik("Sipariş ayrıntısı");
        private Siparis taslak;

        public FrmSiparis(EczaneServisi s, Kullanici k) : base(s, k, "Siparişler ve mal kabul")
        {
            // Sol: sipariş listesi ve seçili siparişin kalemleri
            Panel alt = new Panel();
            alt.Dock = DockStyle.Bottom;
            alt.Height = 240;
            alt.Controls.Add(kalemler);
            alt.Controls.Add(kalemBaslik);
            alt.Controls.Add(Arayuz.Cizgi(DockStyle.Top));
            Controls.Add(siparisler);
            Controls.Add(alt);
            Controls.Add(Arayuz.Serit(
                Arayuz.Dugme("Teslim al", delegate { TeslimAl(); }),
                Arayuz.TehlikeDugme("Siparişi iptal et", delegate { Iptal(); }),
                Arayuz.Yazi("  Sarı satırlar teslim bekliyor. Teslim alınan ilaçlar stoğa girer ve alış fiyatı güncellenir.")));

            // Sağ: yeni sipariş
            tedarikci.DisplayMember = ilac.DisplayMember = "Ad";
            tedarikci.ValueMember = ilac.ValueMember = "Id";
            tedarikci.DataSource = s.Tedarikciler();
            tedarikci.SelectedIndexChanged += delegate { Arayuz.Dene(TedarikciDegisti); };
            ilac.SelectedIndexChanged += delegate
            {
                DataRowView r = ilac.SelectedItem as DataRowView;
                if (r != null) alis.Text = (Convert.ToInt64(r["AlisKurus"]) / 100m).ToString("0.00", Arayuz.Tr);
            };

            FlowLayoutPanel oneri = new FlowLayoutPanel();
            oneri.Controls.Add(Arayuz.IkinciDugme("Kritik stokları ekle", delegate { KritikleriEkle(); }));
            oneri.Controls.Add(Arayuz.Dugme("Satır ekle", delegate { SatirEkle(); }));
            TableLayoutPanel alanlar = Arayuz.Alanlar("Tedarikçi", tedarikci, "İlaç", ilac, "Adet", adet, "Alış fiyatı (TL)", alis, "", oneri);
            alanlar.Dock = DockStyle.Top;
            alanlar.Height = 4 * 36 + 84 + 24;

            FlowLayoutPanel son = new FlowLayoutPanel();
            son.Dock = DockStyle.Bottom;
            son.Height = 96;
            son.FlowDirection = FlowDirection.TopDown;
            son.Padding = new Padding(10, 6, 10, 0);
            toplam.AutoSize = true;
            toplam.Font = new Font("Segoe UI Semibold", 12f);
            toplam.Margin = new Padding(3, 0, 3, 6);
            FlowLayoutPanel dugmeler = new FlowLayoutPanel();
            dugmeler.AutoSize = true;
            dugmeler.Controls.Add(Arayuz.Dugme("Siparişi oluştur", delegate { Olustur(); }));
            dugmeler.Controls.Add(Arayuz.IkinciDugme("Satırı çıkar", delegate { SatirCikar(); }));
            dugmeler.Controls.Add(Arayuz.IkinciDugme("Temizle", delegate { YeniTaslak(); }));
            son.Controls.Add(toplam);
            son.Controls.Add(dugmeler);

            Panel sag = new Panel();
            sag.Dock = DockStyle.Fill;
            Panel tabloKutusu = new Panel();
            tabloKutusu.Dock = DockStyle.Fill;
            tabloKutusu.Padding = new Padding(12, 0, 12, 0);
            tabloKutusu.Controls.Add(taslakTablo);
            sag.Controls.Add(tabloKutusu);
            sag.Controls.Add(son);
            sag.Controls.Add(alanlar);
            SagPanel(sag, 470, "Yeni sipariş");

            siparisler.SelectionChanged += delegate { Arayuz.Dene(KalemleriGoster); };
            siparisler.DataBindingComplete += delegate { Renklendir(); };
            Load += delegate { Arayuz.Dene(delegate { TedarikciDegisti(); Yenile(); }); };
        }

        private int TedarikciId() { return tedarikci.SelectedValue == null ? 0 : Convert.ToInt32(tedarikci.SelectedValue); }

        private void TedarikciDegisti()
        {
            if (TedarikciId() == 0) return;
            ilac.DataSource = Servis.TedarikciIlaclari(TedarikciId());
            YeniTaslak();
        }

        private void YeniTaslak()
        {
            taslak = TedarikciId() == 0 ? null : new Siparis(TedarikciId());
            TaslakYenile();
        }

        private void KritikleriEkle()
        {
            if (taslak == null) throw new EczaneException("Tedarikçi seçin.");
            DataTable t = Servis.SiparisOnerisi(taslak.TedarikciId);
            if (t.Rows.Count == 0) { Arayuz.Bilgi("Bu tedarikçinin kritik seviyede ve siparişi verilmemiş ilacı yok."); return; }
            foreach (DataRow r in t.Rows)
                taslak.KalemEkle(new SiparisKalemi(EczaneServisi.Sayi(r["Id"]), (string)r["Ad"], EczaneServisi.Sayi(r["Onerilen"]),
                                                   new Fiyat(Convert.ToInt64(r["AlisKurus"]))));
            TaslakYenile();
        }

        private void SatirEkle()
        {
            if (taslak == null) throw new EczaneException("Tedarikçi seçin.");
            if (ilac.SelectedValue == null) throw new EczaneException("İlaç seçin.");
            taslak.KalemEkle(new SiparisKalemi(Convert.ToInt32(ilac.SelectedValue), ilac.Text, (int)adet.Value,
                                               Fiyat.TldenOlustur(Arayuz.TlOku(alis.Text))));
            TaslakYenile();
        }

        private void SatirCikar()
        {
            if (taslak == null) return;
            int id = EczaneServisi.Sayi(Arayuz.Secili(taslakTablo)["IlacId"]);
            taslak.Kalemler.RemoveAll(delegate(SiparisKalemi x) { return x.IlacId == id; });
            TaslakYenile();
        }

        private void TaslakYenile()
        {
            DataTable t = new DataTable();
            t.Columns.Add("IlacId", typeof(int));
            t.Columns.Add("İlaç", typeof(string));
            t.Columns.Add("Adet", typeof(int));
            t.Columns.Add("Alış", typeof(decimal));
            t.Columns.Add("Tutar", typeof(decimal));
            if (taslak != null)
                foreach (SiparisKalemi k in taslak.Kalemler)
                    t.Rows.Add(k.IlacId, k.IlacAdi, k.Adet, k.AlisFiyati.Tl, k.Tutar.Tl);
            taslakTablo.DataSource = t;
            Arayuz.Gizle(taslakTablo, "IlacId");
            if (taslakTablo.Columns.Contains("İlaç")) taslakTablo.Columns["İlaç"].FillWeight = 220;
            toplam.Text = "Toplam: " + (taslak == null ? new Fiyat(0) : taslak.Toplam) + "  (" + t.Rows.Count + " kalem)";
        }

        private void Olustur()
        {
            if (taslak == null) throw new EczaneException("Tedarikçi seçin.");
            int no = Servis.SiparisOlustur(taslak, Kullanici);
            YeniTaslak();
            Yenile();
            Arayuz.Bilgi("Sipariş no " + no + " oluşturuldu. Ürünler gelince listeden seçip \"Teslim al\" deyin.");
        }

        private int SeciliNo() { return EczaneServisi.Sayi(Arayuz.Secili(siparisler)["SiparisNo"]); }

        private void TeslimAl()
        {
            int no = SeciliNo();
            if (!Arayuz.Sor(no + " numaralı sipariş teslim alınsın mı?\nKalemler stoğa girecek.")) return;
            int kutu = Servis.SiparisTeslimAl(no, Kullanici);
            Yenile();
            Arayuz.Bilgi(no + " numaralı sipariş teslim alındı: " + kutu + " kutu stoğa girdi.");
        }

        private void Iptal()
        {
            int no = SeciliNo();
            if (!Arayuz.Sor(no + " numaralı sipariş iptal edilsin mi?")) return;
            Servis.SiparisIptal(no, Kullanici);
            Yenile();
        }

        private void Yenile()
        {
            DataTable t = Arayuz.TlYap(Servis.Siparisler(), "ToplamKurus", "Tutar");
            siparisler.DataSource = Arayuz.TarihYap(Arayuz.TarihYap(t, "Tarih", "dd.MM.yyyy HH:mm"), "Teslim", "dd.MM.yyyy HH:mm");
            Arayuz.Basliklar(siparisler, "SiparisNo", "Sipariş no", "Tedarikci", "Tedarikçi", "Kullanici", "Kullanıcı");
            Arayuz.Agirlik(siparisler, "SiparisNo", 75, "Tarih", 130, "Tedarikci", 170, "Kalem", 60, "Teslim", 130);
            KalemleriGoster();
        }

        private void KalemleriGoster()
        {
            if (siparisler.CurrentRow == null) { kalemler.DataSource = null; return; }
            DataRow r = Arayuz.Secili(siparisler);
            int no = EczaneServisi.Sayi(r["SiparisNo"]);
            kalemler.DataSource = Arayuz.TlYap(Arayuz.TlYap(Servis.SiparisKalemleriGetir(no), "AlisKurus", "Alış"), "TutarKurus", "Tutar");
            Arayuz.Basliklar(kalemler, "Ad", "İlaç", "StokMiktari", "Şu anki stok");
            Arayuz.Agirlik(kalemler, "Ad", 220);
            kalemBaslik.Text = "Sipariş no " + no + "  ·  " + r["Tedarikci"] + "  ·  " + r["Durum"];
        }

        private void Renklendir()
        {
            foreach (DataGridViewRow g in siparisler.Rows)
            {
                string d = (string)g.Cells["Durum"].Value;
                if (d == "Bekliyor") g.DefaultCellStyle.BackColor = Arayuz.Sari;
                else if (d != "Teslim alındı") g.DefaultCellStyle.ForeColor = Arayuz.Soluk;
            }
        }
    }
}
