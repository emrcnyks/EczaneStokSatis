using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace EczaneStokSatis
{
    /// <summary>Satış akışı: ilaç ara, reçete kontrol et, sat, stoktan düş.</summary>
    internal class FrmSatis : SayfaFormu
    {
        private readonly DataGridView ilaclar = Arayuz.Tablo(), sepetTablo = Arayuz.Tablo();
        private readonly TextBox ara = new TextBox(), receteNo = new TextBox();
        private readonly NumericUpDown adet = Arayuz.Sayi(1, 1000, 1);
        private readonly Label toplam = new Label(), receteBilgi = Arayuz.Yazi("Reçete yok");
        private readonly List<Ilac> sepet = new List<Ilac>();
        private readonly string log;
        private Recete recete;

        public FrmSatis(EczaneServisi s, Kullanici k, string logDosyasi) : base(s, k, "Satış")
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
            alt.Height = 270;
            toplam.Font = new Font("Segoe UI", 13f, FontStyle.Bold);
            alt.Controls.Add(sepetTablo);
            FlowLayoutPanel son = Arayuz.Serit(toplam, Arayuz.Dugme("Satışı tamamla", delegate { Tamamla(); }),
                Arayuz.Dugme("Satırı çıkar", delegate { SatirCikar(); }), Arayuz.Dugme("Sepeti boşalt", delegate { Bosalt(); }));
            son.Dock = DockStyle.Bottom;
            alt.Controls.Add(son);
            alt.Controls.Add(Arayuz.Serit(Arayuz.Yazi("Reçete no:"), receteNo, Arayuz.Dugme("Reçeteyi getir", delegate { ReceteGetir(); }), receteBilgi));

            Controls.Add(ilaclar);
            Controls.Add(alt);
            Controls.Add(Arayuz.Serit(Arayuz.Yazi("İlaç ara:"), ara, Arayuz.Yazi("Adet:"), adet, Arayuz.Dugme("Sepete ekle", delegate { SepeteEkle(); })));
            Load += delegate { Arayuz.Dene(delegate { IlaclariYenile(); SepetiYenile(); }); };
        }

        private void IlaclariYenile()
        {
            DataTable t = Arayuz.TlYap(Servis.IlacAra(ara.Text), "FiyatKurus", "Liste fiyatı");
            t.Columns.Add("Tür", typeof(string));
            foreach (DataRow r in t.Rows) r["Tür"] = EczaneServisi.Sayi(r["Receteli"]) == 1 ? "Reçeteli" : "Reçetesiz";
            ilaclar.DataSource = t;
            Arayuz.Gizle(ilaclar, "Id", "Receteli", "TedarikciId", "Tedarikci", "KritikStok", "KampanyaYuzde");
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
            int id = EczaneServisi.Sayi(Arayuz.Secili(ilaclar)["Id"]);
            Ilac i = sepet.Find(delegate(Ilac x) { return x.Id == id; });
            int onceki = i == null ? 0 : i.SepetAdedi;
            if (i == null) { i = Servis.IlacGetir(id); ReceteAta(i); }   // SKT geçmişse burada istisna fırlar
            i.SepetAdedi = onceki + (int)adet.Value;
            try { i.SatisKontrol(); }
            catch (EczaneException) { i.SepetAdedi = onceki; throw; }
            if (onceki == 0) sepet.Add(i);
            adet.Value = 1;
            SepetiYenile();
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
            try
            {
                using (Satis satis = new Satis(Kullanici.Ad, log))   // blok bitince Dispose log yazar
                {
                    satis.Sepet.AddRange(sepet);
                    uyarilar = Servis.SatisYap(satis, Kullanici);
                    mesaj = "Satış no: " + satis.Id + "\nToplam: " + satis.Toplam;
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
            Arayuz.Bilgi(mesaj);
            if (uyarilar.Count > 0)
                MessageBox.Show(string.Join("\n", uyarilar.ToArray()), "Kritik stok uyarısı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
