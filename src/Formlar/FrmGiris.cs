using System;
using System.Drawing;
using System.Windows.Forms;

namespace EczaneStokSatis
{
    internal class FrmGiris : Form
    {
        private readonly TextBox ad = new TextBox(), sifre = new TextBox();
        private const int KodSuresi = 120;                  // saniye
        private readonly EczaneServisi servis;
        private readonly string sertifika;
        private readonly Panel qrPanel = new Panel(), sure = new Panel();
        private readonly PictureBox qr = new PictureBox();
        private readonly Label qrDurum = new Label();
        private readonly Button telefonla;
        private readonly Timer sayac = new Timer();
        private TelefonSunucusu sunucu;
        private DateTime bitis;
        private int hataliDeneme;

        public Kullanici Giren { get; private set; }

        public FrmGiris(EczaneServisi servis, string sertifikaDosyasi)
        {
            this.servis = servis;
            sertifika = sertifikaDosyasi;
            Text = "Emir Eczanesi - Giriş";
            ClientSize = new Size(780, 450);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            Font = Arayuz.YaziTipi;
            BackColor = Color.White;

            Panel sol = new Panel();
            sol.Dock = DockStyle.Left;
            sol.Width = 330;
            sol.BackColor = Arayuz.Ana;
            sol.Paint += delegate(object o, PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                using (Font f = new Font(Arayuz.IkonFontu, 44f))
                    TextRenderer.DrawText(g, Ikon.Ilac, f, new Point(40, 70), Color.White);
                using (Font f = new Font("Segoe UI Semibold", 26f))
                    TextRenderer.DrawText(g, "Emir Eczanesi", f, new Point(36, 160), Color.White);
                using (Font f = new Font("Segoe UI", 13f))
                    TextRenderer.DrawText(g, "Stok ve Satış Sistemi", f, new Point(40, 210), Color.FromArgb(255, 222, 222));
                string[] ozellikler = { "İlaç stoğu ve son kullanma takibi", "Reçeteli ve reçetesiz satış",
                                        "Sipariş, iade ve raporlar" };
                for (int i = 0; i < ozellikler.Length; i++)
                    TextRenderer.DrawText(g, "•  " + ozellikler[i], Arayuz.YaziTipi, new Point(40, 300 + i * 26), Color.FromArgb(255, 205, 205));
            };

            Label hosgeldin = Etiket("Hoş geldiniz", new Font("Segoe UI Semibold", 20f), Arayuz.Metin, 380, 64);
            Label aciklama = Etiket("Devam etmek için giriş yapın.", Arayuz.YaziTipi, Arayuz.Soluk, 382, 108);
            Label adYazi = Etiket("Kullanıcı adı", Arayuz.YaziTipi, Arayuz.Metin, 382, 158);
            Label sifreYazi = Etiket("Şifre", Arayuz.YaziTipi, Arayuz.Metin, 382, 230);
            foreach (TextBox t in new TextBox[] { ad, sifre })
            {
                t.Font = new Font("Segoe UI", 11.5f);
                t.Width = 350;
                t.BorderStyle = BorderStyle.FixedSingle;
            }
            ad.Location = new Point(384, 182);
            sifre.Location = new Point(384, 254);
            sifre.UseSystemPasswordChar = true;

            Button giris = Arayuz.Dugme("Giriş yap", delegate
            {
                Giren = servis.GirisYap(ad.Text, sifre.Text);
                DialogResult = DialogResult.OK;
            });
            giris.AutoSize = false;
            giris.Size = new Size(350, 42);
            giris.Location = new Point(384, 312);
            AcceptButton = giris;

            telefonla = Arayuz.IkinciDugme("Telefonla gir (QR)", delegate { if (sunucu == null) QrAc(); else QrKapat(); });
            telefonla.AutoSize = false;
            telefonla.Size = new Size(350, 38);
            telefonla.Location = new Point(384, 362);
            QrPaneliKur(sol);

            Label ipucu = Etiket("Deneme hesapları: yonetici, eczaci, kalfa  (şifre: 1234)", new Font("Segoe UI", 8.75f), Arayuz.Soluk, 382, 414);

            Controls.AddRange(new Control[] { hosgeldin, aciklama, adYazi, ad, sifreYazi, sifre, giris, telefonla, ipucu, sol });
            Shown += delegate { ad.Focus(); };
            FormClosed += delegate { QrKapat(); sayac.Dispose(); };
        }

        // ---- Telefonla (QR) giriş ----
        private void QrPaneliKur(Panel sol)
        {
            qrPanel.Dock = DockStyle.Fill;
            qrPanel.BackColor = Arayuz.Ana;
            qrPanel.Visible = false;

            Label baslik = Etiket("Telefonla giriş", new Font("Segoe UI Semibold", 18f), Color.White, 36, 18);
            qr.SizeMode = PictureBoxSizeMode.Zoom;
            qr.BackColor = Color.White;
            qr.Location = new Point(40, 62);
            qr.Size = new Size(250, 250);
            sure.BackColor = Color.White;
            sure.Location = new Point(40, 320);
            sure.Size = new Size(250, 5);
            qrDurum.Font = new Font("Segoe UI", 10f);
            qrDurum.ForeColor = Color.White;
            qrDurum.Location = new Point(37, 336);
            qrDurum.Size = new Size(270, 104);

            qrPanel.Controls.AddRange(new Control[] { baslik, qr, sure, qrDurum });
            sol.Controls.Add(qrPanel);
            sayac.Interval = 250;
            sayac.Tick += delegate
            {
                double kalan = (bitis - DateTime.UtcNow).TotalSeconds;
                if (kalan <= 0) KodYenile();
                else sure.Width = (int)(250 * kalan / KodSuresi);
            };
        }

        private void QrAc()
        {
            sunucu = new TelefonSunucusu(sertifika, this, TelefondanGeldi, GirisSayfasi.Html);
            telefonla.Text = "QR kodu kapat";
            KodGoster();
            qrPanel.Visible = true;
            sayac.Start();
        }

        private void QrKapat()
        {
            sayac.Stop();
            if (sunucu != null) sunucu.Dispose();
            sunucu = null;
            qrPanel.Visible = false;
            telefonla.Text = "Telefonla gir (QR)";
        }

        /// <summary>Süresi dolan veya çok hatalı denenen kodun yerine yenisini üretir.</summary>
        private void KodYenile()
        {
            sunucu.JetonYenile();
            KodGoster();
        }

        private void KodGoster()
        {
            Image eski = qr.Image;
            qr.Image = QrKod.Resim(sunucu.Adres, 8);
            if (eski != null) eski.Dispose();
            hataliDeneme = 0;
            bitis = DateTime.UtcNow.AddSeconds(KodSuresi);
            sure.Width = 250;
            qrDurum.Text = "1.  Telefon aynı Wi-Fi ağında olsun.\n2.  Kamerayla kodu okutun.\n3.  Telefonda Onayla'ya basın.\n" +
                           "Gizlilik uyarısında: Gelişmiş, Devam et.";
        }

        /// <summary>Telefondaki sayfanın istekleri: ilk satır işlem, sonrakiler değerler. Arayüz iş parçacığında çalışır.</summary>
        private KodSonucu TelefondanGeldi(string istek)
        {
            if (sunucu == null || Giren != null) return new KodSonucu(false, "Giriş ekranı kapandı.");
            string[] p = istek.Split('\n');
            string deger = p.Length > 1 ? p[1] : "";
            Kullanici k;
            switch (p[0])
            {
                case "durum":
                    bitis = DateTime.UtcNow.AddSeconds(KodSuresi);     // kullanıcı telefonda işlem yaparken kod değişmesin
                    qrDurum.Text = "Telefon bağlandı.\nTelefonda onay bekleniyor…";
                    k = servis.TelefonKullanicisi(deger);
                    return k == null ? new KodSonucu(false, "Telefon eşleşmemiş.") : new KodSonucu(true, k.Ad);
                case "onay":
                    k = servis.TelefonKullanicisi(deger);
                    if (k == null) return new KodSonucu(false, "Bu telefonun eşleşmesi kaldırılmış. Şifreyle yeniden eşleştirin.");
                    Onayla(k);
                    return new KodSonucu(true, k.Ad);
                case "unut":
                    servis.TelefonUnut(deger);
                    return new KodSonucu(true, "");
                case "esles":
                    try { k = servis.GirisYap(deger, p.Length > 2 ? p[2] : ""); }
                    catch (EczaneException e)
                    {
                        if (++hataliDeneme < 5) return new KodSonucu(false, e.Message);
                        KodYenile();
                        return new KodSonucu(false, "Çok fazla hatalı deneme. Bilgisayardaki yeni QR kodu okutun.");
                    }
                    KodSonucu s = new KodSonucu(true, k.Ad);
                    s.Veri = servis.TelefonEslestir(k);
                    Onayla(k);
                    return s;
                default:
                    return new KodSonucu(false, "Bilinmeyen istek.");
            }
        }

        /// <summary>Kodu kapatır, onay işaretini gösterir ve kısa süre sonra programı açar.</summary>
        private void Onayla(Kullanici k)
        {
            Giren = k;
            sayac.Stop();
            sunucu.JetonYenile();                                      // kod tek kullanımlık
            Bitmap b = new Bitmap(250, 250);
            using (Graphics g = Graphics.FromImage(b))
            using (Pen kalem = new Pen(Arayuz.Ana, 20f))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.Clear(Color.White);
                kalem.StartCap = kalem.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                kalem.LineJoin = System.Drawing.Drawing2D.LineJoin.Round;
                g.DrawLines(kalem, new Point[] { new Point(68, 130), new Point(108, 170), new Point(184, 88) });
            }
            Image eski = qr.Image;
            qr.Image = b;
            if (eski != null) eski.Dispose();
            sure.Width = 250;
            qrDurum.Text = "Hoş geldiniz, " + k.Ad + "\nGiriş telefondan onaylandı.";
            foreach (Control c in Controls) if (c is Button || c is TextBox) c.Enabled = false;
            Timer t = new Timer();
            t.Interval = 1300;
            t.Tick += delegate { t.Dispose(); DialogResult = DialogResult.OK; };
            t.Start();
        }

        private static Label Etiket(string yazi, Font f, Color renk, int x, int y)
        {
            Label l = new Label();
            l.Text = yazi;
            l.Font = f;
            l.ForeColor = renk;
            l.AutoSize = true;
            l.Location = new Point(x, y);
            return l;
        }
    }
}
