using System;
using System.Data;
using System.Runtime.InteropServices;
using System.Text;

namespace EczaneStokSatis
{
    /// <summary>
    /// Windows 10/11 ile gelen SQLite kütüphanesine (winsqlite3.dll) ince bir köprü.
    /// Bu sayede ayrıca veritabanı sunucusu veya paket kurmak gerekmez.
    /// Projenin geri kalanı bu sınıfı değil, VeriTabani sınıfını kullanır.
    /// </summary>
    internal sealed class SqliteBaglanti : IDisposable
    {
#if LINUX
        private const string Dll = "libsqlite3.so.0";
#else
        private const string Dll = "winsqlite3.dll";
#endif
        private const int Satir = 100, Bitti = 101;
        private static readonly IntPtr KopyaAl = new IntPtr(-1);

        [DllImport(Dll)] private static extern int sqlite3_open_v2(byte[] ad, out IntPtr db, int bayrak, IntPtr vfs);
        [DllImport(Dll)] private static extern int sqlite3_close(IntPtr db);
        [DllImport(Dll)] private static extern IntPtr sqlite3_errmsg16(IntPtr db);
        [DllImport(Dll)] private static extern int sqlite3_exec(IntPtr db, byte[] sql, IntPtr f, IntPtr a, IntPtr hata);
        [DllImport(Dll)] private static extern int sqlite3_prepare_v2(IntPtr db, byte[] sql, int boy, out IntPtr komut, IntPtr kalan);
        [DllImport(Dll)] private static extern int sqlite3_step(IntPtr komut);
        [DllImport(Dll)] private static extern int sqlite3_finalize(IntPtr komut);
        [DllImport(Dll)] private static extern int sqlite3_bind_parameter_count(IntPtr komut);
        [DllImport(Dll)] private static extern int sqlite3_bind_int64(IntPtr komut, int sira, long deger);
        [DllImport(Dll)] private static extern int sqlite3_bind_null(IntPtr komut, int sira);
        [DllImport(Dll)] private static extern int sqlite3_bind_text(IntPtr komut, int sira, byte[] deger, int boy, IntPtr sil);
        [DllImport(Dll)] private static extern int sqlite3_column_count(IntPtr komut);
        [DllImport(Dll)] private static extern IntPtr sqlite3_column_name(IntPtr komut, int sira);
        [DllImport(Dll)] private static extern int sqlite3_column_type(IntPtr komut, int sira);
        [DllImport(Dll)] private static extern long sqlite3_column_int64(IntPtr komut, int sira);
        [DllImport(Dll)] private static extern IntPtr sqlite3_column_text(IntPtr komut, int sira);
        [DllImport(Dll)] private static extern int sqlite3_column_bytes(IntPtr komut, int sira);
        [DllImport(Dll)] private static extern long sqlite3_last_insert_rowid(IntPtr db);
        [DllImport(Dll)] private static extern int sqlite3_changes(IntPtr db);

        private IntPtr db;

        public SqliteBaglanti(string dosya)
        {
            // 6 = okuma/yazma + yoksa oluştur
            if (sqlite3_open_v2(Utf8(dosya), out db, 6, IntPtr.Zero) != 0)
            {
                string m = Hata();
                Dispose();
                throw new EczaneException("Veritabanı açılamadı: " + m);
            }
        }

        public long SonId { get { return sqlite3_last_insert_rowid(db); } }
        public int Degisen { get { return sqlite3_changes(db); } }

        /// <summary>Birden çok komut içeren, parametresiz SQL betiğini çalıştırır.</summary>
        public void Betik(string sql)
        {
            if (sqlite3_exec(db, Utf8(sql), IntPtr.Zero, IntPtr.Zero, IntPtr.Zero) != 0)
                throw new EczaneException("Veritabanı hatası: " + Hata());
        }

        /// <summary>Soru işaretli (?) parametreleri sırayla bağlar ve sonucu tablo olarak döndürür.</summary>
        public DataTable Calistir(string sql, object[] degerler)
        {
            IntPtr k;
            if (sqlite3_prepare_v2(db, Utf8(sql), -1, out k, IntPtr.Zero) != 0)
                throw new EczaneException("Veritabanı hatası: " + Hata());
            try
            {
                if (sqlite3_bind_parameter_count(k) != degerler.Length)
                    throw new ArgumentException("Parametre sayısı sorguyla uyuşmuyor.");
                for (int i = 0; i < degerler.Length; i++) Bagla(k, i + 1, degerler[i]);

                DataTable t = new DataTable();
                int sutun = sqlite3_column_count(k);
                for (int i = 0; i < sutun; i++)
                    t.Columns.Add(Metin(sqlite3_column_name(k, i)), typeof(object));

                int sonuc;
                while ((sonuc = sqlite3_step(k)) == Satir)
                {
                    object[] r = new object[sutun];
                    for (int i = 0; i < sutun; i++) r[i] = Oku(k, i);
                    t.Rows.Add(r);
                }
                if (sonuc != Bitti) throw new EczaneException("Veritabanı hatası: " + Hata());
                return t;
            }
            finally { sqlite3_finalize(k); }
        }

        private static void Bagla(IntPtr k, int sira, object deger)
        {
            if (deger == null || deger == DBNull.Value) sqlite3_bind_null(k, sira);
            else if (deger is int || deger is long || deger is bool) sqlite3_bind_int64(k, sira, Convert.ToInt64(deger));
            else if (deger is DateTime) Bagla(k, sira, ((DateTime)deger).ToString("yyyy-MM-dd"));
            else
            {
                byte[] b = Encoding.UTF8.GetBytes(deger.ToString());
                sqlite3_bind_text(k, sira, b.Length == 0 ? new byte[1] : b, b.Length, KopyaAl);
            }
        }

        private static object Oku(IntPtr k, int i)
        {
            switch (sqlite3_column_type(k, i))
            {
                case 1: return sqlite3_column_int64(k, i);
                case 5: return DBNull.Value;
                default:
                    IntPtr p = sqlite3_column_text(k, i);
                    byte[] b = new byte[sqlite3_column_bytes(k, i)];
                    if (b.Length > 0) Marshal.Copy(p, b, 0, b.Length);
                    return Encoding.UTF8.GetString(b);
            }
        }

        private static byte[] Utf8(string s) { return Encoding.UTF8.GetBytes(s + "\0"); }

        private static string Metin(IntPtr p)
        {
            int n = 0;
            while (Marshal.ReadByte(p, n) != 0) n++;
            byte[] b = new byte[n];
            Marshal.Copy(p, b, 0, n);
            return Encoding.UTF8.GetString(b);
        }

        private string Hata() { return Marshal.PtrToStringUni(sqlite3_errmsg16(db)); }

        public void Dispose()
        {
            if (db != IntPtr.Zero) { sqlite3_close(db); db = IntPtr.Zero; }
        }
    }
}
