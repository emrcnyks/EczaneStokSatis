using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace EczaneStokSatis
{
    /// <summary>Satış akışı: ilaç ara, reçete kontrol et, sat, stoktan düş.</summary>
    internal class FrmSatis : SayfaFormu, IKodAlici
    {
        private readonly DataGridView ilaclar = Arayuz.Tablo(), sepetTablo = Arayuz.Tablo();
        private readonly TextBox ara = new TextBox(), receteNo = new TextBox();
        private readonly NumericUpDown adet = Arayuz.Sayi(1, 1000, 1);
        private readonly Label toplam = new Label(), receteBilgi = Arayuz.Yazi("Reçete yok");
        private readonly RadioButton nakit = new RadioButton(), kart = new RadioButton();
        private readonly Label ipucu = Arayuz.Yazi("   Enter: seçili ilacı sepete ekler.  Kırmızı: SKT geçmiş, sarı: kritik stok.");
        private readonly List<Ilac> sepet = new List<Ilac>();
        private readonly string log;
        private Recete recete;

        public FrmSatis(EczaneServisi s, Kullanici k, string logDosyasi, Action telefonAc = null) : base(s, k, "Satış")
        {
            log = logDosyasi;
            ara.Width = 220;
            ara.TextChanged += delegate { Arayuz.Dene(IlaclariYenile); };
            ara.KeyDown += delegate(object o, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Arayuz.Dene(SepeteEkle); }
            };

            Panel alt = new Panel();
            alt.Dock = DockStyle.Bottom;
            alt.Height = 300;
            toplam.Font = new Font("Segoe UI Semibold", 15f);
            toplam.ForeColor = Arayuz.AnaKoyu;
            nakit.Text = "Nakit";
            kart.Text = "Kart";
            nakit.Checked = true;
            alt.Controls.Add(sepetTablo);
            FlowLayoutPanel son = Arayuz.Serit(toplam, Arayuz.Yazi("   Ödeme:"), nakit, kart,
                Arayuz.Dugme("Satışı tamamla", delegate { Tamamla(); }),
                Arayuz.IkinciDugme("Satırı çıkar", delegate { SatirCikar(); }), Arayuz.TehlikeDugme("Sepeti boşalt", delegate { Bosalt(); }));
            son.Dock = DockStyle.Bottom;
            son.Height = 56;
            son.BackColor = Arayuz.Zemin;
            alt.Controls.Add(son);
            alt.Controls.Add(Arayuz.Serit(Arayuz.Yazi("Reçete no:"), receteNo, Arayuz.IkinciDugme("Reçeteyi getir", delegate { ReceteGetir(); }), receteBilgi));
            alt.Controls.Add(Arayuz.Baslik("Sepet"));
            alt.Controls.Add(Arayuz.Cizgi(DockStyle.Top));

            Controls.Add(ilaclar);
            Controls.Add(alt);
            ipucu.ForeColor = Arayuz.Soluk;
            ipucu.AutoSize = true;
            FlowLayoutPanel ust = Arayuz.Serit(Arayuz.Yazi("İlaç ara:"), ara, Arayuz.Yazi("Adet:"), adet, Arayuz.Dugme("Sepete ekle", delegate { SepeteEkle(); }));
            if (telefonAc != null) ust.Controls.Add(Arayuz.IkinciDugme("Telefonla okut", delegate { telefonAc(); }));
            ust.Controls.Add(ipucu);
            ipucu.Margin = new Padding(3, 10, 3, 3);
            Controls.Add(ust);
            ilaclar.DataBindingComplete += delegate { Arayuz.IlaclariRenklendir(ilaclar); };
            Load += delegate { Arayuz.Dene(delegate { IlaclariYenile(); SepetiYenile(); }); };
        }

        private void IlaclariYenile()
        {
            DataTable t = Arayuz.TlYap(Servis.IlacAra(ara.Text), "FiyatKurus", "Liste fiyatı");
            t.Columns.Add("Tür", typeof(string));
            foreach (DataRow r in t.Rows) r["Tür"] = EczaneServisi.Sayi(r["Receteli"]) == 1 ? "Reçeteli" : "Reçetesiz";
            ilaclar.DataSource = Arayuz.TarihYap(t, "SonKullanma", "dd.MM.yyyy");
            Arayuz.Gizle(ilaclar, "Id", "Receteli", "TedarikciId", "Tedarikci", "KritikStok", "KampanyaYuzde", "AlisKurus");
            Arayuz.Agirlik(ilaclar, "Barkod", 120, "Ad", 200, "StokMiktari", 60, "Tür", 80);
            Arayuz.Basliklar(ilaclar, "EtkenMadde", "Etken madde", "StokMiktari", "Stok", "SonKullanma", "Son kullanma");
        }

        private void ReceteGetir()
        {
            recete = Servis.ReceteGetir(receteNo.Text);
            receteBilgi.Text = recete.Hasta + " - " + recete.Doktor + (recete.GecerliMi() ? "" : "  [GEÇERSİZ]");
            foreach (Ilac i in sepet) ReceteAta(i);
            SepetiYenile();
        }

        private void ReceteAta(Ilac i)
        {
            ReceteliIlac r = i as ReceteliIlac;
            if (r != null) r.Recete = recete;
        }

        private void SepeteEkle()
        {
            SepeteEkle(EczaneServisi.Sayi(Arayuz.Secili(ilaclar)["Id"]), (int)adet.Value);
            adet.Value = 1;
        }

        private Ilac SepeteEkle(int id, int miktar)
        {
            Ilac i = sepet.Find(delegate(Ilac x) { return x.Id == id; });
            int onceki = i == null ? 0 : i.SepetAdedi;
            if (i == null) { i = Servis.IlacGetir(id); ReceteAta(i); }   // SKT geçmişse burada istisna fırlar
            i.SepetAdedi = onceki + miktar;
            try { i.SatisKontrol(); }
            catch (EczaneException) { i.SepetAdedi = onceki; throw; }
            if (onceki == 0) sepet.Add(i);
            SepetiYenile();
            return i;
        }

        /// <summary>
        /// Telefondan okunan kod: ilaç barkodla bulunur, bir kutu sepete eklenir.
        /// Karekoddaki kutu SKT'si geçmişse, kayıttaki tarih ileri olsa bile satış engellenir.
        /// </summary>
        public string KodOkundu(Karekod kod)
        {
            DataRow r = Servis.IlacBarkodla(kod.Barkod);
            if (r == null) throw new EczaneException("Bu barkodla kayıtlı ilaç yok: " + kod.Barkod);
            if (kod.SonKullanma.HasValue && kod.SonKullanma.Value < DateTime.Today)
                throw new SktGecmisException((string)r["Ad"] + " (okutulan kutu)", kod.SonKullanma.Value);
            Ilac i = SepeteEkle(EczaneServisi.Sayi(r["Id"]), 1);
            return i.Ad + " sepete eklendi, sepette " + i.SepetAdedi + " kutu." + (kod.KarekodMu ? " Kutu: " + kod.Ozet() + "." : "") +
                   " Toplam " + Satis.ToplamHesapla(sepet);
        }

        public void KodSonucunuGoster(string mesaj, bool tamam)
        {
            ipucu.Text = "   Telefon: " + mesaj;
            ipucu.ForeColor = tamam ? Arayuz.Ana : Arayuz.Tehlike;
        }

        private void SatirCikar()
        {
            int id = EczaneServisi.Sayi(Arayuz.Secili(sepetTablo)["Id"]);
            sepet.RemoveAll(delegate(Ilac x) { return x.Id == id; });
            SepetiYenile();
        }

        private void Bosalt()
        {
            sepet.Clear();
            recete = null;
            receteNo.Text = "";
            receteBilgi.Text = "Reçete yok";
            nakit.Checked = true;
            SepetiYenile();
        }

        private void SepetiYenile()
        {
            DataTable t = new DataTable();
            t.Columns.Add("Id", typeof(int));
            foreach (string c in new string[] { "İlaç", "Tür", "Adet", "Liste fiyatı", "Satış fiyatı", "Tutar" }) t.Columns.Add(c);
            foreach (Ilac i in sepet)
                t.Rows.Add(i.Id, i.Ad, i is ReceteliIlac ? "Reçeteli" : "Reçetesiz", i.SepetAdedi, i.ListeFiyati,
                           i.SatisFiyatiHesapla(), i.SatisFiyatiHesapla() * i.SepetAdedi);
            sepetTablo.DataSource = t;
            Arayuz.Gizle(sepetTablo, "Id");
            toplam.Text = "Toplam: " + Satis.ToplamHesapla(sepet);
        }

        private void Tamamla()
        {
            if (sepet.Count == 0) throw new EczaneException("Sepet boş.");
            List<string> uyarilar;
            string mesaj;
            int satisNo;
            try
            {
                using (Satis satis = new Satis(Kullanici.Ad, log))   // blok bitince Dispose log yazar
                {
                    satis.Sepet.AddRange(sepet);
                    satis.OdemeTuru = kart.Checked ? "Kart" : "Nakit";
                    uyarilar = Servis.SatisYap(satis, Kullanici);
                    satisNo = satis.Id;
                    mesaj = "Satış no: " + satis.Id + "\nToplam: " + satis.Toplam + " (" + satis.OdemeTuru + ")";
                }
            }
            catch (EczaneException)
            {
                Bosalt();          // Sepetteki stok bilgisi eskimiş olabilir.
                IlaclariYenile();
                throw;
            }
            Bosalt();
            IlaclariYenile();
            if (uyarilar.Count > 0)
                MessageBox.Show(string.Join("\n", uyarilar.ToArray()), "Kritik stok uyarısı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            if (Arayuz.Sor(mesaj + "\n\nFiş yazdırılsın mı?")) FisYazdirici.Goster(Servis, satisNo);
        }
    }
}
