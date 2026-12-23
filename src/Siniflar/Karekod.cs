using System;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace EczaneStokSatis
{
    /// <summary>
    /// İlaç kutusundaki karekodun (GS1 DataMatrix) veya düz barkodun çözülmüş hali.
    /// GS1 alanları: (01) GTIN 14 hane, (21) seri no, (17) son kullanma YYAAGG, (10) parti no.
    /// Değişken uzunluklu alanlar GS (ASCII 29) karakteriyle biter.
    /// </summary>
    public class Karekod
    {
        public const char GS = '\u001d';

        public string Ham { get; private set; }
        public string Barkod { get; private set; }
        public string SeriNo { get; private set; }
        public string PartiNo { get; private set; }
        public DateTime? SonKullanma { get; private set; }

        /// <summary>Kod GS1 karekod ise true; düz barkod ise false.</summary>
        public bool KarekodMu { get; private set; }

        private Karekod() { SeriNo = PartiNo = ""; }

        public static Karekod Coz(string ham)
        {
            if (string.IsNullOrWhiteSpace(ham)) throw new EczaneException("Okunan kod boş.");
            string s = ham.Trim().Replace("\r", "").Replace("\n", "");
            // Okuyucuların eklediği sembol tanıtıcısı: ]d2 (DataMatrix), ]Q3 (QR), ]C1 (GS1-128), ]E0 (EAN)
            if (s.Length > 3 && s[0] == ']') s = s.Substring(3);
            s = s.Replace("<GS>", GS.ToString()).Replace("\\x1d", GS.ToString()).Trim(GS, ' ');

            Karekod k = new Karekod();
            k.Ham = ham;
            if (s.StartsWith("(01)")) k.ParantezliCoz(s);
            else if (s.Length >= 18 && s.StartsWith("01") && RakamMi(s.Substring(2, 14))) k.Gs1Coz(s);
            else
            {
                if (s.Length == 0) throw new EczaneException("Okunan kod boş.");
                // 14 haneli GTIN'in başındaki 0 atılınca EAN-13 barkodu kalır.
                k.Barkod = s.Length == 14 && s[0] == '0' && RakamMi(s) ? s.Substring(1) : s;
            }
            return k;
        }

        private void Gs1Coz(string s)
        {
            KarekodMu = true;
            int i = 0;
            while (i < s.Length)
            {
                if (s[i] == GS) { i++; continue; }
                if (i + 2 > s.Length) throw new EczaneException("Karekod eksik okunmuş.");
                string ai = s.Substring(i, 2);
                i += 2;
                switch (ai)
                {
                    case "01":
                        Barkod = Gtin(Sabit(s, ref i, 14));
                        break;
                    case "17":
                        SonKullanma = TarihCoz(Sabit(s, ref i, 6));
                        break;
                    case "21":
                        SeriNo = Degisken(s, ref i);
                        break;
                    case "10":
                        PartiNo = Degisken(s, ref i);
                        break;
                    default:
                        throw new EczaneException("Karekodda tanınmayan alan: (" + ai + ")");
                }
            }
            if (Barkod == null) throw new EczaneException("Karekodda ürün numarası (01) yok.");
        }

        /// <summary>"(01)08690000000011(17)270531(10)P1(21)S1" biçimi.</summary>
        private void ParantezliCoz(string s)
        {
            StringBuilder b = new StringBuilder();
            foreach (Match m in Regex.Matches(s, @"\((\d{2})\)([^(]*)"))
                b.Append(m.Groups[1].Value).Append(m.Groups[2].Value).Append(GS);
            Gs1Coz(b.ToString());
        }

        private static string Sabit(string s, ref int i, int uzunluk)
        {
            if (i + uzunluk > s.Length) throw new EczaneException("Karekod eksik okunmuş.");
            string d = s.Substring(i, uzunluk);
            i += uzunluk;
            return d;
        }

        /// <summary>
        /// GS'ye kadar okur. GS hiç yoksa (bazı telefon okuyucuları atar) değerin arkasındaki
        /// "17YYAAGG" son kullanma bloğu aranarak alan sınırı tahmin edilir.
        /// </summary>
        private static string Degisken(string s, ref int i)
        {
            string kalan = s.Substring(i);
            int gs = kalan.IndexOf(GS);
            if (gs >= 0)
            {
                i += gs + 1;
                return kalan.Substring(0, gs);
            }
            Match m = Regex.Match(kalan, @"^(.+?)17(\d{6})((?:10|21).+)?$");
            if (m.Success && GecerliTarih(m.Groups[2].Value))
            {
                i += m.Groups[1].Length;
                return m.Groups[1].Value;
            }
            i = s.Length;
            return kalan;
        }

        private static string Gtin(string gtin)
        {
            if (!RakamMi(gtin)) throw new EczaneException("Karekoddaki ürün numarası geçersiz.");
            return gtin[0] == '0' ? gtin.Substring(1) : gtin;
        }

        private static bool GecerliTarih(string yyaagg)
        {
            try { TarihCoz(yyaagg); return true; }
            catch (EczaneException) { return false; }
        }

        /// <summary>YYAAGG; gün 00 ise ayın son günü demektir.</summary>
        private static DateTime TarihCoz(string yyaagg)
        {
            int yil, ay, gun;
            if (yyaagg.Length != 6 || !int.TryParse(yyaagg.Substring(0, 2), out yil) ||
                !int.TryParse(yyaagg.Substring(2, 2), out ay) || !int.TryParse(yyaagg.Substring(4, 2), out gun) ||
                ay < 1 || ay > 12)
                throw new EczaneException("Karekoddaki son kullanma tarihi geçersiz.");
            yil += 2000;
            if (gun == 0) gun = DateTime.DaysInMonth(yil, ay);
            if (gun > DateTime.DaysInMonth(yil, ay)) throw new EczaneException("Karekoddaki son kullanma tarihi geçersiz.");
            return new DateTime(yil, ay, gun);
        }

        private static bool RakamMi(string s)
        {
            foreach (char c in s) if (c < '0' || c > '9') return false;
            return s.Length > 0;
        }

        /// <summary>Deneme için karekod metni üretir (01 + 21 GS + 17 + 10).</summary>
        public static string Olustur(string barkod, string seriNo, string partiNo, DateTime sonKullanma)
        {
            return "01" + barkod.PadLeft(14, '0') + "21" + seriNo + GS + "17" +
                   sonKullanma.ToString("yyMMdd", CultureInfo.InvariantCulture) + "10" + partiNo;
        }

        /// <summary>Ekranda gösterilecek kısa özet: "SKT 31.05.2027 · parti P1 · seri S1".</summary>
        public string Ozet()
        {
            if (!KarekodMu) return "barkod " + Barkod;
            string s = SonKullanma.HasValue ? "SKT " + SonKullanma.Value.ToString("dd.MM.yyyy") : "";
            if (PartiNo != "") s += (s == "" ? "" : " · ") + "parti " + PartiNo;
            if (SeriNo != "") s += (s == "" ? "" : " · ") + "seri " + SeriNo;
            return s;
        }
    }
}
