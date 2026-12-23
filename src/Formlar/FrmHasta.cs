using System;
using System.Data;
using System.Windows.Forms;

namespace EczaneStokSatis
{
    internal class FrmHasta : SayfaFormu
    {
        private readonly DataGridView tablo = Arayuz.Tablo();
        private readonly TextBox ara = new TextBox(), ad = new TextBox(), tc = new TextBox(), telefon = new TextBox();
        private readonly ComboBox sgk = Arayuz.Liste();

        public FrmHasta(EczaneServisi s, Kullanici k) : base(s, k, "Hasta kayıtları")
        {
            tc.MaxLength = 11;
            ara.Width = 240;
            ara.TextChanged += delegate { Arayuz.Dene(Yenile); };
            foreach (SgkTuru t in Enum.GetValues(typeof(SgkTuru))) sgk.Items.Add(t);
            sgk.SelectedIndex = 0;
            FlowLayoutPanel d = new FlowLayoutPanel();
            d.Controls.Add(Arayuz.Dugme("Hasta ekle", delegate
            {
                // Telefon ve SGK girilmediyse kısa kurucu, girildiyse uzun kurucu kullanılır.
                bool kisa = telefon.Text.Trim() == "" && (SgkTuru)sgk.SelectedItem == SgkTuru.Yok;
                Servis.HastaEkle(kisa ? new Hasta(ad.Text, tc.Text)
                                      : new Hasta(ad.Text, tc.Text, telefon.Text, (SgkTuru)sgk.SelectedItem));
                ad.Text = tc.Text = telefon.Text = "";
                sgk.SelectedIndex = 0;
                Yenile();
            }));
            Controls.Add(tablo);
            Controls.Add(Arayuz.Serit(Arayuz.Yazi("Ara (ad, TC, telefon):"), ara));
            SagPanel(Arayuz.Alanlar("Ad soyad", ad, "TC kimlik no", tc, "Telefon", telefon, "SGK türü", sgk, "", d), 400, "Yeni hasta");
            Load += delegate { Arayuz.Dene(Yenile); };
        }

        private void Yenile()
        {
            DataTable t = Servis.Hastalar();
            string a = EczaneServisi.Sade(ara.Text);
            if (a != "")
            {
                DataTable s = t.Clone();
                foreach (DataRow r in t.Rows)
                    if (EczaneServisi.Sade(r["Ad"]).Contains(a) || ((string)r["Tc"]).Contains(a) || EczaneServisi.Sade(r["Telefon"]).Contains(a))
                        s.ImportRow(r);
                t = s;
            }
            tablo.DataSource = t;
            Arayuz.Gizle(tablo, "Id");
            Arayuz.Basliklar(tablo, "Tc", "TC kimlik no", "SgkTuru", "SGK türü");
        }
    }
}
