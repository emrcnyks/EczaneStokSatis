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

        private static byte[] Hesapla(string sifre, byte[] tuz)
        {
            using (Rfc2898DeriveBytes d = new Rfc2898DeriveBytes(sifre, tuz, Tekrar)) return d.GetBytes(32);
        }
    }
}
