using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace EczaneStokSatis
{
    /// <summary>Sol menü, üst başlık, sayfa alanı ve durum çubuğu. Menü, kullanıcının rolüne göre oluşur.</summary>
    internal class FrmAna : Form
    {
        private readonly EczaneServisi servis;
        private readonly Kullanici kullanici;
        private readonly Panel alan = new Panel();
        private readonly Label baslik = new Label();
        private readonly FlowLayoutPanel menu = new FlowLayoutPanel();
        private readonly List<string> sira = new List<string>();
        private readonly Dictionary<string, Func<Form>> sayfalar = new Dictionary<string, Func<Form>>();
        private readonly Dictionary<string, MenuDugmesi> dugmeler = new Dictionary<string, MenuDugmesi>();
        private readonly string veriKlasoru;
        private readonly ToolStripStatusLabel telefonDurum = new ToolStripStatusLabel();
        private Form aktifSayfa;
        private TelefonSunucusu telefon;
        private FrmTelefon telefonPenceresi;

        /// <summary>Kullanıcı "Oturumu kapat" dediyse true; program giriş ekranına döner.</summary>
        public bool OturumKapatildi { get; private set; }

        public FrmAna(EczaneServisi s, Kullanici k, string logDosyasi)
        {
            servis = s;
            kullanici = k;
            veriKlasoru = Path.GetDirectoryName(logDosyasi);
            Text = "Eczane Stok ve Satış Sistemi";
            ClientSize = new Size(1320, 800);
            MinimumSize = new Size(1150, 700);
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;
            Font = Arayuz.YaziTipi;
            BackColor = Color.White;
            KeyPreview = true;

            alan.Dock = DockStyle.Fill;
            Controls.Add(alan);
            Controls.Add(UstBar());
            Controls.Add(DurumCubugu(s));
            Controls.Add(SolMenu());

            Ekle("ana", Ikon.AnaSayfa, "Ana sayfa", delegate { return new FrmAnaSayfa(s, k, Git); });
            Ekle("satis", Ikon.Satis, "Satış", delegate { return new FrmSatis(s, k, logDosyasi, TelefonAc); });
            Ekle("gecmis", Ikon.Gecmis, "Satış geçmişi", delegate { return new FrmSatisGecmisi(s, k); });
            Ekle("ilac", Ikon.Ilac, "İlaçlar", delegate { return new FrmIlac(s, k, TelefonAc); });
            Ekle("recete", Ikon.Recete, "Reçeteler", delegate { return new FrmRecete(s, k); });
            Ekle("hasta", Ikon.Hasta, "Hastalar", delegate { return new FrmHasta(s, k); });
            if (k.KayitDegistirebilir)
            {
                Ekle("siparis", Ikon.Siparis, "Siparişler", delegate { return new FrmSiparis(s, k); });
                Ekle("tedarikci", Ikon.Tedarikci, "Tedarikçiler", delegate { return new FrmTedarikci(s, k); });
            }
            Ekle("rapor", Ikon.Rapor, "Raporlar", delegate { return new FrmRapor(s, k); });
            if (k.YoneticiMi) Ekle("kullanici", Ikon.Kullanici, "Kullanıcılar", delegate { return new FrmKullanici(s, k); });

            Git("ana");
            FormClosed += delegate
            {
                if (telefon != null) telefon.Dispose();
                if (telefonPenceresi != null) telefonPenceresi.Dispose();
            };
        }

        /// <summary>Telefon okuyucuyu başlatır (ilk seferde) ve bağlantı penceresini gösterir.</summary>
        public void TelefonAc()
        {
            if (telefon == null)
            {
                Cursor = Cursors.WaitCursor;
                try { telefon = new TelefonSunucusu(Path.Combine(veriKlasoru, "telefon_sertifika.pfx"), this, KodGeldi); }
                finally { Cursor = Cursors.Default; }
                telefonPenceresi = new FrmTelefon(telefon);
                telefonDurum.Text = "Telefon okuyucu açık   ";
            }
            if (!telefonPenceresi.Visible) telefonPenceresi.Show(this);
            telefonPenceresi.Activate();
        }

        /// <summary>Telefondan gelen kodu açık sayfaya iletir. Mesaj kutusu açmaz; sonuç telefona döner.</summary>
        private KodSonucu KodGeldi(string ham)
        {
            KodSonucu sonuc;
            IKodAlici alici = aktifSayfa as IKodAlici;
            try
            {
                Karekod k = Karekod.Coz(ham);
                if (alici == null) throw new EczaneException("Bilgisayarda Satış veya İlaçlar sayfasını açın.");
                sonuc = new KodSonucu(true, alici.KodOkundu(k));
            }
            catch (EczaneException e) { sonuc = new KodSonucu(false, e.Message); }
            catch (Exception e) { sonuc = new KodSonucu(false, "Beklenmeyen hata: " + e.Message); }
            if (alici != null) alici.KodSonucunuGoster(sonuc.Mesaj, sonuc.Tamam);
            if (telefonPenceresi != null) telefonPenceresi.Ekle((sonuc.Tamam ? "✓ " : "✗ ") + sonuc.Mesaj);
            telefonDurum.Text = "Telefon: " + (sonuc.Tamam ? "✓ " : "✗ ") + DateTime.Now.ToString("HH:mm:ss") + "   ";
            return sonuc;
        }

        private Control SolMenu()
        {
            Panel sol = new Panel();
            sol.Dock = DockStyle.Left;
            sol.Width = 224;
            sol.BackColor = Arayuz.AnaKoyu;

            Panel marka = new Panel();
            marka.Dock = DockStyle.Top;
            marka.Height = 76;
            marka.Paint += delegate(object o, PaintEventArgs e)
            {
                using (Font f = new Font(Arayuz.IkonFontu, 20f))
                    TextRenderer.DrawText(e.Graphics, Ikon.Ilac, f, new Point(16, 22), Color.FromArgb(128, 203, 196));
                using (Font f = new Font("Segoe UI Semibold", 14f))
                    TextRenderer.DrawText(e.Graphics, "Eczane", f, new Point(56, 14), Color.White);
                TextRenderer.DrawText(e.Graphics, "Stok ve Satış Sistemi", Arayuz.YaziTipi, new Point(57, 41), Color.FromArgb(178, 223, 219));
            };

            menu.Dock = DockStyle.Fill;
            menu.FlowDirection = FlowDirection.TopDown;
            menu.WrapContents = false;
            menu.AutoScroll = true;
            menu.Padding = new Padding(0, 8, 0, 0);

            Panel alt = new Panel();
            alt.Dock = DockStyle.Bottom;
            alt.Height = 190;
            Label kisi = new Label();
            kisi.Dock = DockStyle.Top;
            kisi.Height = 56;
            kisi.Padding = new Padding(18, 8, 0, 0);
            kisi.ForeColor = Color.White;
            kisi.Font = new Font("Segoe UI Semibold", 10f);
            kisi.Text = kullanici.Ad + "\n" + kullanici.RolAdi;
            kisi.Paint += delegate(object o, PaintEventArgs e)
            {
                using (Pen p = new Pen(Color.FromArgb(0, 105, 92))) e.Graphics.DrawLine(p, 14, 0, kisi.Width - 14, 0);
            };
            FlowLayoutPanel altMenu = new FlowLayoutPanel();
            altMenu.Dock = DockStyle.Fill;
            altMenu.FlowDirection = FlowDirection.TopDown;
            altMenu.WrapContents = false;
            altMenu.Controls.Add(KucukDugme(Ikon.Telefon, "Telefon okuyucu", TelefonAc));
            if (kullanici.YoneticiMi) altMenu.Controls.Add(KucukDugme(Ikon.Yedek, "Yedek al", YedekAl));
            altMenu.Controls.Add(KucukDugme(Ikon.Sifre, "Şifremi değiştir", delegate
            {
                using (FrmSifre f = new FrmSifre(servis, kullanici)) f.ShowDialog(this);
            }));
            altMenu.Controls.Add(KucukDugme(Ikon.Cikis, "Oturumu kapat", delegate
            {
                if (!Arayuz.Sor("Oturum kapatılsın mı?")) return;
                OturumKapatildi = true;
                Close();
            }));
            alt.Controls.Add(altMenu);
            alt.Controls.Add(kisi);
            if (!kullanici.YoneticiMi) alt.Height = 156;

            sol.Controls.Add(menu);
            sol.Controls.Add(marka);
            sol.Controls.Add(alt);
            return sol;
        }

        private MenuDugmesi KucukDugme(string ikon, string yazi, Action tikla)
        {
            MenuDugmesi d = new MenuDugmesi(ikon, yazi, true);
            d.Width = 224;
            d.Height = 30;
            d.Font = new Font("Segoe UI", 9f);
            d.Click += delegate { Arayuz.Dene(tikla); };
            return d;
        }

        private Control UstBar()
        {
            Panel ust = new Panel();
            ust.Dock = DockStyle.Top;
            ust.Height = 58;
            ust.BackColor = Color.White;
            baslik.Dock = DockStyle.Fill;
            baslik.Font = new Font("Segoe UI Semibold", 15f);
            baslik.ForeColor = Arayuz.Metin;
            baslik.TextAlign = ContentAlignment.MiddleLeft;
            baslik.Padding = new Padding(18, 0, 0, 0);
            Label tarih = new Label();
            tarih.Dock = DockStyle.Right;
            tarih.Width = 320;
            tarih.TextAlign = ContentAlignment.MiddleRight;
            tarih.Padding = new Padding(0, 0, 20, 0);
            tarih.ForeColor = Arayuz.Soluk;
            tarih.Text = DateTime.Today.ToString("d MMMM yyyy, dddd", Arayuz.Tr);
            ust.Controls.Add(baslik);
            ust.Controls.Add(tarih);
            ust.Controls.Add(Arayuz.Cizgi(DockStyle.Bottom));
            return ust;
        }

        private Control DurumCubugu(EczaneServisi s)
        {
            StatusStrip d = new StatusStrip();
            d.SizingGrip = false;
            d.BackColor = Arayuz.Zemin;
            d.Items.Add(new ToolStripStatusLabel("Kullanıcı: " + kullanici.Ad + " (" + kullanici.RolAdi + ")"));
            d.Items.Add(new ToolStripStatusLabel("   Veritabanı: " + Path.GetFileName(s.VeritabaniDosyasi)));
            ToolStripStatusLabel bos = new ToolStripStatusLabel();
            bos.Spring = true;
            d.Items.Add(bos);
            d.Items.Add(telefonDurum);
            d.Items.Add(new ToolStripStatusLabel("F1–F9: menü kısayolları   "));
            ToolStripStatusLabel saat = new ToolStripStatusLabel(DateTime.Now.ToString("HH:mm"));
            d.Items.Add(saat);
            Timer t = new Timer();
            t.Interval = 15000;
            t.Tick += delegate { saat.Text = DateTime.Now.ToString("HH:mm"); };
            t.Start();
            FormClosed += delegate { t.Dispose(); };
            return d;
        }

        private void Ekle(string anahtar, string ikon, string yazi, Func<Form> uret)
        {
            MenuDugmesi d = new MenuDugmesi(ikon, yazi, true);
            d.Width = 224;
            d.Click += delegate { Git(anahtar); };
            menu.Controls.Add(d);
            sira.Add(anahtar);
            sayfalar[anahtar] = uret;
            dugmeler[anahtar] = d;
        }

        /// <summary>Menüdeki sayfayı açar. Ana sayfadaki kartlar da bunu kullanır.</summary>
        public void Git(string anahtar)
        {
            if (!sayfalar.ContainsKey(anahtar)) return;
            Arayuz.Dene(delegate
            {
                Form f = sayfalar[anahtar]();
                foreach (KeyValuePair<string, MenuDugmesi> d in dugmeler) d.Value.Secili = d.Key == anahtar;
                foreach (Control c in alan.Controls) c.Dispose();
                alan.Controls.Clear();
                baslik.Text = f.Text;
                aktifSayfa = f;
                alan.Controls.Add(f);
                f.Show();
            });
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            int i = keyData - Keys.F1;
            if (i >= 0 && i < 9 && i < sira.Count) { Git(sira[i]); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void YedekAl()
        {
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Filter = "Veritabanı yedeği (*.db)|*.db";
                d.FileName = "eczane_yedek_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".db";
                if (d.ShowDialog() != DialogResult.OK) return;
                servis.Yedekle(d.FileName);
                Arayuz.Bilgi("Yedek alındı: " + Path.GetFileName(d.FileName));
            }
        }
    }
}
