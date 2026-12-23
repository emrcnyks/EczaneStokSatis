namespace EczaneStokSatis
{
    public class Tedarikci
    {
        public int Id { get; set; }
        public string Ad { get; private set; }
        public string Telefon { get; private set; }
        public string Adres { get; private set; }

        public Tedarikci(string ad, string telefon, string adres)
        {
            if (string.IsNullOrWhiteSpace(ad)) throw new EczaneException("Tedarikçi adı boş olamaz.");
            Ad = ad.Trim();
            Telefon = (telefon ?? "").Trim();
            Adres = (adres ?? "").Trim();
        }
    }
}
