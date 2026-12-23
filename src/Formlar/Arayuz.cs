using System;
using System.Data;
using System.Drawing;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace EczaneStokSatis
{
    /// <summary>Formlarda tekrar eden renkler, kontrol oluşturma ve mesaj kodları.</summary>
    internal static class Arayuz
    {
        public static readonly Color Ana = Color.FromArgb(198, 40, 40);
        public static readonly Color AnaKoyu = Color.FromArgb(160, 24, 32);
        public static readonly Color AnaHover = Color.FromArgb(220, 56, 56);
        public static readonly Color AnaAcik = Color.FromArgb(253, 236, 236);
        public static readonly Color Zemin = Color.FromArgb(247, 245, 245);
        /// <summary>Tablo seçimi nötr gri: kırmızı/sarı uyarı satırlarıyla karışmasın.</summary>
        public static readonly Color Secim = Color.FromArgb(228, 230, 234);
        public static readonly Color Kenar = Color.FromArgb(222, 226, 230);
        public static readonly Color Metin = Color.FromArgb(33, 37, 41);
        public static readonly Color Soluk = Color.FromArgb(108, 117, 125);
        public static readonly Color Tehlike = Color.FromArgb(192, 57, 43);
        public static readonly Color Uyari = Color.FromArgb(214, 137, 16);
        public static readonly Color Kirmizi = Color.FromArgb(255, 214, 214);
        public static readonly Color Sari = Color.FromArgb(255, 243, 196);

        public static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");
        public static readonly Font YaziTipi = new Font("Segoe UI", 9.5f);

        /// <summary>Windows 11'de Segoe Fluent Icons, Windows 10'da Segoe MDL2 Assets.</summary>
        public static readonly string IkonFontu = IkonFontuBul();

        private static string IkonFontuBul()
        {
            using (InstalledFontCollection f = new InstalledFontCollection())
                foreach (FontFamily a in f.Families)
                    if (a.Name == "Segoe Fluent Icons") return a.Name;
            return "Segoe MDL2 Assets";
        }

        public static DataGridView Tablo()
        {
            DataGridView g = new DataGridView();
            g.Dock = DockStyle.Fill;
            g.ReadOnly = true;
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.AllowUserToResizeRows = false;
            g.RowHeadersVisible = false;
            g.MultiSelect = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.BackgroundColor = Color.White;
            g.BorderStyle = BorderStyle.None;
            g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            g.GridColor = Color.FromArgb(236, 239, 241);
            g.EnableHeadersVisualStyles = false;
            g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            g.ColumnHeadersHeight = 36;
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(241, 244, 246);
            g.ColumnHeadersDefaultCellStyle.ForeColor = Soluk;
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 9f);
            g.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(241, 244, 246);
            g.RowTemplate.Height = 30;
            g.DefaultCellStyle.ForeColor = Metin;
            g.DefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
            g.DefaultCellStyle.SelectionBackColor = Secim;
            g.DefaultCellStyle.SelectionForeColor = Metin;
            g.DefaultCellStyle.FormatProvider = Tr;
            g.DataBindingComplete += delegate { SayilariBicimle(g); };
            return g;
        }

        /// <summary>TL (decimal) sütunlarını "1.234,50 TL" biçiminde, sayıları sağa yaslı gösterir.</summary>
        private static void SayilariBicimle(DataGridView g)
        {
            DataTable kaynak = g.DataSource as DataTable;
            foreach (DataGridViewColumn c in g.Columns)
            {
                if (c.ValueType == typeof(DateTime))
                {
                    object b = kaynak != null && kaynak.Columns.Contains(c.DataPropertyName)
                        ? kaynak.Columns[c.DataPropertyName].ExtendedProperties["bicim"] : null;
                    c.DefaultCellStyle.Format = b as string ?? "dd.MM.yyyy";
                }
                else if (c.ValueType == typeof(decimal))
                {
                    c.DefaultCellStyle.Format = "#,##0.00' TL'";
                    c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    c.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
                else if (c.ValueType == typeof(int) || c.ValueType == typeof(long) || SayiSutunuMu(g, c))
                {
                    c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    c.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
            }
        }

        /// <summary>SQLite'tan gelen sütunlar object tiplidir; ilk satıra bakarak sayı olup olmadığına karar verilir.</summary>
        private static bool SayiSutunuMu(DataGridView g, DataGridViewColumn c)
        {
            if (g.Rows.Count == 0 || c.Index < 0) return false;
            object v = g.Rows[0].Cells[c.Index].Value;
            return v is long || v is int;
        }

        private static Button TemelDugme(string yazi, EventHandler tikla)
        {
            Button b = new Button();
            b.Text = yazi;
            b.AutoSize = true;
            b.AutoSizeMode = AutoSizeMode.GrowOnly;
            b.MinimumSize = new Size(96, 34);
            b.Padding = new Padding(10, 0, 10, 0);
            b.Margin = new Padding(3, 3, 6, 3);
            b.FlatStyle = FlatStyle.Flat;
            b.Cursor = Cursors.Hand;
            b.Font = new Font("Segoe UI Semibold", 9.5f);
            b.Click += delegate(object o, EventArgs e) { Dene(delegate { tikla(o, e); }); };
            return b;
        }

        /// <summary>Asıl işlem düğmesi (dolu, ana renk).</summary>
        public static Button Dugme(string yazi, EventHandler tikla)
        {
            Button b = TemelDugme(yazi, tikla);
            b.BackColor = Ana;
            b.ForeColor = Color.White;
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = AnaHover;
            b.FlatAppearance.MouseDownBackColor = AnaKoyu;
            return b;
        }

        /// <summary>İkincil düğme (beyaz, çerçeveli).</summary>
        public static Button IkinciDugme(string yazi, EventHandler tikla)
        {
            Button b = TemelDugme(yazi, tikla);
            b.BackColor = Color.White;
            b.ForeColor = AnaKoyu;
            b.FlatAppearance.BorderColor = Kenar;
            b.FlatAppearance.MouseOverBackColor = AnaAcik;
            b.FlatAppearance.MouseDownBackColor = AnaAcik;
            return b;
        }

        /// <summary>Silme, iade gibi geri alınması zor işlemler.</summary>
        public static Button TehlikeDugme(string yazi, EventHandler tikla)
        {
            Button b = TemelDugme(yazi, tikla);
            b.BackColor = Color.White;
            b.ForeColor = Tehlike;
            b.FlatAppearance.BorderColor = Color.FromArgb(240, 190, 185);
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(253, 236, 234);
            b.FlatAppearance.MouseDownBackColor = Color.FromArgb(250, 219, 216);
            return b;
        }

        /// <summary>Etiket + kontrol satırlarından oluşan kayıt alanı.</summary>
        public static TableLayoutPanel Alanlar(params object[] ciftler)
        {
            TableLayoutPanel p = new TableLayoutPanel();
            p.Dock = DockStyle.Fill;
            p.ColumnCount = 2;
            p.Padding = new Padding(14, 10, 14, 10);
            p.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 0; i < ciftler.Length; i += 2)
            {
                Label l = new Label();
                l.Text = (string)ciftler[i];
                l.Dock = DockStyle.Fill;
                l.ForeColor = Soluk;
                l.TextAlign = ContentAlignment.MiddleLeft;
                Control c = (Control)ciftler[i + 1];
                c.Dock = DockStyle.Fill;
                c.Margin = new Padding(3, 4, 3, 4);
                p.RowStyles.Add(new RowStyle(SizeType.Absolute, c is FlowLayoutPanel ? 84 : 36));
                p.Controls.Add(l, 0, i / 2);
                p.Controls.Add(c, 1, i / 2);
            }
            p.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            p.RowCount = ciftler.Length / 2 + 1;
            return p;
        }

        public static FlowLayoutPanel Serit(params Control[] kontroller)
        {
            FlowLayoutPanel f = new FlowLayoutPanel();
            f.Dock = DockStyle.Top;
            f.Height = 50;
            f.Padding = new Padding(8, 7, 8, 0);
            f.BackColor = Color.White;
            foreach (Control c in kontroller)
            {
                if (c is Label) { c.AutoSize = true; c.Margin = new Padding(3, 10, 3, 3); }
                else if (c is RadioButton || c is CheckBox) { c.AutoSize = true; c.Margin = new Padding(6, 9, 3, 3); }
                else if (!(c is Button)) c.Margin = new Padding(3, 6, 8, 3);
                f.Controls.Add(c);
            }
            return f;
        }

        /// <summary>Bölüm başlığı (kalın, üstte).</summary>
        public static Label Baslik(string s)
        {
            Label l = new Label();
            l.Text = s;
            l.Dock = DockStyle.Top;
            l.Height = 36;
            l.Padding = new Padding(12, 0, 0, 0);
            l.TextAlign = ContentAlignment.MiddleLeft;
            l.Font = new Font("Segoe UI Semibold", 10.5f);
            l.ForeColor = Metin;
            return l;
        }

        /// <summary>Yatay ince ayırıcı çizgi.</summary>
        public static Control Cizgi(DockStyle yer)
        {
            Panel p = new Panel();
            p.Dock = yer;
            p.BackColor = Kenar;
            if (yer == DockStyle.Left || yer == DockStyle.Right) p.Width = 1; else p.Height = 1;
            return p;
        }

        public static Label Yazi(string s) { Label l = new Label(); l.Text = s; l.ForeColor = Metin; return l; }

        public static ComboBox Liste()
        {
            ComboBox c = new ComboBox();
            c.DropDownStyle = ComboBoxStyle.DropDownList;
            return c;
        }

        public static NumericUpDown Sayi(int enAz, int enCok, int deger)
        {
            NumericUpDown n = new NumericUpDown();
            n.Minimum = enAz;
            n.Maximum = enCok;
            n.Value = deger;
            n.Width = 70;
            return n;
        }

        public static DateTimePicker Tarih(DateTime deger)
        {
            DateTimePicker d = new DateTimePicker();
            d.Format = DateTimePickerFormat.Short;
            d.Width = 110;
            d.Value = deger;
            return d;
        }

        /// <summary>Kuruşu "1.234,50 TL" metnine çevirir. Kâr gibi eksi olabilen değerlerde de çalışır.</summary>
        public static string Tl(long kurus) { return (kurus / 100m).ToString("#,##0.00", Tr) + " TL"; }

        /// <summary>Veritabanındaki kuruş sütununu TL (decimal) sütununa çevirir; tablo bunu "x TL" diye gösterir ve sayı gibi sıralar.</summary>
        public static DataTable TlYap(DataTable t, string sutun, string yeniAd)
        {
            int sira = t.Columns[sutun].Ordinal;
            t.Columns.Add(yeniAd, typeof(decimal));
            foreach (DataRow r in t.Rows)
                r[yeniAd] = r[sutun] == DBNull.Value ? 0m : Convert.ToInt64(r[sutun]) / 100m;
            t.Columns.Remove(sutun);
            t.Columns[yeniAd].SetOrdinal(Math.Min(sira, t.Columns.Count - 1));
            return t;
        }

        /// <summary>
        /// Veritabanındaki 'yyyy-MM-dd [HH:mm[:ss]]' metin sütununu DateTime sütununa çevirir.
        /// Tablo verilen biçimde gösterir ve tarihe göre doğru sıralar. Boş değerler boş kalır.
        /// </summary>
        public static DataTable TarihYap(DataTable t, string sutun, string bicim)
        {
            if (!t.Columns.Contains(sutun)) return t;
            string[] bicimler = { "yyyy-MM-dd", "yyyy-MM-dd HH:mm", "yyyy-MM-dd HH:mm:ss" };
            int sira = t.Columns[sutun].Ordinal;
            DataColumn yeni = t.Columns.Add(sutun + "_", typeof(DateTime));
            foreach (DataRow r in t.Rows)
            {
                string s = r[sutun] as string;
                if (!string.IsNullOrEmpty(s)) r[yeni] = DateTime.ParseExact(s, bicimler, CultureInfo.InvariantCulture, DateTimeStyles.None);
            }
            t.Columns.Remove(sutun);
            yeni.ColumnName = sutun;
            yeni.SetOrdinal(sira);
            yeni.ExtendedProperties["bicim"] = bicim;
            return t;
        }

        public static void Basliklar(DataGridView g, params string[] ciftler)
        {
            for (int i = 0; i < ciftler.Length; i += 2)
                if (g.Columns.Contains(ciftler[i])) g.Columns[ciftler[i]].HeaderText = ciftler[i + 1];
        }

        /// <summary>Sütun genişlik ağırlıkları: "Ad", 200, "Stok", 60 ... (varsayılan 100).</summary>
        public static void Agirlik(DataGridView g, params object[] ciftler)
        {
            for (int i = 0; i < ciftler.Length; i += 2)
                if (g.Columns.Contains((string)ciftler[i])) g.Columns[(string)ciftler[i]].FillWeight = Convert.ToSingle(ciftler[i + 1]);
        }

        public static void Gizle(DataGridView g, params string[] sutunlar)
        {
            foreach (string s in sutunlar) if (g.Columns.Contains(s)) g.Columns[s].Visible = false;
        }

        public static DataRow Secili(DataGridView g)
        {
            if (g.CurrentRow == null) throw new EczaneException("Önce listeden bir satır seçin.");
            return ((DataRowView)g.CurrentRow.DataBoundItem).Row;
        }

        public static decimal TlOku(string s)
        {
            decimal d;
            if (!decimal.TryParse((s ?? "").Replace("TL", "").Trim(), NumberStyles.Number, Tr, out d) || d < 0)
                throw new EczaneException("Fiyatı 12,50 biçiminde yazın.");
            return d;
        }

        /// <summary>İlaç listelerinde süresi geçmiş satırı kırmızı, kritik stoktakini sarı boyar.</summary>
        public static void IlaclariRenklendir(DataGridView tablo)
        {
            foreach (DataGridViewRow g in tablo.Rows)
            {
                DataRow r = ((DataRowView)g.DataBoundItem).Row;
                if ((DateTime)r["SonKullanma"] < DateTime.Today) g.DefaultCellStyle.BackColor = Kirmizi;
                else if (EczaneServisi.Sayi(r["StokMiktari"]) <= EczaneServisi.Sayi(r["KritikStok"])) g.DefaultCellStyle.BackColor = Sari;
            }
        }

        /// <summary>Tablonun görünen sütunlarını Excel'in açabileceği CSV dosyasına yazar (UTF-8, noktalı virgül).</summary>
        public static void CsvAktar(DataGridView g, string onerilenAd)
        {
            if (g.Rows.Count == 0) throw new EczaneException("Aktarılacak satır yok.");
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Filter = "Excel için CSV (*.csv)|*.csv";
                d.FileName = onerilenAd + "_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".csv";
                if (d.ShowDialog() != DialogResult.OK) return;
                StringBuilder sb = new StringBuilder();
                bool ilk = true;
                foreach (DataGridViewColumn c in g.Columns)
                    if (c.Visible) { sb.Append(ilk ? "" : ";").Append(Csv(c.HeaderText)); ilk = false; }
                sb.AppendLine();
                foreach (DataGridViewRow r in g.Rows)
                {
                    ilk = true;
                    foreach (DataGridViewColumn c in g.Columns)
                    {
                        if (!c.Visible) continue;
                        object v = r.Cells[c.Index].FormattedValue;
                        sb.Append(ilk ? "" : ";").Append(Csv(v == null ? "" : v.ToString()));
                        ilk = false;
                    }
                    sb.AppendLine();
                }
                File.WriteAllText(d.FileName, sb.ToString(), new UTF8Encoding(true));
                Bilgi(g.Rows.Count + " satır aktarıldı:\n" + d.FileName);
            }
        }

        private static string Csv(string s)
        {
            if (s.IndexOfAny(new char[] { ';', '"', '\n', '\r' }) < 0) return s;
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        }

        /// <summary>İş kuralı hatalarını uyarı, beklenmeyen hataları hata penceresiyle gösterir.</summary>
        public static bool Dene(Action a)
        {
            try { a(); return true; }
            catch (EczaneException e) { MessageBox.Show(e.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            catch (Exception e) { MessageBox.Show("Beklenmeyen hata: " + e.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            return false;
        }

        public static void Bilgi(string s) { MessageBox.Show(s, "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information); }

        public static bool Sor(string s)
        {
            return MessageBox.Show(s, "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }
    }

    /// <summary>Menüde ve kartlarda kullanılan simge karakterleri (Segoe MDL2 / Fluent Icons).</summary>
    internal static class Ikon
    {
        public const string AnaSayfa = "", Satis = "", Gecmis = "", Ilac = "", Recete = "",
            Hasta = "", Tedarikci = "", Siparis = "", Rapor = "", Kullanici = "",
            Yedek = "", Sifre = "", Telefon = "\uE8EA", Cikis = "", Takvim = "", Uyari = "", Para = "";
    }

    /// <summary>Ana pencerenin içinde açılan sayfaların tabanı.</summary>
    internal class SayfaFormu : Form
    {
        protected readonly EczaneServisi Servis;
        protected readonly Kullanici Kullanici;

        protected SayfaFormu(EczaneServisi servis, Kullanici kullanici, string baslik)
        {
            Servis = servis;
            Kullanici = kullanici;
            Text = baslik;
            TopLevel = false;
            FormBorderStyle = FormBorderStyle.None;
            Dock = DockStyle.Fill;
            BackColor = Color.White;
            Font = Arayuz.YaziTipi;
        }

        /// <summary>Sağda kayıt alanı. Başlık verilirse üstte gösterilir.</summary>
        protected Panel SagPanel(Control icerik, int genislik, string baslik = null)
        {
            Panel p = new Panel();
            p.Dock = DockStyle.Right;
            p.Width = genislik;
            p.BackColor = Color.FromArgb(249, 250, 251);
            p.Controls.Add(icerik);
            if (baslik != null) p.Controls.Add(Arayuz.Baslik(baslik));
            p.Controls.Add(Arayuz.Cizgi(DockStyle.Left));
            Controls.Add(p);
            return p;
        }
    }
}
