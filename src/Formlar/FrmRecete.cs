using System;
using System.Data;
using System.Windows.Forms;

namespace EczaneStokSatis
{
    /// <summary>Reçete kaydı: hasta, doktor, tarih ve ilaç listesi.</summary>
    internal class FrmRecete : SayfaFormu
    {
        private readonly DataGridView tablo = Arayuz.Tablo();
        private readonly TextBox no = new TextBox(), doktor = new TextBox();
        private readonly ComboBox hasta = Arayuz.Liste(), ilac = Arayuz.Liste();
        private readonly DateTimePicker tarih = new DateTimePicker();
        private readonly NumericUpDown adet = Arayuz.Sayi(1, 100, 1);
        private readonly ListBox liste = new ListBox();
        private readonly System.Collections.Generic.List<int[]> kalemler = new System.Collections.Generic.List<int[]>();

        public FrmRecete(EczaneServisi s, Kullanici k) : base(s, k, "Reçete kayıtları")
        {
            Controls.Add(tablo);
            if (k.KayitDegistirebilir)
            {
                tarih.Format = DateTimePickerFormat.Short;
                tarih.MaxDate = DateTime.Today.AddDays(1).AddSeconds(-1);
                hasta.DisplayMember = ilac.DisplayMember = "Ad";
                hasta.ValueMember = ilac.ValueMember = "Id";
                hasta.DataSource = s.Hastalar();
                DataTable t = s.IlacAra("");
                t.DefaultView.RowFilter = "Receteli = 1";
                ilac.DataSource = t.DefaultView;

                FlowLayoutPanel d = new FlowLayoutPanel();
                d.Controls.Add(Arayuz.Dugme("Listeye ekle", delegate { ListeyeEkle(); }));
                d.Controls.Add(Arayuz.IkinciDugme("Listeyi boşalt", delegate { Bosalt(); }));
                d.Controls.Add(Arayuz.Dugme("Reçeteyi kaydet", delegate { Kaydet(); }));
                TableLayoutPanel alanlar = Arayuz.Alanlar("Reçete no", no, "Hasta", hasta, "Doktor", doktor, "Tarih", tarih,
                                                          "İlaç", ilac, "Adet", adet, "", d);
                liste.Dock = DockStyle.Fill;
                alanlar.Controls.Add(liste, 1, 7);
                SagPanel(alanlar, 420, "Yeni reçete");
            }
            Load += delegate { Arayuz.Dene(Yenile); };
        }

        private void ListeyeEkle()
        {
            if (ilac.SelectedValue == null) throw new EczaneException("İlaç seçin.");
            kalemler.Add(new int[] { Convert.ToInt32(ilac.SelectedValue), (int)adet.Value });
            liste.Items.Add(ilac.Text + " x" + adet.Value);
        }

        private void Bosalt() { kalemler.Clear(); liste.Items.Clear(); }

        private void Kaydet()
        {
            if (hasta.SelectedValue == null) throw new EczaneException("Hasta seçin.");
            Recete r = new Recete(no.Text, Servis.HastaGetir(Convert.ToInt32(hasta.SelectedValue)), doktor.Text, tarih.Value);
            foreach (int[] x in kalemler) r.IlacEkle(x[0], x[1]);
            Servis.ReceteEkle(r);
            no.Text = doktor.Text = "";
            Bosalt();
            Yenile();
        }

        private void Yenile()
        {
            tablo.DataSource = Arayuz.TarihYap(Servis.Receteler(), "Tarih", "dd.MM.yyyy");
            Arayuz.Gizle(tablo, "Id");
            Arayuz.Basliklar(tablo, "ReceteNo", "Reçete no", "Kullanildi", "Kullanıldı", "Ilaclar", "İlaçlar");
            Arayuz.Agirlik(tablo, "ReceteNo", 70, "Kullanildi", 60, "Ilaclar", 280);
        }
    }
}
