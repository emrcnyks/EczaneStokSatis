using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace EczaneStokSatis
{
    /// <summary>İlaç ekleme, güncelleme, silme, arama ve stok girişi.</summary>
    internal class FrmIlac : SayfaFormu
    {
        private readonly DataGridView tablo = Arayuz.Tablo();
        private readonly TextBox ara = new TextBox(), barkod = new TextBox(), ad = new TextBox(), etken = new TextBox(), fiyat = new TextBox();
        private readonly CheckBox receteli = new CheckBox();
        private readonly NumericUpDown kampanya = Arayuz.Sayi(0, 90, 0), stok = Arayuz.Sayi(0, 100000, 0),
                                       kritik = Arayuz.Sayi(0, 100000, 10), giris = Arayuz.Sayi(1, 10000, 10);
        private readonly DateTimePicker skt = new DateTimePicker();
        private readonly ComboBox tedarikci = Arayuz.Liste();
        private int seciliId;

        public FrmIlac(EczaneServisi s, Kullanici k) : base(s, k, "İlaç yönetimi")
        {
            ara.Width = 260;
            ara.TextChanged += delegate { Arayuz.Dene(Yenile); };
            skt.Format = DateTimePickerFormat.Short;
            skt.Value = DateTime.Today.AddYears(1);
            receteli.Text = "Reçeteyle satılır";
            receteli.CheckedChanged += delegate { kampanya.Enabled = !receteli.Checked; if (receteli.Checked) kampanya.Value = 0; };
            tedarikci.DisplayMember = "Ad";
            tedarikci.ValueMember = "Id";
            tedarikci.DataSource = s.Tedarikciler();

            Controls.Add(tablo);
            if (k.KayitDegistirebilir)
            {
                FlowLayoutPanel d = new FlowLayoutPanel();
                d.Controls.Add(Arayuz.Dugme("Ekle", delegate { Servis.IlacEkle(Oku(), TedarikciId()); Temizle(); Yenile(); }));
                d.Controls.Add(Arayuz.Dugme("Güncelle", delegate { SecimGerekli(); Servis.IlacGuncelle(seciliId, Oku(), TedarikciId()); Yenile(); }));
                d.Controls.Add(Arayuz.Dugme("Sil", delegate { SecimGerekli(); if (Arayuz.Sor(ad.Text + " silinsin mi?")) { Servis.IlacSil(seciliId); Temizle(); Yenile(); } }));
                d.Controls.Add(Arayuz.Dugme("Temizle", delegate { Temizle(); }));
                SagPanel(Arayuz.Alanlar("Barkod", barkod, "Ad", ad, "Etken madde", etken, "Tür", receteli, "Fiyat (TL)", fiyat,
                    "Kampanya %", kampanya, "Stok", stok, "Kritik stok", kritik, "Son kullanma", skt, "Tedarikçi", tedarikci, "", d), 400);
                Controls.Add(Arayuz.Serit(Arayuz.Yazi("Ara (ad, barkod, etken madde):"), ara, giris,
                    Arayuz.Dugme("Stok girişi", delegate { SecimGerekli(); Stok y = Servis.StokGirisi(seciliId, (int)giris.Value); Yenile(); Arayuz.Bilgi("Yeni stok: " + y); })));
            }
            else Controls.Add(Arayuz.Serit(Arayuz.Yazi("Ara (ad, barkod, etken madde):"), ara));

            tablo.CellClick += delegate(object o, DataGridViewCellEventArgs e) { if (e.RowIndex >= 0) Arayuz.Dene(Doldur); };
            tablo.DataBindingComplete += delegate { Renklendir(); };
            Load += delegate { Arayuz.Dene(Yenile); };
        }

        private int? TedarikciId() { return tedarikci.SelectedValue == null ? (int?)null : Convert.ToInt32(tedarikci.SelectedValue); }

        private void SecimGerekli() { if (seciliId == 0) throw new EczaneException("Önce listeden bir ilaç seçin."); }

        private Ilac Oku()
        {
            return EczaneServisi.IlacOlustur(barkod.Text, ad.Text, etken.Text, receteli.Checked,
                Fiyat.TldenOlustur(Arayuz.TlOku(fiyat.Text)), (int)kampanya.Value, (int)stok.Value, (int)kritik.Value, skt.Value);
        }

        private void Doldur()
        {
            DataRow r = Arayuz.Secili(tablo);
            seciliId = EczaneServisi.Sayi(r["Id"]);
            barkod.Text = (string)r["Barkod"];
            ad.Text = (string)r["Ad"];
            etken.Text = (string)r["EtkenMadde"];
            receteli.Checked = (string)r["Tür"] == "Reçeteli";
            fiyat.Text = ((string)r["Fiyat"]).Replace(" TL", "").Replace(".", "");
            kampanya.Value = Convert.ToDecimal(r["KampanyaYuzde"]);
            stok.Value = Convert.ToDecimal(r["StokMiktari"]);
            kritik.Value = Convert.ToDecimal(r["KritikStok"]);
            skt.Value = EczaneServisi.Tarih(r["SonKullanma"]);
            if (r["TedarikciId"] != DBNull.Value) tedarikci.SelectedValue = r["TedarikciId"];
        }

        private void Temizle()
        {
            seciliId = 0;
            barkod.Text = ad.Text = etken.Text = fiyat.Text = "";
            receteli.Checked = false;
            kampanya.Value = stok.Value = 0;
            kritik.Value = 10;
            skt.Value = DateTime.Today.AddYears(1);
        }

        private void Yenile()
        {
            DataTable t = Arayuz.TlYap(Servis.IlacAra(ara.Text), "FiyatKurus", "Fiyat");
            t.Columns.Add("Tür", typeof(string));
            foreach (DataRow r in t.Rows) r["Tür"] = EczaneServisi.Sayi(r["Receteli"]) == 1 ? "Reçeteli" : "Reçetesiz";
            tablo.DataSource = t;
            Arayuz.Gizle(tablo, "Id", "Receteli", "TedarikciId", "KritikStok", "KampanyaYuzde", "Tedarikci");
            Arayuz.Basliklar(tablo, "EtkenMadde", "Etken madde", "StokMiktari", "Stok", "SonKullanma", "Son kullanma");
            Renklendir();
        }

        /// <summary>Süresi geçmiş satır kırmızı, kritik stok sarı.</summary>
        private void Renklendir()
        {
            string bugun = DateTime.Today.ToString("yyyy-MM-dd");
            foreach (DataGridViewRow g in tablo.Rows)
            {
                DataRow r = ((DataRowView)g.DataBoundItem).Row;
                if (string.CompareOrdinal((string)r["SonKullanma"], bugun) < 0) g.DefaultCellStyle.BackColor = Arayuz.Kirmizi;
                else if (EczaneServisi.Sayi(r["StokMiktari"]) <= EczaneServisi.Sayi(r["KritikStok"])) g.DefaultCellStyle.BackColor = Arayuz.Sari;
            }
        }
    }
}
