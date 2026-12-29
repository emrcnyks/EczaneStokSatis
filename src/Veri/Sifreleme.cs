using System;
using System.Security.Cryptography;

namespace EczaneStokSatis
{
    /// <summary>Şifreler düz metin değil, tuzlu PBKDF2 özeti olarak saklanır.</summary>
    public static class Sifreleme
    {
        private const int Tekrar = 50000;

        public static string OzetOlustur(string sifre)
        {
            byte[] tuz = new byte[16];
            using (RandomNumberGenerator r = RandomNumberGenerator.Create()) r.GetBytes(tuz);
            return Convert.ToBase64String(tuz) + ":" + Convert.ToBase64String(Hesapla(sifre, tuz));
        }

        public static bool Dogrula(string sifre, string kayit)
        {
            string[] p = kayit.Split(':');
            byte[] beklenen = Convert.FromBase64String(p[1]);
            byte[] gelen = Hesapla(sifre, Convert.FromBase64String(p[0]));
            int fark = 0;
            for (int i = 0; i < beklenen.Length; i++) fark |= beklenen[i] ^ gelen[i];
            return fark == 0;
        }

        /// <summary>Eşleştirilen telefona verilen 256 bitlik rastgele anahtar.</summary>
        public static string AnahtarUret()
        {
            byte[] b = new byte[32];
            using (RandomNumberGenerator r = RandomNumberGenerator.Create()) r.GetBytes(b);
            return Convert.ToBase64String(b);
        }

        public static string AnahtarOzeti(string anahtar)
        {
            using (SHA256 h = SHA256.Create())
                return Convert.ToBase64String(h.ComputeHash(System.Text.Encoding.UTF8.GetBytes(anahtar ?? "")));
        }

        private static byte[] Hesapla(string sifre, byte[] tuz)
        {
            using (Rfc2898DeriveBytes d = new Rfc2898DeriveBytes(sifre, tuz, Tekrar)) return d.GetBytes(32);
        }
    }
}
