using System;

namespace EczaneStokSatis
{
    public enum SgkTuru { Yok, Calisan, Emekli }

    public class Hasta
    {
        public int Id { get; set; }
        public string Ad { get; private set; }
        public string Tc { get; private set; }
        public string Telefon { get; private set; }
        public SgkTuru SgkTuru { get; private set; }

        /// <summary>Kısa kurucu: telefon ve SGK bilgisi olmayan hasta.</summary>
        public Hasta(string ad, string tc) : this(ad, tc, "", SgkTuru.Yok) { }

        /// <summary>Aşırı yüklenmiş kurucu. Doğrulama yalnızca burada yapılır.</summary>
        public Hasta(string ad, string tc, string telefon, SgkTuru sgkTuru)
        {
            if (string.IsNullOrWhiteSpace(ad)) throw new EczaneException("Hasta adı boş olamaz.");
            if (!TcGecerliMi(tc)) throw new EczaneException("TC kimlik numarası geçersiz.");
            Ad = ad.Trim();
            Tc = tc;
            Telefon = (telefon ?? "").Trim();
            SgkTuru = sgkTuru;
        }

        /// <summary>11 hane ve iki kontrol basamağı denetimi.</summary>
        public static bool TcGecerliMi(string tc)
        {
            if (tc == null || tc.Length != 11 || tc[0] == '0') return false;
            int tek = 0, cift = 0, toplam = 0;
            for (int i = 0; i < 11; i++)
            {
                if (tc[i] < '0' || tc[i] > '9') return false;
                int r = tc[i] - '0';
                if (i < 9) { if (i % 2 == 0) tek += r; else cift += r; }
                if (i < 10) toplam += r;
            }
            int onuncu = ((tek * 7 - cift) % 10 + 10) % 10;
            return onuncu == tc[9] - '0' && toplam % 10 == tc[10] - '0';
        }

        public override string ToString() { return Ad + " (" + SgkTuru + ")"; }
    }
}
