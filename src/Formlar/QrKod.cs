using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;

namespace EczaneStokSatis
{
    /// <summary>
    /// Küçük bir QR kod üreticisi (ISO/IEC 18004): bayt modu, M düzeyi hata düzeltme, sürüm 1-10 (en fazla 213 bayt).
    /// Telefonun bağlanacağı adresi ve deneme karekodlarını ekranda göstermek için kullanılır.
    /// </summary>
    internal static class QrKod
    {
        // M düzeyi için sürüm başına blok başına hata düzeltme kod sözcüğü ve blok sayısı (indeks = sürüm).
        private static readonly int[] HataKodSozcugu = { -1, 10, 16, 26, 18, 24, 16, 18, 22, 22, 26 };
        private static readonly int[] BlokSayisi = { -1, 1, 1, 1, 2, 2, 4, 4, 4, 5, 5 };

        /// <summary>Metni QR matrisine çevirir; true koyu modüldür. [y, x]</summary>
        public static bool[,] Uret(string metin)
        {
            byte[] veri = Encoding.UTF8.GetBytes(metin);
            int surum = 0;
            for (int v = 1; v <= 10; v++)
                if (4 + (v < 10 ? 8 : 16) + veri.Length * 8 <= VeriKodSozcugu(v) * 8) { surum = v; break; }
            if (surum == 0) throw new EczaneException("QR kod için metin çok uzun.");

            // Bit dizisi: mod (0100 = bayt), uzunluk, veri, bitiş, dolgu
            List<bool> bitler = new List<bool>();
            BitEkle(bitler, 4, 4);
            BitEkle(bitler, veri.Length, surum < 10 ? 8 : 16);
            foreach (byte b in veri) BitEkle(bitler, b, 8);
            int kapasite = VeriKodSozcugu(surum) * 8;
            BitEkle(bitler, 0, Math.Min(4, kapasite - bitler.Count));
            BitEkle(bitler, 0, (8 - bitler.Count % 8) % 8);
            for (int dolgu = 0xEC; bitler.Count < kapasite; dolgu ^= 0xEC ^ 0x11) BitEkle(bitler, dolgu, 8);

            byte[] kodSozcukleri = new byte[bitler.Count / 8];
            for (int i = 0; i < bitler.Count; i++) if (bitler[i]) kodSozcukleri[i >> 3] |= (byte)(1 << (7 - (i & 7)));

            Matris m = new Matris(surum);
            m.SabitDesenler();
            m.KodSozcukleriniYerlestir(HataEkleVeHarmanla(kodSozcukleri, surum));

            // 8 maskenin en düşük ceza puanlısı seçilir.
            int enIyi = 0, enAz = int.MaxValue;
            for (int maske = 0; maske < 8; maske++)
            {
                m.MaskeUygula(maske);
                m.BicimBitleri(maske);
                int ceza = m.Ceza();
                if (ceza < enAz) { enAz = ceza; enIyi = maske; }
                m.MaskeUygula(maske);       // XOR geri alır
            }
            m.MaskeUygula(enIyi);
            m.BicimBitleri(enIyi);
            return m.Modul;
        }

        /// <summary>QR kodu, etrafında 4 modül boşlukla bitmap olarak çizer.</summary>
        public static Bitmap Resim(string metin, int modulPiksel)
        {
            bool[,] q = Uret(metin);
            int n = q.GetLength(0), boyut = (n + 8) * modulPiksel;
            Bitmap b = new Bitmap(boyut, boyut);
            using (Graphics g = Graphics.FromImage(b))
            {
                g.Clear(Color.White);
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                        if (q[y, x]) g.FillRectangle(Brushes.Black, (x + 4) * modulPiksel, (y + 4) * modulPiksel, modulPiksel, modulPiksel);
            }
            return b;
        }

        private static void BitEkle(List<bool> bitler, int deger, int uzunluk)
        {
            for (int i = uzunluk - 1; i >= 0; i--) bitler.Add(((deger >> i) & 1) != 0);
        }

        private static int HamModulSayisi(int v)
        {
            int sonuc = (16 * v + 128) * v + 64;
            if (v >= 2)
            {
                int hiza = v / 7 + 2;
                sonuc -= (25 * hiza - 10) * hiza - 55;
                if (v >= 7) sonuc -= 36;
            }
            return sonuc;
        }

        private static int VeriKodSozcugu(int v) { return HamModulSayisi(v) / 8 - HataKodSozcugu[v] * BlokSayisi[v]; }

        private static byte[] HataEkleVeHarmanla(byte[] veri, int v)
        {
            int blok = BlokSayisi[v], hataUzunlugu = HataKodSozcugu[v], ham = HamModulSayisi(v) / 8;
            int kisaBlok = blok - ham % blok, kisaUzunluk = ham / blok;
            byte[] bolen = ReedSolomonBolen(hataUzunlugu);
            List<byte[]> bloklar = new List<byte[]>();
            for (int i = 0, k = 0; i < blok; i++)
            {
                int uzunluk = kisaUzunluk - hataUzunlugu + (i < kisaBlok ? 0 : 1);
                byte[] dat = new byte[uzunluk];
                Array.Copy(veri, k, dat, 0, uzunluk);
                k += uzunluk;
                byte[] hata = ReedSolomonKalan(dat, bolen);
                // Kısa bloklara harmanlamada atlanacak bir yer tutucu eklenir.
                byte[] tam = new byte[kisaUzunluk + 1];
                Array.Copy(dat, 0, tam, 0, uzunluk);
                Array.Copy(hata, 0, tam, kisaUzunluk + 1 - hataUzunlugu, hataUzunlugu);
                bloklar.Add(tam);
            }
            List<byte> sonuc = new List<byte>();
            for (int i = 0; i < kisaUzunluk + 1; i++)
                for (int j = 0; j < bloklar.Count; j++)
                    if (i != kisaUzunluk - hataUzunlugu || j >= kisaBlok) sonuc.Add(bloklar[j][i]);
            return sonuc.ToArray();
        }

        private static byte[] ReedSolomonBolen(int derece)
        {
            byte[] sonuc = new byte[derece];
            sonuc[derece - 1] = 1;
            int kok = 1;
            for (int i = 0; i < derece; i++)
            {
                for (int j = 0; j < sonuc.Length; j++)
                {
                    sonuc[j] = Carp(sonuc[j], kok);
                    if (j + 1 < sonuc.Length) sonuc[j] ^= sonuc[j + 1];
                }
                kok = Carp(kok, 0x02);
            }
            return sonuc;
        }

        internal static byte[] ReedSolomonKalan(byte[] veri, byte[] bolen)
        {
            byte[] sonuc = new byte[bolen.Length];
            foreach (byte b in veri)
            {
                int carpan = b ^ sonuc[0];
                Array.Copy(sonuc, 1, sonuc, 0, sonuc.Length - 1);
                sonuc[sonuc.Length - 1] = 0;
                for (int i = 0; i < sonuc.Length; i++) sonuc[i] ^= Carp(bolen[i], carpan);
            }
            return sonuc;
        }

        /// <summary>GF(2^8) çarpımı, indirgeme polinomu 0x11D.</summary>
        private static byte Carp(int x, int y)
        {
            int z = 0;
            for (int i = 7; i >= 0; i--)
            {
                z = (z << 1) ^ ((z >> 7) * 0x11D);
                z ^= ((y >> i) & 1) * x;
            }
            return (byte)z;
        }

        private sealed class Matris
        {
            public readonly bool[,] Modul;
            private readonly bool[,] sabit;
            private readonly int surum, n;

            public Matris(int surum)
            {
                this.surum = surum;
                n = surum * 4 + 17;
                Modul = new bool[n, n];
                sabit = new bool[n, n];
            }

            private void Koy(int x, int y, bool koyu) { Modul[y, x] = koyu; sabit[y, x] = true; }

            public void SabitDesenler()
            {
                for (int i = 0; i < n; i++) { Koy(6, i, i % 2 == 0); Koy(i, 6, i % 2 == 0); }
                BulucuDesen(3, 3);
                BulucuDesen(n - 4, 3);
                BulucuDesen(3, n - 4);
                int[] hiza = HizalamaKonumlari();
                for (int i = 0; i < hiza.Length; i++)
                    for (int j = 0; j < hiza.Length; j++)
                        if (!(i == 0 && j == 0) && !(i == 0 && j == hiza.Length - 1) && !(i == hiza.Length - 1 && j == 0))
                            HizalamaDeseni(hiza[i], hiza[j]);
                BicimBitleri(0);       // yer ayırmak için
                SurumBitleri();
            }

            private void BulucuDesen(int x, int y)
            {
                for (int dy = -4; dy <= 4; dy++)
                    for (int dx = -4; dx <= 4; dx++)
                    {
                        int uzaklik = Math.Max(Math.Abs(dx), Math.Abs(dy)), xx = x + dx, yy = y + dy;
                        if (xx >= 0 && xx < n && yy >= 0 && yy < n) Koy(xx, yy, uzaklik != 2 && uzaklik != 4);
                    }
            }

            private void HizalamaDeseni(int x, int y)
            {
                for (int dy = -2; dy <= 2; dy++)
                    for (int dx = -2; dx <= 2; dx++)
                        Koy(x + dx, y + dy, Math.Max(Math.Abs(dx), Math.Abs(dy)) != 1);
            }

            private int[] HizalamaKonumlari()
            {
                if (surum == 1) return new int[0];
                int sayi = surum / 7 + 2;
                int adim = (surum * 8 + sayi * 3 + 5) / (sayi * 4 - 4) * 2;
                int[] sonuc = new int[sayi];
                sonuc[0] = 6;
                for (int i = sayi - 1, konum = n - 7; i >= 1; i--, konum -= adim) sonuc[i] = konum;
                return sonuc;
            }

            /// <summary>M düzeyi (bitleri 00) + maske, BCH(15,5) ile; iki kopya yazılır.</summary>
            public void BicimBitleri(int maske)
            {
                int veri = (0 << 3) | maske, kalan = veri;
                for (int i = 0; i < 10; i++) kalan = (kalan << 1) ^ ((kalan >> 9) * 0x537);
                int bit = ((veri << 10) | kalan) ^ 0x5412;
                for (int i = 0; i <= 5; i++) Koy(8, i, Bit(bit, i));
                Koy(8, 7, Bit(bit, 6));
                Koy(8, 8, Bit(bit, 7));
                Koy(7, 8, Bit(bit, 8));
                for (int i = 9; i < 15; i++) Koy(14 - i, 8, Bit(bit, i));
                for (int i = 0; i < 8; i++) Koy(n - 1 - i, 8, Bit(bit, i));
                for (int i = 8; i < 15; i++) Koy(8, n - 15 + i, Bit(bit, i));
                Koy(8, n - 8, true);   // her zaman koyu modül
            }

            private void SurumBitleri()
            {
                if (surum < 7) return;
                int kalan = surum;
                for (int i = 0; i < 12; i++) kalan = (kalan << 1) ^ ((kalan >> 11) * 0x1F25);
                int bit = (surum << 12) | kalan;
                for (int i = 0; i < 18; i++)
                {
                    bool b = Bit(bit, i);
                    int a = n - 11 + i % 3, c = i / 3;
                    Koy(a, c, b);
                    Koy(c, a, b);
                }
            }

            /// <summary>Sağ alttan başlayıp ikişer sütunluk şeritler halinde zikzak yerleştirir.</summary>
            public void KodSozcukleriniYerlestir(byte[] veri)
            {
                int i = 0;
                for (int sag = n - 1; sag >= 1; sag -= 2)
                {
                    if (sag == 6) sag = 5;
                    for (int dikey = 0; dikey < n; dikey++)
                        for (int j = 0; j < 2; j++)
                        {
                            int x = sag - j;
                            bool yukari = ((sag + 1) & 2) == 0;
                            int y = yukari ? n - 1 - dikey : dikey;
                            if (!sabit[y, x] && i < veri.Length * 8)
                            {
                                Modul[y, x] = Bit(veri[i >> 3], 7 - (i & 7));
                                i++;
                            }
                        }
                }
            }

            public void MaskeUygula(int maske)
            {
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        if (sabit[y, x]) continue;
                        bool ters;
                        switch (maske)
                        {
                            case 0: ters = (x + y) % 2 == 0; break;
                            case 1: ters = y % 2 == 0; break;
                            case 2: ters = x % 3 == 0; break;
                            case 3: ters = (x + y) % 3 == 0; break;
                            case 4: ters = (x / 3 + y / 2) % 2 == 0; break;
                            case 5: ters = x * y % 2 + x * y % 3 == 0; break;
                            case 6: ters = (x * y % 2 + x * y % 3) % 2 == 0; break;
                            default: ters = ((x + y) % 2 + x * y % 3) % 2 == 0; break;
                        }
                        if (ters) Modul[y, x] = !Modul[y, x];
                    }
            }

            /// <summary>Standarttaki dört ceza kuralı: uzun seriler, 2x2 bloklar, bulucuya benzeyen desen, koyu oranı.</summary>
            public int Ceza()
            {
                int ceza = 0, koyu = 0;
                for (int yon = 0; yon < 2; yon++)
                    for (int a = 0; a < n; a++)
                    {
                        int seri = 0;
                        bool onceki = false;
                        for (int b = 0; b < n; b++)
                        {
                            bool m = yon == 0 ? Modul[a, b] : Modul[b, a];
                            if (b > 0 && m == onceki) { seri++; if (seri == 5) ceza += 3; else if (seri > 5) ceza++; }
                            else seri = 1;
                            onceki = m;
                            if (b + 10 < n && Desen(yon, a, b)) ceza += 40;
                        }
                    }
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        if (Modul[y, x]) koyu++;
                        if (x + 1 < n && y + 1 < n && Modul[y, x] == Modul[y, x + 1] && Modul[y, x] == Modul[y + 1, x] && Modul[y, x] == Modul[y + 1, x + 1])
                            ceza += 3;
                    }
                int toplam = n * n;
                int k = (Math.Abs(koyu * 20 - toplam * 10) + toplam - 1) / toplam - 1;
                return ceza + Math.Max(0, k) * 10;
            }

            private static readonly bool[] Desen1 = { true, false, true, true, true, false, true, false, false, false, false };
            private static readonly bool[] Desen2 = { false, false, false, false, true, false, true, true, true, false, true };

            private bool Desen(int yon, int a, int b)
            {
                bool bir = true, iki = true;
                for (int i = 0; i < 11; i++)
                {
                    bool m = yon == 0 ? Modul[a, b + i] : Modul[b + i, a];
                    if (m != Desen1[i]) bir = false;
                    if (m != Desen2[i]) iki = false;
                }
                return bir || iki;
            }

            private static bool Bit(int x, int i) { return ((x >> i) & 1) != 0; }
        }
    }
}
