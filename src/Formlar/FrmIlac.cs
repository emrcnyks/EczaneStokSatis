using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace EczaneStokSatis
{
    /// <summary>İlaç ekleme, güncelleme, silme, arama ve stok girişi.</summary>
    internal class FrmIlac : SayfaFormu, IKodAlici
    {
        private readonly DataGridView tablo = Arayuz.Tablo();
        private readonly TextBox ara = new TextBox(), barkod = new TextBox(), ad = new TextBox(), etken = new TextBox(), fiyat = new TextBox(), alis = new TextBox();
        private readonly CheckBox receteli = new CheckBox();
        private readonly NumericUpDown kampanya = Arayuz.Sayi(0, 90, 0), stok = Arayuz.Sayi(0, 100000, 0),
                                       kritik = Arayuz.Sayi(0, 100000, 10), giris = Arayuz.Sayi(1, 10000, 10);
        private readonly DateTimePicker skt = new DateTimePicker();
        private readonly ComboBox tedarikci = Arayuz.Liste();
        private int seciliId;
        private readonly Label telefonBilgi = Arayuz.Yazi("");

        public FrmIlac(EczaneServisi s, Kullanici k, Action telefonAc = null) : base(s, k, "İlaç yönetimi")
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
                d.Controls.Add(Arayuz.IkinciDugme("Güncelle", delegate { SecimGerekli(); Servis.IlacGuncelle(seciliId, Oku(), TedarikciId()); Yenile(); }));
                d.Controls.Add(Arayuz.TehlikeDugme("Sil", delegate { SecimGerekli(); if (Arayuz.Sor(ad.Text + " silinsin mi?")) { Servis.IlacSil(seciliId); Temizle(); Yenile(); } }));
                d.Controls.Add(Arayuz.IkinciDugme("Temizle", delegate { Temizle(); }));
                SagPanel(Arayuz.Alanlar("Barkod", barkod, "Ad", ad, "Etken madde", etken, "Tür", receteli, "Satış fiyatı (TL)", fiyat,
                    "Alış fiyatı (TL)", alis, "Kampanya %", kampanya, "Stok", stok, "Kritik stok", kritik, "Son kullanma", skt,
                    "Tedarikçi", tedarikci, "", d), 420, "İlaç bilgileri");
                Controls.Add(Arayuz.Serit(Arayuz.Yazi("Ara (ad, barkod, etken madde):"), ara, Arayuz.Yazi("   Seçili ilaca giriş adedi:"), giris,
                    Arayuz.Dugme("Stok girişi", delegate { SecimGerekli(); Stok y = Servis.StokGirisi(seciliId, (int)giris.Value, Kullanici); Yenile(); Arayuz.Bilgi("Yeni stok: " + y); })));
            }
            else Controls.Add(Arayuz.Serit(Arayuz.Yazi("Ara (ad, barkod, etken madde):"), ara));

            FlowLayoutPanel kodSeridi = Arayuz.Serit(Arayuz.IkinciDugme("Örnek karekod göster", delegate { OrnekKarekod(); }));
            if (telefonAc != null) kodSeridi.Controls.Add(Arayuz.IkinciDugme("Telefonla okut", delegate { telefonAc(); }));
            kodSeridi.Controls.Add(telefonBilgi);
            telefonBilgi.AutoSize = true;
            telefonBilgi.Margin = new Padding(8, 10, 3, 3);
            kodSeridi.Dock = DockStyle.Bottom;
            Controls.Add(kodSeridi);
            tablo.BringToFront();

            tablo.CellClick += delegate(object o, DataGridViewCellEventArgs e) { if (e.RowIndex >= 0) Arayuz.Dene(Doldur); };
            tablo.DataBindingComplete += delegate { Renklendir(); };
            Load += delegate { Arayuz.Dene(Yenile); };
        }

        /// <summary>Seçili ilaç için kutudakine benzer bir deneme karekodu gösterir; telefonla okutulabilir.</summary>
        private void OrnekKarekod()
        {
            DataRow r = Arayuz.Secili(tablo);
            Random rnd = new Random();
            DateTime skt = (DateTime)r["SonKullanma"];
            string seri = "SN" + rnd.Next(10000000, 99999999), parti = "P" + skt.ToString("yyMM") + rnd.Next(10, 99);
            string kod = Karekod.Olustur((string)r["Barkod"], seri, parti, skt);
            using (FrmKodGoster f = new FrmKodGoster("Örnek karekod - " + r["Ad"], kod,
                r["Ad"] + "\nSKT " + skt.ToString("dd.MM.yyyy") + " · parti " + parti + " · seri " + seri +
                "\n\nSatış sayfası açıkken bu kodu telefonla okutun. Gerçek kutularda aynı bilgiler DataMatrix karekodda bulunur."))
                f.ShowDialog(this);
        }

        /// <summary>Telefondan okunan kod: ilaç listede seçilir; kayıtlı değilse barkod yeni ilaç formuna yazılır.</summary>
        public string KodOkundu(Karekod kod)
        {
            DataRow r = Servis.IlacBarkodla(kod.Barkod);
            ara.Text = "";
            if (r == null)
            {
                if (!Kullanici.KayitDegistirebilir) throw new EczaneException("Bu barkodla kayıtlı ilaç yok: " + kod.Barkod);
                Temizle();
                barkod.Text = kod.Barkod;
                if (kod.SonKullanma.HasValue && kod.SonKullanma.Value >= DateTime.Today) skt.Value = kod.SonKullanma.Value;
                ad.Focus();
                return "Kayıtlı ilaç yok. Barkod" + (kod.SonKullanma.HasValue ? " ve SKT" : "") +
                       " yeni ilaç formuna yazıldı; bilgileri doldurup Ekle'ye basın.";
            }
            foreach (DataGridViewRow g in tablo.Rows)
                if (EczaneServisi.Sayi(((DataRowView)g.DataBoundItem).Row["Id"]) == EczaneServisi.Sayi(r["Id"]))
                {
                    tablo.CurrentCell = g.Cells["Ad"];
                    break;
                }
            if (Kullanici.KayitDegistirebilir) Doldur();
            string mesaj = r["Ad"] + " bulundu, stok " + r["StokMiktari"] + ".";
            if (kod.KarekodMu)
            {
                mesaj += " Kutu: " + kod.Ozet() + ".";
                if (kod.SonKullanma.HasValue && kod.SonKullanma.Value != EczaneServisi.Tarih(r["SonKullanma"]))
                    mesaj += " Kayıttaki SKT farklı: " + EczaneServisi.Tarih(r["SonKullanma"]).ToString("dd.MM.yyyy") + ".";
            }
            return mesaj;
        }

        public void KodSonucunuGoster(string mesaj, bool tamam)
        {
            telefonBilgi.Text = "Telefon: " + mesaj;
            telefonBilgi.ForeColor = tamam ? Arayuz.Ana : Arayuz.Tehlike;
        }

        private int? TedarikciId() { return tedarikci.SelectedValue == null ? (int?)null : Convert.ToInt32(tedarikci.SelectedValue); }

        private void SecimGerekli() { if (seciliId == 0) throw new EczaneException("Önce listeden bir ilaç seçin."); }

        private Ilac Oku()
        {
            Ilac i = EczaneServisi.IlacOlustur(barkod.Text, ad.Text, etken.Text, receteli.Checked,
                Fiyat.TldenOlustur(Arayuz.TlOku(fiyat.Text)), (int)kampanya.Value, (int)stok.Value, (int)kritik.Value, skt.Value);
            i.AlisFiyati = alis.Text.Trim() == "" ? new Fiyat(0) : Fiyat.TldenOlustur(Arayuz.TlOku(alis.Text));
            return i;
        }

        private void Doldur()
        {
            DataRow r = Arayuz.Secili(tablo);
            seciliId = EczaneServisi.Sayi(r["Id"]);
            barkod.Text = (string)r["Barkod"];
            ad.Text = (string)r["Ad"];
            etken.Text = (string)r["EtkenMadde"];
            receteli.Checked = (string)r["Tür"] == "Reçeteli";
            fiyat.Text = ((decimal)r["Fiyat"]).ToString("0.00", Arayuz.Tr);
            alis.Text = ((decimal)r["Alış"]).ToString("0.00", Arayuz.Tr);
            kampanya.Value = Convert.ToDecimal(r["KampanyaYuzde"]);
            stok.Value = Convert.ToDecimal(r["StokMiktari"]);
            kritik.Value = Convert.ToDecimal(r["KritikStok"]);
            skt.Value = (DateTime)r["SonKullanma"];
            if (r["TedarikciId"] != DBNull.Value) tedarikci.SelectedValue = r["TedarikciId"];
        }

        private void Temizle()
        {
            seciliId = 0;
            barkod.Text = ad.Text = etken.Text = fiyat.Text = alis.Text = "";
            receteli.Checked = false;
            kampanya.Value = stok.Value = 0;
            kritik.Value = 10;
            skt.Value = DateTime.Today.AddYears(1);
        }

        private void Yenile()
        {
            DataTable t = Arayuz.TlYap(Arayuz.TlYap(Servis.IlacAra(ara.Text), "FiyatKurus", "Fiyat"), "AlisKurus", "Alış");
            t.Columns.Add("Tür", typeof(string));
            foreach (DataRow r in t.Rows) r["Tür"] = EczaneServisi.Sayi(r["Receteli"]) == 1 ? "Reçeteli" : "Reçetesiz";
            tablo.DataSource = Arayuz.TarihYap(t, "SonKullanma", "dd.MM.yyyy");
            Arayuz.Gizle(tablo, "Id", "Receteli", "TedarikciId", "KritikStok", "KampanyaYuzde", "Tedarikci");
            Arayuz.Basliklar(tablo, "EtkenMadde", "Etken madde", "StokMiktari", "Stok", "SonKullanma", "Son kullanma");
            Arayuz.Agirlik(tablo, "Barkod", 120, "Ad", 190, "StokMiktari", 60, "Tür", 80);
            Renklendir();
        }

        /// <summary>Süresi geçmiş satır kırmızı, kritik stok sarı.</summary>
        private void Renklendir() { Arayuz.IlaclariRenklendir(tablo); }
    }
}
