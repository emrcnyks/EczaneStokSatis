using System;
using System.Windows.Forms;

namespace EczaneStokSatis
{
    internal class FrmHasta : SayfaFormu
    {
        private readonly DataGridView tablo = Arayuz.Tablo();
        private readonly TextBox ad = new TextBox(), tc = new TextBox(), telefon = new TextBox();
        private readonly ComboBox sgk = Arayuz.Liste();

        public FrmHasta(EczaneServisi s, Kullanici k) : base(s, k, "Hasta kayıtları")
        {
            tc.MaxLength = 11;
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
            SagPanel(Arayuz.Alanlar("Ad soyad", ad, "TC kimlik no", tc, "Telefon", telefon, "SGK türü", sgk, "", d), 380);
            Load += delegate { Arayuz.Dene(Yenile); };
        }

        private void Yenile()
        {
            tablo.DataSource = Servis.Hastalar();
            Arayuz.Gizle(tablo, "Id");
            Arayuz.Basliklar(tablo, "Tc", "TC kimlik no", "SgkTuru", "SGK türü");
        }
    }
}
