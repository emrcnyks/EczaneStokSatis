using System;

namespace EczaneStokSatis
{
    /// <summary>Tüm ilaçların taban sınıfı. Ortak alanları ve ortak satış kurallarını taşır.</summary>
    public class Ilac
    {
        public int Id { get; set; }
        public string Barkod { get; private set; }
        public string Ad { get; private set; }
        public string EtkenMadde { get; private set; }
        public Fiyat ListeFiyati { get; private set; }
        public Stok Stok { get; private set; }
        public int KritikStok { get; private set; }
        public DateTime SonKullanma { get; private set; }

        /// <summary>Depodan alış fiyatı. Kâr raporunda kullanılır; kurucuda zorunlu değildir.</summary>
        public Fiyat AlisFiyati { get; set; }

        /// <summary>Satış sepetindeki adet.</summary>
        public int SepetAdedi { get; set; }

        public Ilac(string barkod, string ad, string etkenMadde, Fiyat listeFiyati,
                    Stok stok, int kritikStok, DateTime sonKullanma)
        {
            if (string.IsNullOrWhiteSpace(barkod)) throw new EczaneException("Barkod boş olamaz.");
            if (string.IsNullOrWhiteSpace(ad)) throw new EczaneException("İlaç adı boş olamaz.");
            if (string.IsNullOrWhiteSpace(etkenMadde)) throw new EczaneException("Etken madde boş olamaz.");
            if (kritikStok < 0) throw new EczaneException("Kritik stok negatif olamaz.");
            // Süresi geçmiş ilacın nesnesi hiç oluşmaz; bu yüzden sepete de giremez.
            if (sonKullanma.Date < DateTime.Today) throw new SktGecmisException(ad, sonKullanma);

            Barkod = barkod.Trim();
            Ad = ad.Trim();
            EtkenMadde = etkenMadde.Trim();
            ListeFiyati = listeFiyati;
            Stok = stok;
            KritikStok = kritikStok;
            SonKullanma = sonKullanma.Date;
            SepetAdedi = 1;
            AlisFiyati = new Fiyat(0);
        }

        /// <summary>Bir kutunun satış fiyatı. Türetilmiş sınıflar kendi indirimini uygular.</summary>
        public virtual Fiyat SatisFiyatiHesapla() { return ListeFiyati; }

        /// <summary>Satış mümkün değilse açıklayıcı bir istisna fırlatır.</summary>
        public virtual void SatisKontrol()
        {
            if (SepetAdedi <= 0) throw new EczaneException("Adet sıfırdan büyük olmalıdır.");
            Stok istenen = new Stok(SepetAdedi);
            if (Stok < istenen) throw new StokYetersizException(Stok.Miktar, SepetAdedi);
        }

        /// <summary>Stok - Stok işlemiyle çıkış yapar. Kritik seviyeye indiyse true döner.</summary>
        public bool StoktanDus()
        {
            Stok = Stok - new Stok(SepetAdedi);
            return !(Stok > new Stok(KritikStok));
        }
    }
}
