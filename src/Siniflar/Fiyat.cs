using System;
using System.Globalization;

namespace EczaneStokSatis
{
    /// <summary>Para değeri. Yuvarlama hatası olmaması için kuruş olarak saklanır.</summary>
    public sealed class Fiyat
    {
        public long Kurus { get; private set; }

        public Fiyat(long kurus)
        {
            if (kurus < 0) throw new EczaneException("Fiyat negatif olamaz.");
            Kurus = kurus;
        }

        public static Fiyat TldenOlustur(decimal tl)
        {
            return new Fiyat((long)Math.Round(tl * 100m, MidpointRounding.AwayFromZero));
        }

        public decimal Tl { get { return Kurus / 100m; } }

        /// <summary>Yüzde indirim uygulanmış yeni fiyat döndürür.</summary>
        public Fiyat Indir(int yuzde)
        {
            if (yuzde < 0 || yuzde > 100) throw new EczaneException("İndirim 0-100 arasında olmalıdır.");
            return new Fiyat((long)Math.Round(Kurus * (100 - yuzde) / 100m, MidpointRounding.AwayFromZero));
        }

        public static Fiyat operator +(Fiyat a, Fiyat b) { return new Fiyat(a.Kurus + b.Kurus); }
        public static Fiyat operator -(Fiyat a, Fiyat b) { return new Fiyat(a.Kurus - b.Kurus); }
        public static Fiyat operator *(Fiyat a, int adet) { return new Fiyat(a.Kurus * adet); }
        public static bool operator <(Fiyat a, Fiyat b) { return a.Kurus < b.Kurus; }
        public static bool operator >(Fiyat a, Fiyat b) { return a.Kurus > b.Kurus; }

        public static bool operator ==(Fiyat a, Fiyat b)
        {
            if (ReferenceEquals(a, b)) return true;
            if (ReferenceEquals(a, null) || ReferenceEquals(b, null)) return false;
            return a.Kurus == b.Kurus;
        }
        public static bool operator !=(Fiyat a, Fiyat b) { return !(a == b); }

        public override bool Equals(object o) { return this == (o as Fiyat); }
        public override int GetHashCode() { return Kurus.GetHashCode(); }
        public override string ToString() { return Tl.ToString("N2", CultureInfo.GetCultureInfo("tr-TR")) + " TL"; }
    }
}
