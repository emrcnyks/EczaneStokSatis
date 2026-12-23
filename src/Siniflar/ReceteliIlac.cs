namespace EczaneStokSatis
{
    /// <summary>Geçerli reçete olmadan satılamayan, SGK indirimi uygulanan ilaç.</summary>
    public class ReceteliIlac : Ilac
    {
        /// <summary>Satışta kullanılan reçete. Satış ekranında atanır.</summary>
        public Recete Recete { get; set; }

        public ReceteliIlac(string barkod, string ad, string etkenMadde, Fiyat fiyat,
                            Stok stok, int kritikStok, System.DateTime sonKullanma)
            : base(barkod, ad, etkenMadde, fiyat, stok, kritikStok, sonKullanma) { }

        /// <summary>Basitleştirilmiş SGK modeli: çalışan %80, emekli %90 indirim.</summary>
        public static int SgkIndirimYuzdesi(SgkTuru tur)
        {
            switch (tur)
            {
                case SgkTuru.Calisan: return 80;
                case SgkTuru.Emekli: return 90;
                default: return 0;
            }
        }

        public override Fiyat SatisFiyatiHesapla()
        {
            if (Recete == null) return ListeFiyati;
            return ListeFiyati.Indir(SgkIndirimYuzdesi(Recete.Hasta.SgkTuru));
        }

        public override void SatisKontrol()
        {
            base.SatisKontrol();
            if (Recete == null)
                throw new ReceteGerekliException(Ad + " reçetesiz satılamaz.");
            if (!Recete.GecerliMi())
                throw new ReceteGerekliException(Recete.ReceteNo + " numaralı reçete kullanılmış veya süresi dolmuş.");
            int yazilan;
            if (!Recete.Ilaclar.TryGetValue(Id, out yazilan))
                throw new ReceteGerekliException(Ad + " bu reçetede yazılı değil.");
            if (SepetAdedi > yazilan)
                throw new ReceteGerekliException(Ad + " için reçetede en fazla " + yazilan + " kutu yazılı.");
        }
    }
}
