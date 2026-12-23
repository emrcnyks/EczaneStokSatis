using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace EczaneStokSatis
{
    /// <summary>Sol menü ve sayfa alanı. Menü, kullanıcının rolüne göre oluşur.</summary>
    internal class FrmAna : Form
    {
        private readonly Panel alan = new Panel();
        private readonly Label baslik = new Label();
        private readonly FlowLayoutPanel menu = new FlowLayoutPanel();

        public FrmAna(EczaneServisi s, Kullanici k, string logDosyasi)
        {
            Text = "Eczane Stok ve Satış Sistemi - " + k.Ad + " (" + k.Rol + ")";
            ClientSize = new Size(1120, 640);
            MinimumSize = new Size(1000, 600);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9.5f);

            menu.Dock = DockStyle.Left;
            menu.Width = 150;
            menu.BackColor = Arayuz.Ana;
            menu.FlowDirection = FlowDirection.TopDown;
            menu.WrapContents = false;
            menu.Padding = new Padding(6, 10, 0, 0);

            baslik.Dock = DockStyle.Top;
            baslik.Height = 40;
            baslik.Font = new Font("Segoe UI", 13f, FontStyle.Bold);
            baslik.TextAlign = ContentAlignment.MiddleLeft;
            baslik.Padding = new Padding(10, 0, 0, 0);
            alan.Dock = DockStyle.Fill;

            Controls.Add(alan);
            Controls.Add(baslik);
            Controls.Add(menu);

            Ekle("Satış", delegate { return new FrmSatis(s, k, logDosyasi); });
            Ekle("İlaçlar", delegate { return new FrmIlac(s, k); });
            Ekle("Reçeteler", delegate { return new FrmRecete(s, k); });
            Ekle("Hastalar", delegate { return new FrmHasta(s, k); });
            if (k.KayitDegistirebilir) Ekle("Tedarikçiler", delegate { return new FrmTedarikci(s, k); });
            Ekle("Raporlar", delegate { return new FrmRapor(s, k); });
            if (k.YoneticiMi) menu.Controls.Add(Arayuz.Dugme("Yedek al", delegate { YedekAl(s); }));

            Goster(new FrmSatis(s, k, logDosyasi));
        }

        private void Ekle(string yazi, Func<Form> uret)
        {
            menu.Controls.Add(Arayuz.Dugme(yazi, delegate { Goster(uret()); }));
        }

        private void Goster(Form f)
        {
            foreach (Control c in alan.Controls) c.Dispose();
            alan.Controls.Clear();
            baslik.Text = f.Text;
            alan.Controls.Add(f);
            f.Show();
        }

        private void YedekAl(EczaneServisi s)
        {
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Filter = "Veritabanı yedeği (*.db)|*.db";
                d.FileName = "eczane_yedek_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".db";
                if (d.ShowDialog() != DialogResult.OK) return;
                s.Yedekle(d.FileName);
                Arayuz.Bilgi("Yedek alındı: " + Path.GetFileName(d.FileName));
            }
        }
    }
}
