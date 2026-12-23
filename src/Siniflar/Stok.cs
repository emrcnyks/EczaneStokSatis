namespace EczaneStokSatis
{
    /// <summary>Stok miktarı. Giriş Stok + Stok, çıkış Stok - Stok ile yapılır; sonuç negatif olamaz.</summary>
    public sealed class Stok
    {
        public int Miktar { get; private set; }

        public Stok(int miktar)
        {
            if (miktar < 0) throw new EczaneException("Stok adedi negatif olamaz.");
            Miktar = miktar;
        }

        public static Stok operator +(Stok a, Stok b) { return new Stok(checked(a.Miktar + b.Miktar)); }

        public static Stok operator -(Stok a, Stok b)
        {
            if (a < b) throw new StokYetersizException(a.Miktar, b.Miktar);
            return new Stok(a.Miktar - b.Miktar);
        }

        public static bool operator <(Stok a, Stok b) { return a.Miktar < b.Miktar; }
        public static bool operator >(Stok a, Stok b) { return a.Miktar > b.Miktar; }

        public static bool operator ==(Stok a, Stok b)
        {
            if (ReferenceEquals(a, b)) return true;
            if (ReferenceEquals(a, null) || ReferenceEquals(b, null)) return false;
            return a.Miktar == b.Miktar;
        }
        public static bool operator !=(Stok a, Stok b) { return !(a == b); }

        public override bool Equals(object o) { return this == (o as Stok); }
        public override int GetHashCode() { return Miktar; }
        public override string ToString() { return Miktar.ToString(); }
    }
}
