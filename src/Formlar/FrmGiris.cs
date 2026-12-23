using System;
using System.Drawing;
using System.Windows.Forms;

namespace EczaneStokSatis
{
    internal class FrmGiris : Form
    {
        private readonly TextBox ad = new TextBox(), sifre = new TextBox();
        public Kullanici Giren { get; private set; }

        public FrmGiris(EczaneServisi servis)
        {
            Text = "Eczane Stok ve Satış - Giriş";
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
                    TextRenderer.DrawText(g, Ikon.Ilac, f, new Point(40, 70), Color.FromArgb(128, 203, 196));
                using (Font f = new Font("Segoe UI Semibold", 26f))
                    TextRenderer.DrawText(g, "Eczane", f, new Point(36, 160), Color.White);
                using (Font f = new Font("Segoe UI", 13f))
                    TextRenderer.DrawText(g, "Stok ve Satış Sistemi", f, new Point(40, 210), Color.FromArgb(205, 232, 228));
                string[] ozellikler = { "İlaç stoğu ve son kullanma takibi", "Reçeteli ve reçetesiz satış",
                                        "Sipariş, iade ve raporlar" };
                for (int i = 0; i < ozellikler.Length; i++)
                    TextRenderer.DrawText(g, "•  " + ozellikler[i], Arayuz.YaziTipi, new Point(40, 300 + i * 26), Color.FromArgb(178, 223, 219));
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

            Label ipucu = Etiket("Deneme hesapları: yonetici, eczaci, kalfa  (şifre: 1234)", new Font("Segoe UI", 8.75f), Arayuz.Soluk, 382, 390);

            Controls.AddRange(new Control[] { hosgeldin, aciklama, adYazi, ad, sifreYazi, sifre, giris, ipucu, sol });
            Shown += delegate { ad.Focus(); };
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
