using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace EczaneStokSatis
{
    /// <summary>
    /// Bir satış işlemi. using bloğu bitince Dispose çalışır ve işlem logu yazılır.
    /// </summary>
    public class Satis : IDisposable
    {
        private readonly string logDosyasi;
        private bool kapandi;

        public int Id { get; set; }
        public DateTime Tarih { get; private set; }
        public string Kullanici { get; private set; }
        public List<Ilac> Sepet { get; private set; }
        public bool Tamamlandi { get; set; }

        /// <summary>"Nakit" veya "Kart".</summary>
        public string OdemeTuru
        {
            get { return odemeTuru; }
            set
            {
                if (value != "Nakit" && value != "Kart") throw new EczaneException("Ödeme türü Nakit veya Kart olmalıdır.");
                odemeTuru = value;
            }
        }
        private string odemeTuru = "Nakit";

        public Satis(string kullanici, string logDosyasi)
        {
            Kullanici = kullanici;
            this.logDosyasi = logDosyasi;
            Tarih = DateTime.Now;
            Sepet = new List<Ilac>();
        }

        /// <summary>Çok şekilli hesap: her ilaç kendi SatisFiyatiHesapla metodunu çalıştırır.</summary>
        public static Fiyat ToplamHesapla(List<Ilac> ilaclar)
        {
            Fiyat toplam = new Fiyat(0);
            foreach (Ilac ilac in ilaclar)
                toplam = toplam + ilac.SatisFiyatiHesapla() * ilac.SepetAdedi;
            return toplam;
        }

        public Fiyat Toplam { get { return ToplamHesapla(Sepet); } }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>Yıkıcı: Dispose unutulursa log yine de yazılmaya çalışılır.</summary>
        ~Satis() { Dispose(false); }

        protected virtual void Dispose(bool elleKapatildi)
        {
            if (kapandi) return;
            kapandi = true;
            string satir = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " | " + Kullanici +
                " | satış no: " + (Id == 0 ? "-" : Id.ToString()) +
                " | " + (Tamamlandi ? "TAMAMLANDI" : "İPTAL/BAŞARISIZ");
            // Yıkıcıda başka nesnelere güvenilmez; sepet yalnızca Dispose ile kapanınca okunur.
            if (elleKapatildi) satir += " | kalem: " + Sepet.Count + " | toplam: " + Toplam;
            try { File.AppendAllText(logDosyasi, satir + Environment.NewLine, Encoding.UTF8); }
            catch (IOException) { }                  // Log yazılamaması satışı bozmamalı.
            catch (UnauthorizedAccessException) { }
        }
    }
}
