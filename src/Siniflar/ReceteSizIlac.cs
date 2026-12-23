namespace EczaneStokSatis
{
    /// <summary>Reçetesiz satılabilen, kampanya indirimi uygulanabilen ilaç.</summary>
    public class ReceteSizIlac : Ilac
    {
        public int KampanyaYuzde { get; private set; }

        public ReceteSizIlac(string barkod, string ad, string etkenMadde, Fiyat fiyat,
                             Stok stok, int kritikStok, System.DateTime sonKullanma, int kampanyaYuzde)
            : base(barkod, ad, etkenMadde, fiyat, stok, kritikStok, sonKullanma)
        {
            if (kampanyaYuzde < 0 || kampanyaYuzde > 90)
                throw new EczaneException("Kampanya indirimi 0-90 arasında olmalıdır.");
            KampanyaYuzde = kampanyaYuzde;
        }

        public override Fiyat SatisFiyatiHesapla() { return ListeFiyati.Indir(KampanyaYuzde); }
    }
}
