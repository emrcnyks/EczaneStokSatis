using System;
using System.Data;
using System.IO;
using System.Reflection;
using System.Text;

namespace EczaneStokSatis
{
    /// <summary>
    /// Veritabanı bağlantısı. Kullanıcıdan gelen değerler SQL metnine eklenmez;
    /// her zaman ? parametresiyle gönderilir (SQL enjeksiyonuna karşı).
    /// </summary>
    public sealed class VeriTabani : IDisposable
    {
        private readonly SqliteBaglanti baglanti;
        public string Dosya { get; private set; }

        /// <param name="zenginOrnekVeri">
        /// true ise ilk kurulumda ek ilaçlar, hastalar ve 90 günlük satış geçmişi de eklenir (uygulama).
        /// Testler yalnızca temel örnek veriyle çalışır.
        /// </param>
        public VeriTabani(string dosya, bool zenginOrnekVeri = false)
        {
            Dosya = Path.GetFullPath(dosya);
            Directory.CreateDirectory(Path.GetDirectoryName(Dosya));
            baglanti = new SqliteBaglanti(Dosya);
            baglanti.Betik("PRAGMA foreign_keys = ON;");
            if (Sorgu("SELECT name FROM sqlite_master WHERE type = 'table' AND name = ?", "Ilaclar").Rows.Count == 0)
                Kur(zenginOrnekVeri);
            else
                Guncelle();
        }

        /// <summary>İlk açılışta tabloları, örnek veriyi ve deneme kullanıcılarını oluşturur.</summary>
        private void Kur(bool zenginOrnekVeri)
        {
            Islem(delegate
            {
                baglanti.Betik(Kaynak("01_tablolar.sql"));
                baglanti.Betik(Kaynak("03_ek_tablolar.sql"));
                // Windows'un SQLite'ında 'localtime' çalışmadığı için bugünün tarihi buradan verilir.
                baglanti.Betik(Kaynak("02_ornek_veri.sql")
                    .Replace("date('now'", "date('" + DateTime.Today.ToString("yyyy-MM-dd") + "'"));
                KullaniciEkle("yonetici", "1234", "Yonetici");
                KullaniciEkle("eczaci", "1234", "Eczaci");
                KullaniciEkle("kalfa", "1234", "Kalfa");
                if (zenginOrnekVeri) OrnekVeri.Ekle(this);
            });
        }

        /// <summary>Önceki sürümle oluşturulmuş veritabanına yeni sütun ve tabloları ekler. Veri silinmez.</summary>
        private void Guncelle()
        {
            Islem(delegate
            {
                SutunEkle("Ilaclar", "AlisKurus", "INTEGER NOT NULL DEFAULT 0");
                SutunEkle("Satislar", "OdemeTuru", "TEXT NOT NULL DEFAULT 'Nakit'");
                SutunEkle("Satislar", "Durum", "TEXT NOT NULL DEFAULT 'Tamam'");
                SutunEkle("Satislar", "IadeTarihi", "TEXT");
                SutunEkle("SatisKalemleri", "SgkKurus", "INTEGER NOT NULL DEFAULT 0");
                SutunEkle("SatisKalemleri", "AlisKurus", "INTEGER NOT NULL DEFAULT 0");
                baglanti.Betik(Kaynak("03_ek_tablolar.sql"));
            });
        }

        private void SutunEkle(string tablo, string sutun, string tanim)
        {
            foreach (DataRow r in Sorgu("PRAGMA table_info(" + tablo + ")").Rows)
                if ((string)r["name"] == sutun) return;
            // Tablo ve sütun adları sabit metindir; kullanıcıdan gelmez.
            baglanti.Betik("ALTER TABLE " + tablo + " ADD COLUMN " + sutun + " " + tanim + ";");
        }

        private void KullaniciEkle(string ad, string sifre, string rol)
        {
            Calistir("INSERT INTO Kullanicilar (KullaniciAdi, SifreOzeti, Rol) VALUES (?, ?, ?)",
                     ad, Sifreleme.OzetOlustur(sifre), rol);
        }

        private static string Kaynak(string ad)
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(ad))
            {
                if (s == null) throw new EczaneException("Kurulum dosyası bulunamadı: " + ad);
                using (StreamReader r = new StreamReader(s, Encoding.UTF8)) return r.ReadToEnd();
            }
        }

        public DataTable Sorgu(string sql, params object[] degerler) { return baglanti.Calistir(sql, degerler); }

        /// <summary>INSERT/UPDATE/DELETE çalıştırır, etkilenen satır sayısını döndürür.</summary>
        public int Calistir(string sql, params object[] degerler)
        {
            baglanti.Calistir(sql, degerler);
            return baglanti.Degisen;
        }

        public int SonId { get { return (int)baglanti.SonId; } }

        /// <summary>İşi tek işlem (transaction) içinde yapar; hata olursa hepsini geri alır.</summary>
        public void Islem(Action is_)
        {
            baglanti.Betik("BEGIN IMMEDIATE;");
            try
            {
                is_();
                baglanti.Betik("COMMIT;");
            }
            catch
            {
                try { baglanti.Betik("ROLLBACK;"); } catch (EczaneException) { }
                throw;
            }
        }

        public void Yedekle(string hedef)
        {
            if (string.Equals(Path.GetFullPath(hedef), Dosya, StringComparison.OrdinalIgnoreCase))
                throw new EczaneException("Yedek, kullanılan veritabanının üzerine yazılamaz.");
            using (FileStream k = new FileStream(Dosya, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (FileStream h = new FileStream(hedef, FileMode.Create, FileAccess.Write))
                k.CopyTo(h);
        }

        public void Dispose() { baglanti.Dispose(); }
    }
}
