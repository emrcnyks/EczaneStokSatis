using System.Data;
using System.Windows.Forms;

namespace EczaneStokSatis
{
    internal class FrmTedarikci : SayfaFormu
    {
        private readonly DataGridView tablo = Arayuz.Tablo();
        private readonly TextBox ad = new TextBox(), telefon = new TextBox(), adres = new TextBox();
        private int seciliId;

        public FrmTedarikci(EczaneServisi s, Kullanici k) : base(s, k, "Tedarikçi kayıtları")
        {
            FlowLayoutPanel d = new FlowLayoutPanel();
            d.Controls.Add(Arayuz.Dugme("Ekle", delegate { Kaydet(0); }));
            d.Controls.Add(Arayuz.IkinciDugme("Güncelle", delegate { SecimGerekli(); Kaydet(seciliId); }));
            d.Controls.Add(Arayuz.TehlikeDugme("Sil", delegate { SecimGerekli(); if (Arayuz.Sor(ad.Text + " silinsin mi?")) { Servis.TedarikciSil(seciliId); Yenile(); } }));
            Controls.Add(tablo);
            SagPanel(Arayuz.Alanlar("Ad", ad, "Telefon", telefon, "Adres", adres, "", d), 420, "Tedarikçi bilgileri");
            tablo.CellClick += delegate(object o, DataGridViewCellEventArgs e)
            {
                if (e.RowIndex < 0) return;
                DataRow r = Arayuz.Secili(tablo);
                seciliId = EczaneServisi.Sayi(r["Id"]);
                ad.Text = (string)r["Ad"]; telefon.Text = (string)r["Telefon"]; adres.Text = (string)r["Adres"];
            };
            Load += delegate { Arayuz.Dene(Yenile); };
        }

        private void SecimGerekli() { if (seciliId == 0) throw new EczaneException("Önce listeden bir tedarikçi seçin."); }

        private void Kaydet(int id)
        {
            Tedarikci t = new Tedarikci(ad.Text, telefon.Text, adres.Text);
            t.Id = id;
            Servis.TedarikciKaydet(t);
            Yenile();
        }

        private void Yenile()
        {
            seciliId = 0;
            ad.Text = telefon.Text = adres.Text = "";
            tablo.DataSource = Servis.Tedarikciler();
            Arayuz.Gizle(tablo, "Id");
        }
    }
}
