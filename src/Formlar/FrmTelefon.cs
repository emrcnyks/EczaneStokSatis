using System;
using System.Drawing;
using System.Windows.Forms;

namespace EczaneStokSatis
{
    /// <summary>Telefondan okunan kodu kabul eden sayfalar (Satış, İlaçlar).</summary>
    internal interface IKodAlici
    {
        /// <summary>Kodu işler, telefona gösterilecek mesajı döndürür. Sorun varsa EczaneException fırlatır.</summary>
        string KodOkundu(Karekod kod);

        /// <summary>Sonucu sayfada da gösterir (mesaj kutusu açmadan).</summary>
        void KodSonucunuGoster(string mesaj, bool tamam);
    }

    /// <summary>Telefonu bağlamak için QR kodu, adımları ve son okunan kodları gösterir.</summary>
    internal class FrmTelefon : Form
    {
        private readonly ListBox gecmis = new ListBox();

        public FrmTelefon(TelefonSunucusu sunucu)
        {
            Text = "Telefonu okuyucu olarak kullan";
            ClientSize = new Size(780, 520);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Font = Arayuz.YaziTipi;
            BackColor = Color.White;

            PictureBox qr = new PictureBox();
            qr.Image = QrKod.Resim(sunucu.Adres, 8);
            qr.SizeMode = PictureBoxSizeMode.Zoom;
            qr.Location = new Point(24, 20);
            qr.Size = new Size(310, 310);

            TextBox adres = new TextBox();
            adres.ReadOnly = true;
            adres.BorderStyle = BorderStyle.None;
            adres.BackColor = Color.White;
            adres.Text = sunucu.Adres;
            adres.Font = new Font("Segoe UI", 8.5f);
            adres.ForeColor = Arayuz.Soluk;
            adres.Location = new Point(28, 338);
            adres.Width = 306;

            Label baslik = new Label();
            baslik.Text = "Telefonunuzu bağlayın";
            baslik.Font = new Font("Segoe UI Semibold", 14f);
            baslik.ForeColor = Arayuz.Metin;
            baslik.AutoSize = true;
            baslik.Location = new Point(360, 20);

            Label adimlar = new Label();
            adimlar.Text =
                "1.  Telefon ile bu bilgisayar aynı Wi-Fi ağında olsun.\n\n" +
                "2.  Telefonun kamerasıyla soldaki QR kodu okutun ve açılan bağlantıya dokunun.\n\n" +
                "3.  \"Bağlantınız gizli değil\" uyarısı çıkarsa Gelişmiş → Devam et deyin. " +
                "Sertifika bu bilgisayarda üretildiği için uyarı normaldir.\n\n" +
                "4.  Kamera iznini verin. Bilgisayarda Satış veya İlaçlar sayfası açıkken ilaç kutusundaki kodu okutun.";
            adimlar.ForeColor = Arayuz.Metin;
            adimlar.Location = new Point(362, 58);
            adimlar.Size = new Size(395, 230);

            Label ipucu = new Label();
            ipucu.Text = "Bağlanamazsanız: Windows Güvenlik Duvarı sorarsa \"Özel ağlar\" için izin verin." +
                (sunucu.DigerAdresler.Count > 0 ? "  Diğer adres: " + sunucu.DigerAdresler[0] : "");
            ipucu.ForeColor = Arayuz.Soluk;
            ipucu.Font = new Font("Segoe UI", 8.75f);
            ipucu.Location = new Point(362, 288);
            ipucu.Size = new Size(395, 44);

            Label sonKodlar = new Label();
            sonKodlar.Text = "Son okunan kodlar";
            sonKodlar.Font = new Font("Segoe UI Semibold", 10f);
            sonKodlar.AutoSize = true;
            sonKodlar.Location = new Point(24, 372);

            gecmis.Location = new Point(24, 398);
            gecmis.Size = new Size(733, 70);
            gecmis.BorderStyle = BorderStyle.FixedSingle;
            gecmis.IntegralHeight = false;

            Button kapat = Arayuz.IkinciDugme("Kapat", delegate { Hide(); });
            kapat.Location = new Point(657, 476);
            Label not = Arayuz.Yazi("Pencere kapansa da okuyucu çalışmaya devam eder.");
            not.ForeColor = Arayuz.Soluk;
            not.AutoSize = true;
            not.Location = new Point(24, 484);

            Controls.AddRange(new Control[] { qr, adres, baslik, adimlar, ipucu, sonKodlar, gecmis, kapat, not });
            FormClosing += delegate(object o, FormClosingEventArgs e)
            {
                if (e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); }
            };
        }

        public void Ekle(string satir)
        {
            gecmis.Items.Insert(0, DateTime.Now.ToString("HH:mm:ss") + "   " + satir);
            while (gecmis.Items.Count > 50) gecmis.Items.RemoveAt(gecmis.Items.Count - 1);
        }
    }

    /// <summary>Bir metnin QR kodunu büyük gösterir (ör. telefonla denemek için örnek karekod).</summary>
    internal class FrmKodGoster : Form
    {
        public FrmKodGoster(string baslik, string metin, string aciklama)
        {
            Text = baslik;
            ClientSize = new Size(420, 520);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Font = Arayuz.YaziTipi;
            BackColor = Color.White;

            PictureBox qr = new PictureBox();
            qr.Image = QrKod.Resim(metin, 8);
            qr.SizeMode = PictureBoxSizeMode.Zoom;
            qr.Location = new Point(40, 16);
            qr.Size = new Size(340, 340);

            Label l = new Label();
            l.Text = aciklama;
            l.ForeColor = Arayuz.Metin;
            l.Location = new Point(24, 366);
            l.Size = new Size(372, 100);

            Button kapat = Arayuz.IkinciDugme("Kapat", delegate { Close(); });
            kapat.Location = new Point(300, 474);
            Controls.AddRange(new Control[] { qr, l, kapat });
        }
    }
}
