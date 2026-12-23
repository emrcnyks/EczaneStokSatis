using System;
using System.Collections.Generic;

namespace EczaneStokSatis
{
    public class Recete
    {
        /// <summary>Projede kabul edilen reçete geçerlilik süresi (gün).</summary>
        public const int GecerlilikGunu = 10;

        public int Id { get; set; }
        public string ReceteNo { get; private set; }
        public Hasta Hasta { get; private set; }
        public string Doktor { get; private set; }
        public DateTime Tarih { get; private set; }
        public bool Kullanildi { get; set; }

        /// <summary>İlaç Id -> yazılan kutu adedi.</summary>
        public Dictionary<int, int> Ilaclar { get; private set; }

        public Recete(string receteNo, Hasta hasta, string doktor, DateTime tarih)
        {
            if (string.IsNullOrWhiteSpace(receteNo)) throw new EczaneException("Reçete no boş olamaz.");
            if (hasta == null) throw new EczaneException("Reçete için hasta seçilmelidir.");
            if (string.IsNullOrWhiteSpace(doktor)) throw new EczaneException("Doktor adı boş olamaz.");
            if (tarih.Date > DateTime.Today) throw new EczaneException("Reçete tarihi ileri bir tarih olamaz.");
            ReceteNo = receteNo.Trim();
            Hasta = hasta;
            Doktor = doktor.Trim();
            Tarih = tarih.Date;
            Ilaclar = new Dictionary<int, int>();
        }

        public void IlacEkle(int ilacId, int adet)
        {
            if (adet <= 0) throw new EczaneException("Adet sıfırdan büyük olmalıdır.");
            int onceki;
            Ilaclar.TryGetValue(ilacId, out onceki);
            Ilaclar[ilacId] = onceki + adet;
        }

        public bool GecerliMi()
        {
            return !Kullanildi && (DateTime.Today - Tarih).Days <= GecerlilikGunu;
        }
    }
}
