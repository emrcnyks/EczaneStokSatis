using System;
using System.Data;
using System.Windows.Forms;

namespace EczaneStokSatis
{
    /// <summary>Tarih aralığına göre satış listesi, satış ayrıntısı, fiş yazdırma ve iade.</summary>
    internal class FrmSatisGecmisi : SayfaFormu
    {
        private readonly DataGridView tablo = Arayuz.Tablo(), detay = Arayuz.Tablo();
        private readonly DateTimePicker bas = Arayuz.Tarih(DateTime.Today.AddDays(-6)), bit = Arayuz.Tarih(DateTime.Today);
        private readonly Label ozet = Arayuz.Yazi(""), detayBaslik = Arayuz.Baslik("Satış ayrıntısı");

        public FrmSatisGecmisi(EczaneServisi s, Kullanici k) : base(s, k, "Satış geçmişi")
        {
            Panel alt = new Panel();
            alt.Dock = DockStyle.Bottom;
            alt.Height = 250;
            alt.Controls.Add(detay);
            FlowLayoutPanel islemler = Arayuz.Serit(Arayuz.IkinciDugme("Fiş yazdır", delegate { FisYazdirici.Goster(Servis, SeciliNo()); }));
            if (k.KayitDegistirebilir) islemler.Controls.Add(Arayuz.TehlikeDugme("İade al", delegate { IadeAl(); }));
            islemler.Dock = DockStyle.Bottom;
            alt.Controls.Add(islemler);
            alt.Controls.Add(detayBaslik);
            alt.Controls.Add(Arayuz.Cizgi(DockStyle.Top));

            Controls.Add(tablo);
            Controls.Add(alt);
            Controls.Add(Arayuz.Serit(ozet));
            Controls.Add(Arayuz.Serit(Arayuz.Yazi("Başlangıç:"), bas, Arayuz.Yazi("Bitiş:"), bit,
                Arayuz.Dugme("Listele", delegate { Yenile(); }),
                Arayuz.IkinciDugme("Bugün", delegate { Aralik(0); }),
                Arayuz.IkinciDugme("Son 7 gün", delegate { Aralik(6); }),
                Arayuz.IkinciDugme("Son 30 gün", delegate { Aralik(29); })));
            ozet.ForeColor = Arayuz.Soluk;

            tablo.SelectionChanged += delegate { Arayuz.Dene(DetayGoster); };
            tablo.DataBindingComplete += delegate { FrmAnaSayfa.IadeleriSoldur(tablo); };
            Load += delegate { Arayuz.Dene(Yenile); };
        }

        private void Aralik(int gun)
        {
            bas.Value = DateTime.Today.AddDays(-gun);
            bit.Value = DateTime.Today;
            Yenile();
        }

        private int SeciliNo() { return EczaneServisi.Sayi(Arayuz.Secili(tablo)["SatisNo"]); }

        private void Yenile()
        {
            DataTable t = Arayuz.TarihYap(Arayuz.TlYap(Servis.SatisGecmisi(bas.Value, bit.Value), "ToplamKurus", "Tutar"), "Tarih", "dd.MM.yyyy HH:mm");
            int tamam = 0, iade = 0;
            decimal ciro = 0;
            foreach (DataRow r in t.Rows)
            {
                if ((string)r["Durum"] == "Tamam") { tamam++; ciro += (decimal)r["Tutar"]; }
                else iade++;
            }
            tablo.DataSource = t;
            Arayuz.Basliklar(tablo, "SatisNo", "Satış no", "Kullanici", "Kullanıcı", "ReceteNo", "Reçete no", "Odeme", "Ödeme");
            ozet.Text = tamam + " satış  ·  ciro " + Arayuz.Tl((long)(ciro * 100)) + (iade > 0 ? "  ·  " + iade + " iade" : "") +
                        "  (iade edilen satışlar ciroya dahil değildir)";
            DetayGoster();
        }

        private void DetayGoster()
        {
            if (tablo.CurrentRow == null) { detay.DataSource = null; detayBaslik.Text = "Satış ayrıntısı"; return; }
            DataRow r = Arayuz.Secili(tablo);
            int no = EczaneServisi.Sayi(r["SatisNo"]);
            DataTable t = Servis.SatisKalemleriGetir(no);
            t = Arayuz.TlYap(Arayuz.TlYap(Arayuz.TlYap(t, "BirimFiyatKurus", "Birim fiyat"), "TutarKurus", "Tutar"), "SgkKurus", "SGK payı");
            detay.DataSource = t;
            Arayuz.Basliklar(detay, "Ad", "İlaç");
            string hasta = (string)r["Hasta"];
            detayBaslik.Text = "Satış no " + no + "  ·  " + ((DateTime)r["Tarih"]).ToString("dd.MM.yyyy HH:mm") + "  ·  " + r["Kullanici"] +
                               (hasta != "" ? "  ·  " + hasta + " (" + r["ReceteNo"] + ")" : "");
        }

        private void IadeAl()
        {
            int no = SeciliNo();
            if (!Arayuz.Sor(no + " numaralı satış iade alınsın mı?\nİlaçlar stoğa geri girer; reçete varsa yeniden kullanılabilir olur.")) return;
            Servis.SatisIade(no, Kullanici);
            Yenile();
            Arayuz.Bilgi(no + " numaralı satış iade alındı.");
        }
    }
}
