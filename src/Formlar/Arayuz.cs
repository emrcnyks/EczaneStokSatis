using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace EczaneStokSatis
{
    /// <summary>Formlarda tekrar eden kontrol oluşturma ve mesaj kodları.</summary>
    internal static class Arayuz
    {
        public static readonly Color Ana = Color.FromArgb(0, 105, 92);
        public static readonly Color Kirmizi = Color.FromArgb(255, 199, 199);
        public static readonly Color Sari = Color.FromArgb(255, 242, 178);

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
            g.ColumnHeadersHeight = 30;
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            return g;
        }

        public static Button Dugme(string yazi, EventHandler tikla)
        {
            Button b = new Button();
            b.Text = yazi;
            b.Size = new Size(120, 32);
            b.Margin = new Padding(3, 3, 6, 3);
            b.BackColor = Ana;
            b.ForeColor = Color.White;
            b.FlatStyle = FlatStyle.Flat;
            b.Click += delegate(object o, EventArgs e) { Dene(delegate { tikla(o, e); }); };
            return b;
        }

        /// <summary>Etiket + kontrol satırlarından oluşan kayıt alanı.</summary>
        public static TableLayoutPanel Alanlar(params object[] ciftler)
        {
            TableLayoutPanel p = new TableLayoutPanel();
            p.Dock = DockStyle.Fill;
            p.ColumnCount = 2;
            p.Padding = new Padding(10);
            p.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
            p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 0; i < ciftler.Length; i += 2)
            {
                Label l = new Label();
                l.Text = (string)ciftler[i];
                l.Dock = DockStyle.Fill;
                l.TextAlign = ContentAlignment.MiddleLeft;
                Control c = (Control)ciftler[i + 1];
                c.Dock = DockStyle.Fill;
                p.RowStyles.Add(new RowStyle(SizeType.Absolute, c is FlowLayoutPanel ? 80 : 34));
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
            f.Height = 46;
            f.Padding = new Padding(6, 4, 6, 0);
            foreach (Control c in kontroller)
            {
                if (c is Label) { c.AutoSize = true; c.Margin = new Padding(3, 11, 3, 3); }
                else if (!(c is Button)) c.Margin = new Padding(3, 7, 6, 3);
                f.Controls.Add(c);
            }
            return f;
        }

        public static Label Yazi(string s) { Label l = new Label(); l.Text = s; return l; }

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

        /// <summary>Veritabanındaki kuruş sütununu TL metnine çevirir.</summary>
        public static DataTable TlYap(DataTable t, string sutun, string yeniAd)
        {
            t.Columns.Add(yeniAd, typeof(string));
            foreach (DataRow r in t.Rows) r[yeniAd] = new Fiyat(Convert.ToInt64(r[sutun])).ToString();
            t.Columns.Remove(sutun);
            return t;
        }

        public static void Basliklar(DataGridView g, params string[] ciftler)
        {
            for (int i = 0; i < ciftler.Length; i += 2)
                if (g.Columns.Contains(ciftler[i])) g.Columns[ciftler[i]].HeaderText = ciftler[i + 1];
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
            if (!decimal.TryParse(s, NumberStyles.AllowDecimalPoint, CultureInfo.GetCultureInfo("tr-TR"), out d))
                throw new EczaneException("Fiyatı 12,50 biçiminde yazın.");
            return d;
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
            Font = new Font("Segoe UI", 9.5f);
        }

        protected void SagPanel(Control icerik, int genislik)
        {
            Panel p = new Panel();
            p.Dock = DockStyle.Right;
            p.Width = genislik;
            p.BackColor = Color.WhiteSmoke;
            p.Controls.Add(icerik);
            Controls.Add(p);
        }
    }
}
