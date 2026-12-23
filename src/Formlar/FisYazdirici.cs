using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Printing;
using System.Windows.Forms;

namespace EczaneStokSatis
{
    /// <summary>80 mm rulo kâğıda bilgi fişi. Önce önizleme açılır, oradan yazdırılır.</summary>
    internal static class FisYazdirici
    {
        private const int Genislik = 315;          // 80 mm, 1/100 inç
        private const string EczaneAdi = "ÖRNEK ECZANESİ";
        private const string Adres = "Örnek Mah. Deneme Cad. No: 1";

        public static void Goster(EczaneServisi servis, int satisId)
        {
            DataRow b = servis.FisBasligi(satisId);
            DataTable kalemler = servis.SatisKalemleriGetir(satisId);
            long sgk = 0;
            foreach (DataRow k in kalemler.Rows) sgk += Convert.ToInt64(k["SgkKurus"]);

            using (PrintDocument d = new PrintDocument())
            {
                if (!d.PrinterSettings.IsValid && PrinterSettings.InstalledPrinters.Count == 0)
                    throw new EczaneException("Yüklü yazıcı bulunamadı. Fiş önizlemesi için Windows'ta bir yazıcı (ör. Microsoft Print to PDF) olmalıdır.");
                d.DocumentName = "Fiş " + satisId;
                int boy = 230 + kalemler.Rows.Count * 34 + (sgk > 0 ? 18 : 0) + ((string)b["ReceteNo"] != "" ? 36 : 0) +
                          ((string)b["Durum"] == "Iade" ? 30 : 0);
                d.DefaultPageSettings.PaperSize = new PaperSize("Fiş 80 mm", Genislik, boy);
                d.DefaultPageSettings.Margins = new Margins(12, 12, 12, 12);
                d.PrintPage += delegate(object o, PrintPageEventArgs e) { Ciz(e.Graphics, e.MarginBounds, b, kalemler, sgk); };
                using (PrintPreviewDialog p = new PrintPreviewDialog())
                {
                    p.Document = d;
                    p.Text = "Fiş önizleme - satış no " + satisId;
                    p.ClientSize = new Size(480, 720);
                    p.StartPosition = FormStartPosition.CenterScreen;
                    p.PrintPreviewControl.Zoom = 1.25;
                    p.ShowIcon = false;
                    p.ShowDialog();
                }
            }
        }

        private static void Ciz(Graphics g, Rectangle alan, DataRow b, DataTable kalemler, long sgk)
        {
            using (Font baslik = new Font("Segoe UI", 11f, FontStyle.Bold))
            using (Font kucuk = new Font("Segoe UI", 7.5f))
            using (Font normal = new Font("Consolas", 8f))
            using (Font kalin = new Font("Consolas", 9.5f, FontStyle.Bold))
            {
                float y = alan.Top;
                StringFormat orta = new StringFormat { Alignment = StringAlignment.Center };
                StringFormat sag = new StringFormat { Alignment = StringAlignment.Far };

                Action<string, Font, StringFormat> satir = delegate(string s, Font f, StringFormat sf)
                {
                    g.DrawString(s, f, Brushes.Black, new RectangleF(alan.Left, y, alan.Width, f.GetHeight(g) + 2), sf);
                    y += f.GetHeight(g) + 1;
                };
                Action<string, string, Font> ikiSutun = delegate(string sol, string sagYazi, Font f)
                {
                    RectangleF r = new RectangleF(alan.Left, y, alan.Width, f.GetHeight(g) + 2);
                    g.DrawString(sol, f, Brushes.Black, r);
                    g.DrawString(sagYazi, f, Brushes.Black, r, sag);
                    y += f.GetHeight(g) + 1;
                };
                Action cizgi = delegate
                {
                    y += 4;
                    using (Pen p = new Pen(Color.Black) { DashPattern = new float[] { 3, 2 } })
                        g.DrawLine(p, alan.Left, y, alan.Right, y);
                    y += 6;
                };

                satir(EczaneAdi, baslik, orta);
                satir(Adres, kucuk, orta);
                satir("Bilgi fişidir, mali değeri yoktur.", kucuk, orta);
                cizgi();

                DateTime tarih = DateTime.ParseExact((string)b["Tarih"], "yyyy-MM-dd HH:mm:ss", Arayuz.Tr);
                ikiSutun("Tarih: " + tarih.ToString("dd.MM.yyyy HH:mm"), "Fiş no: " + b["Id"], normal);
                ikiSutun("Kasiyer: " + b["KullaniciAdi"], "Ödeme: " + b["OdemeTuru"], normal);
                if ((string)b["ReceteNo"] != "")
                {
                    ikiSutun("Reçete: " + b["ReceteNo"], "", normal);
                    ikiSutun("Hasta: " + b["Hasta"], "", normal);
                }
                cizgi();

                foreach (DataRow k in kalemler.Rows)
                {
                    string ad = (string)k["Ad"];
                    if (ad.Length > 38) ad = ad.Substring(0, 37) + "…";
                    ikiSutun(ad, "", normal);
                    ikiSutun("   " + k["Adet"] + " x " + Para(k["BirimFiyatKurus"]), Para(k["TutarKurus"]), normal);
                }
                cizgi();
                ikiSutun("TOPLAM", Para(b["ToplamKurus"]) + " TL", kalin);
                if (sgk > 0) ikiSutun("SGK tarafından ödenen", Para(sgk) + " TL", normal);
                if ((string)b["Durum"] == "Iade")
                {
                    y += 6;
                    satir("*** BU SATIŞ İADE EDİLMİŞTİR ***", kalin, orta);
                }
                cizgi();
                satir("Geçmiş olsun.", kucuk, orta);
            }
        }

        private static string Para(object kurus) { return (Convert.ToInt64(kurus) / 100m).ToString("#,##0.00", Arayuz.Tr); }
    }
}
