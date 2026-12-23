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

        public VeriTabani(string dosya)
        {
            Dosya = Path.GetFullPath(dosya);
            Directory.CreateDirectory(Path.GetDirectoryName(Dosya));
            baglanti = new SqliteBaglanti(Dosya);
            baglanti.Betik("PRAGMA foreign_keys = ON;");
            if (Sorgu("SELECT name FROM sqlite_master WHERE type = 'table' AND name = ?", "Ilaclar").Rows.Count == 0)
                Kur();
        }

        /// <summary>İlk açılışta tabloları, örnek veriyi ve deneme kullanıcılarını oluşturur.</summary>
        private void Kur()
        {
            Islem(delegate
            {
                baglanti.Betik(Kaynak("01_tablolar.sql"));
                // Windows'un SQLite'ında 'localtime' çalışmadığı için bugünün tarihi buradan verilir.
                baglanti.Betik(Kaynak("02_ornek_veri.sql")
                    .Replace("date('now'", "date('" + DateTime.Today.ToString("yyyy-MM-dd") + "'"));
                KullaniciEkle("yonetici", "1234", "Yonetici");
                KullaniciEkle("eczaci", "1234", "Eczaci");
                KullaniciEkle("kalfa", "1234", "Kalfa");
            });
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
