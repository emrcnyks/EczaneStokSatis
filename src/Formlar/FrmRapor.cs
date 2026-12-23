using System;
using System.Data;
using System.Windows.Forms;

namespace EczaneStokSatis
{
    internal class FrmRapor : SayfaFormu
    {
        /// <summary>Bu kadar gün veya daha az kaldıysa satır kırmızı, 30 güne kadar sarı olur.</summary>
        private const int KirmiziGun = 7, SariGun = 30;

        private readonly DataGridView tablo = Arayuz.Tablo();
        private readonly DateTimePicker gun = new DateTimePicker();
        private readonly Label ozet = Arayuz.Yazi("");
        private bool sktRaporu;

        public FrmRapor(EczaneServisi s, Kullanici k) : base(s, k, "Raporlar")
        {
            gun.Format = DateTimePickerFormat.Short;
            gun.Width = 110;
            Button skt = Arayuz.Dugme("SKT (30 gün)", delegate { Skt(); });
            Button gunluk = Arayuz.Dugme("Günlük satış", delegate { Gunluk(); });
            Button cok = Arayuz.Dugme("En çok satılan", delegate
            {
                Goster(Arayuz.TlYap(Servis.EnCokSatilanlar(), "ToplamKurus", "Tutar"), false, "İlk 10 ilaç");
                Arayuz.Basliklar(tablo, "ToplamAdet", "Toplam adet");
            });
            Button kritik = Arayuz.Dugme("Kritik stok", delegate
            {
                DataTable t = Servis.KritikStoklar();
                Goster(t, false, t.Rows.Count + " ilaç kritik seviyede");
                Arayuz.Basliklar(tablo, "StokMiktari", "Stok", "KritikStok", "Kritik seviye", "Tedarikci", "Tedarikçi");
            });
            Panel ust = new Panel();
            ust.Dock = DockStyle.Top;
            ust.Height = 80;
            FlowLayoutPanel oz = Arayuz.Serit(ozet);
            ust.Controls.Add(oz);
            ust.Controls.Add(Arayuz.Serit(skt, cok, kritik, gun, gunluk));
            Controls.Add(tablo);
            Controls.Add(ust);
            tablo.DataBindingComplete += delegate { Renklendir(); };
            Load += delegate { Arayuz.Dene(Skt); };
        }

        private void Goster(DataTable t, bool skt, string yazi)
        {
            sktRaporu = skt;
            tablo.DataSource = t;
            ozet.Text = yazi;
            tablo.ClearSelection();       // seçim rengi kırmızı/sarıyı örtmesin
            Renklendir();
        }

        private void Skt()
        {
            Goster(Servis.SktRaporu(SariGun), true, "Kırmızı: süresi geçmiş veya " + KirmiziGun + " gün ve altı.  Sarı: " + SariGun + " gün içinde dolacak.");
            Arayuz.Basliklar(tablo, "StokMiktari", "Stok", "SonKullanma", "Son kullanma", "KalanGun", "Kalan gün");
        }

        private void Gunluk()
        {
            DataTable t = Servis.GunlukSatis(gun.Value);
            Fiyat ciro = new Fiyat(0);
            foreach (DataRow r in t.Rows) ciro = ciro + new Fiyat(Convert.ToInt64(r["ToplamKurus"]));
            Goster(Arayuz.TlYap(t, "ToplamKurus", "Tutar"), false, gun.Value.ToString("dd.MM.yyyy") + ": " + t.Rows.Count + " satış, ciro " + ciro);
            Arayuz.Basliklar(tablo, "SatisNo", "Satış no", "Kullanici", "Kullanıcı");
        }

        private void Renklendir()
        {
            if (!sktRaporu || !tablo.Columns.Contains("KalanGun")) return;
            foreach (DataGridViewRow g in tablo.Rows)
                g.DefaultCellStyle.BackColor = Convert.ToInt32(g.Cells["KalanGun"].Value) <= KirmiziGun ? Arayuz.Kirmizi : Arayuz.Sari;
        }
    }
}
