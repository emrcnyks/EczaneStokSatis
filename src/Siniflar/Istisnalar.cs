using System;

namespace EczaneStokSatis
{
    /// <summary>Kullanıcıya gösterilecek tüm iş kuralı hatalarının tabanı.</summary>
    public class EczaneException : Exception
    {
        public EczaneException(string mesaj) : base(mesaj) { }
    }

    /// <summary>Son kullanma tarihi geçmiş ilaç nesnesi oluşturulmak istendiğinde fırlatılır.</summary>
    public class SktGecmisException : EczaneException
    {
        public DateTime SonKullanma { get; private set; }

        public SktGecmisException(string ilacAdi, DateTime sonKullanma)
            : base(ilacAdi + " ilacının son kullanma tarihi geçmiş (" + sonKullanma.ToString("dd.MM.yyyy") + ").")
        {
            SonKullanma = sonKullanma;
        }
    }

    public class StokYetersizException : EczaneException
    {
        public StokYetersizException(int mevcut, int istenen)
            : base("Stok yetersiz: mevcut " + mevcut + ", istenen " + istenen + ".") { }
    }

    public class ReceteGerekliException : EczaneException
    {
        public ReceteGerekliException(string mesaj) : base(mesaj) { }
    }
}
