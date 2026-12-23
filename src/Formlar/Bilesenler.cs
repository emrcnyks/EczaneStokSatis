using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace EczaneStokSatis
{
    /// <summary>Simgeli menü düğmesi. Koyu (ana menü) ve açık (rapor listesi) iki görünümü vardır.</summary>
    internal class MenuDugmesi : Control
    {
        private readonly string ikon;
        private readonly bool koyu;
        private readonly Font ikonFontu;
        private bool secili, uzerinde;

        public MenuDugmesi(string ikon, string yazi, bool koyu)
        {
            this.ikon = ikon;
            this.koyu = koyu;
            Text = yazi;
            Height = koyu ? 42 : 38;
            Margin = new Padding(0, 1, 0, 1);
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", koyu ? 10f : 9.5f);
            ikonFontu = new Font(Arayuz.IkonFontu, koyu ? 12f : 11f);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        public bool Secili
        {
            get { return secili; }
            set { secili = value; Invalidate(); }
        }

        protected override void OnMouseEnter(EventArgs e) { uzerinde = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { uzerinde = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Color zemin, yazi;
            if (koyu)
            {
                zemin = secili ? Color.FromArgb(0, 105, 92) : uzerinde ? Color.FromArgb(0, 92, 80) : Arayuz.AnaKoyu;
                yazi = secili ? Color.White : Color.FromArgb(205, 232, 228);
            }
            else
            {
                zemin = secili ? Arayuz.AnaAcik : uzerinde ? Color.FromArgb(236, 240, 242) : Parent.BackColor;
                yazi = secili ? Arayuz.AnaKoyu : Arayuz.Metin;
            }
            e.Graphics.Clear(zemin);
            if (secili)
                using (SolidBrush b = new SolidBrush(koyu ? Color.FromArgb(128, 203, 196) : Arayuz.Ana))
                    e.Graphics.FillRectangle(b, 0, 6, 4, Height - 12);
            TextRenderer.DrawText(e.Graphics, ikon, ikonFontu, new Rectangle(14, 0, 28, Height), yazi,
                TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(50, 0, Width - 54, Height), yazi,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        }
    }

    /// <summary>Ana sayfadaki özet kartı: başlık, büyük değer ve açıklama. Soldaki renkli şerit durumu gösterir.</summary>
    internal class OzetKarti : Control
    {
        private readonly string baslik;
        private string deger = "–", aciklama = "";
        private Color vurgu = Arayuz.Ana;
        private bool uzerinde;
        private static readonly Font BaslikFontu = new Font("Segoe UI", 9.5f);
        private static readonly Font DegerFontu = new Font("Segoe UI Semibold", 20f);
        private static readonly Font AciklamaFontu = new Font("Segoe UI", 8.75f);

        public OzetKarti(string baslik)
        {
            this.baslik = baslik;
            Dock = DockStyle.Fill;
            Margin = new Padding(6);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        public void Ayarla(string deger, string aciklama, Color vurgu)
        {
            this.deger = deger;
            this.aciklama = aciklama;
            this.vurgu = vurgu;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { uzerinde = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { uzerinde = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent.BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath p = Yuvarlak(r, 8))
            {
                g.FillPath(Brushes.White, p);
                using (Pen k = new Pen(uzerinde ? Arayuz.Ana : Arayuz.Kenar)) g.DrawPath(k, p);
            }
            using (SolidBrush b = new SolidBrush(vurgu)) g.FillRectangle(b, 0, 14, 4, Height - 28);
            g.SmoothingMode = SmoothingMode.None;
            TextRenderer.DrawText(g, baslik, BaslikFontu, new Point(16, 12), Arayuz.Soluk);
            TextRenderer.DrawText(g, deger, DegerFontu, new Point(13, 32), Arayuz.Metin);
            TextRenderer.DrawText(g, aciklama, AciklamaFontu, new Rectangle(16, Height - 28, Width - 24, 20), Arayuz.Soluk,
                TextFormatFlags.EndEllipsis | TextFormatFlags.Left);
        }

        internal static GraphicsPath Yuvarlak(Rectangle r, int yaricap)
        {
            int d = yaricap * 2;
            GraphicsPath p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    /// <summary>Beyaz zeminli, ince çerçeveli, başlıklı içerik kutusu.</summary>
    internal class Kutu : Panel
    {
        public Kutu(string baslik, Control icerik)
        {
            Dock = DockStyle.Fill;
            Margin = new Padding(6);
            Padding = new Padding(1, 1, 1, 8);
            BackColor = Color.White;
            icerik.Dock = DockStyle.Fill;
            Panel ic = new Panel();
            ic.Dock = DockStyle.Fill;
            ic.Padding = new Padding(10, 0, 10, 0);
            ic.Controls.Add(icerik);
            Controls.Add(ic);
            Controls.Add(Arayuz.Baslik(baslik));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen k = new Pen(Arayuz.Kenar)) e.Graphics.DrawRectangle(k, 0, 0, Width - 1, Height - 1);
        }
    }

    /// <summary>
    /// Tek serili çubuk grafik (ör. günlük ciro). İnce çubuklar, üstü 4 px yuvarlatılmış, soluk ızgara.
    /// Fare bir çubuğun üzerine gelince tarih ve değer ipucu çıkar.
    /// </summary>
    internal class CubukGrafik : Control
    {
        private List<string> etiketler = new List<string>();
        private List<decimal> degerler = new List<decimal>();
        private Func<decimal, string> bicim = delegate(decimal d) { return d.ToString("N0", Arayuz.Tr); };
        private int uzerinde = -1;
        private Rectangle cizim;
        private decimal eksenUst = 1;
        private static readonly Font Kucuk = new Font("Segoe UI", 8.25f);
        private static readonly Font Ipucu = new Font("Segoe UI Semibold", 9f);

        public CubukGrafik()
        {
            Dock = DockStyle.Fill;
            BackColor = Color.White;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        public void Veri(List<string> etiketler, List<decimal> degerler, Func<decimal, string> bicim)
        {
            this.etiketler = etiketler;
            this.degerler = degerler;
            this.bicim = bicim;
            uzerinde = -1;
            Invalidate();
        }

        /// <summary>Eksen üst sınırını 1-2-5 basamaklarına yuvarlar.</summary>
        private static decimal YuvarlakUst(decimal enBuyuk)
        {
            if (enBuyuk <= 0) return 1;
            double adim = Math.Pow(10, Math.Floor(Math.Log10((double)enBuyuk / 4)));
            foreach (double k in new double[] { 1, 2, 2.5, 5, 10 })
                if (adim * k * 4 >= (double)enBuyuk) return (decimal)(adim * k * 4);
            return enBuyuk;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            if (degerler.Count == 0) return;

            decimal ust = 0;
            foreach (decimal d in degerler) ust = Math.Max(ust, d);
            ust = YuvarlakUst(ust);
            eksenUst = ust;

            int solBosluk = 0;
            for (int i = 0; i <= 4; i++)
                solBosluk = Math.Max(solBosluk, TextRenderer.MeasureText(bicim(ust * i / 4), Kucuk).Width);
            cizim = new Rectangle(solBosluk + 10, 14, Width - solBosluk - 22, Height - 44);
            if (cizim.Width < 20 || cizim.Height < 20) return;

            using (Pen izgara = new Pen(Color.FromArgb(236, 239, 241)))
                for (int i = 0; i <= 4; i++)
                {
                    int y = cizim.Bottom - cizim.Height * i / 4;
                    if (i > 0) g.DrawLine(izgara, cizim.Left, y, cizim.Right, y);
                    TextRenderer.DrawText(g, bicim(ust * i / 4), Kucuk, new Rectangle(0, y - 8, solBosluk + 4, 16), Arayuz.Soluk,
                        TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
                }

            int n = degerler.Count;
            float yuva = cizim.Width / (float)n;
            float genislik = Math.Max(2f, Math.Min(yuva - 2f, Math.Min(yuva * 0.7f, 40f)));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            for (int i = 0; i < n; i++)
            {
                float h = (float)(degerler[i] / ust) * cizim.Height;
                if (h <= 0) continue;
                RectangleF r = new RectangleF(cizim.Left + yuva * i + (yuva - genislik) / 2, cizim.Bottom - h, genislik, h);
                using (SolidBrush b = new SolidBrush(i == uzerinde ? Arayuz.AnaKoyu : Arayuz.Ana))
                using (GraphicsPath p = UstuYuvarlak(r, Math.Min(4f, genislik / 2)))
                    g.FillPath(b, p);
            }
            g.SmoothingMode = SmoothingMode.None;
            using (Pen taban = new Pen(Arayuz.Kenar)) g.DrawLine(taban, cizim.Left, cizim.Bottom, cizim.Right, cizim.Bottom);

            // Etiketler sığdığı kadar seyreltilir.
            int atla = Math.Max(1, (int)Math.Ceiling(54 / yuva));
            for (int i = 0; i < n; i += atla)
                TextRenderer.DrawText(g, etiketler[i], Kucuk,
                    new Rectangle((int)(cizim.Left + yuva * i + yuva / 2) - 30, cizim.Bottom + 6, 60, 16), Arayuz.Soluk,
                    TextFormatFlags.HorizontalCenter);

            if (uzerinde >= 0 && uzerinde < n) IpucuCiz(g, yuva);
        }

        private void IpucuCiz(Graphics g, float yuva)
        {
            string satir1 = etiketler[uzerinde], satir2 = bicim(degerler[uzerinde]);
            Size a = TextRenderer.MeasureText(satir1, Kucuk), b = TextRenderer.MeasureText(satir2, Ipucu);
            int w = Math.Max(a.Width, b.Width) + 16, h = a.Height + b.Height + 12;
            int x = (int)(cizim.Left + yuva * uzerinde + yuva / 2) - w / 2;
            x = Math.Max(2, Math.Min(Width - w - 2, x));
            // İpucu, çubuğun hemen üstünde; sığmazsa çubuğun içinde çıkar.
            int cubukUstu = cizim.Bottom - (int)((float)(degerler[uzerinde] / eksenUst) * cizim.Height);
            int y = cubukUstu - h - 6;
            if (y < 2) y = cubukUstu + 6;
            Rectangle r = new Rectangle(x, y, w, h);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath p = OzetKarti.Yuvarlak(r, 4))
            {
                g.FillPath(Brushes.White, p);
                using (Pen k = new Pen(Arayuz.Kenar)) g.DrawPath(k, p);
            }
            g.SmoothingMode = SmoothingMode.None;
            TextRenderer.DrawText(g, satir1, Kucuk, new Point(x + 8, y + 5), Arayuz.Soluk);
            TextRenderer.DrawText(g, satir2, Ipucu, new Point(x + 8, y + 5 + a.Height), Arayuz.Metin);
        }

        private static GraphicsPath UstuYuvarlak(RectangleF r, float yaricap)
        {
            GraphicsPath p = new GraphicsPath();
            if (r.Height <= yaricap || yaricap < 1) { p.AddRectangle(r); return p; }
            float d = yaricap * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddLine(r.Right, r.Bottom, r.X, r.Bottom);
            p.CloseFigure();
            return p;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int yeni = -1;
            if (degerler.Count > 0 && cizim.Width > 0 && e.X >= cizim.Left && e.X < cizim.Right && e.Y >= cizim.Top - 4 && e.Y <= cizim.Bottom)
                yeni = (int)((e.X - cizim.Left) / (cizim.Width / (float)degerler.Count));
            if (yeni >= degerler.Count) yeni = -1;
            if (yeni != uzerinde) { uzerinde = yeni; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (uzerinde != -1) { uzerinde = -1; Invalidate(); }
        }
    }
}
