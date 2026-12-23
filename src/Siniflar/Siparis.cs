using System;
using System.Collections.Generic;

namespace EczaneStokSatis
{
    /// <summary>Siparişteki bir satır: hangi ilaçtan kaç kutu, hangi alış fiyatıyla.</summary>
    public class SiparisKalemi
    {
        public int IlacId { get; private set; }
        public string IlacAdi { get; private set; }
        public int Adet { get; private set; }
        public Fiyat AlisFiyati { get; private set; }

        public SiparisKalemi(int ilacId, string ilacAdi, int adet, Fiyat alisFiyati)
        {
            if (adet <= 0) throw new EczaneException("Sipariş adedi sıfırdan büyük olmalıdır.");
            if (alisFiyati == null) throw new EczaneException("Alış fiyatı girilmelidir.");
            IlacId = ilacId;
            IlacAdi = ilacAdi;
            Adet = adet;
            AlisFiyati = alisFiyati;
        }

        public Fiyat Tutar { get { return AlisFiyati * Adet; } }
    }

    /// <summary>Tedarikçiye verilen sipariş. Teslim alınınca kalemler stoğa girer.</summary>
    public class Siparis
    {
        public int Id { get; set; }
        public int TedarikciId { get; private set; }
        public List<SiparisKalemi> Kalemler { get; private set; }

        public Siparis(int tedarikciId)
        {
            if (tedarikciId <= 0) throw new EczaneException("Sipariş için tedarikçi seçilmelidir.");
            TedarikciId = tedarikciId;
            Kalemler = new List<SiparisKalemi>();
        }

        /// <summary>Aynı ilaç yeniden eklenirse yeni bir satır açılmaz, adet ve fiyat güncellenir.</summary>
        public void KalemEkle(SiparisKalemi k)
        {
            Kalemler.RemoveAll(delegate(SiparisKalemi x) { return x.IlacId == k.IlacId; });
            Kalemler.Add(k);
        }

        public Fiyat Toplam
        {
            get
            {
                Fiyat t = new Fiyat(0);
                foreach (SiparisKalemi k in Kalemler) t = t + k.Tutar;
                return t;
            }
        }
    }
}
