using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace EczaneStokSatis
{
    /// <summary>Telefondan gelen kodun işlenme sonucu; telefona geri gönderilir.</summary>
    internal class KodSonucu
    {
        public bool Tamam;
        public string Mesaj;
        public string Veri;          // yalnızca telefonla girişte: yeni eşleşme anahtarı
        public KodSonucu(bool tamam, string mesaj) { Tamam = tamam; Mesaj = mesaj; }
    }

    /// <summary>
    /// Telefonu barkod/karekod okuyucu olarak kullanmak için yerel ağda çalışan küçük bir HTTPS sunucusu.
    /// Telefonun tarayıcısı kamerayı yalnızca https sayfalarda açtığı için bu bilgisayarda kendinden imzalı
    /// bir sertifika üretilir. Adresteki rastgele jeton, ağdaki başka cihazların kod göndermesini engeller.
    /// </summary>
    internal sealed class TelefonSunucusu : IDisposable
    {
        private readonly TcpListener dinleyici;
        private readonly X509Certificate2 sertifika;
        private readonly Control arayuz;
        private readonly Func<string, KodSonucu> isleyici;
        private readonly string sayfa;
        private volatile string jeton;
        private volatile bool kapandi;

        public string Adres { get; private set; }
        public int Port { get; private set; }
        public List<string> DigerAdresler { get; private set; }

        /// <param name="arayuz">Kodlar bu kontrolün iş parçacığında işlenir.</param>
        /// <param name="isleyici">Okunan ham kodu işleyip sonucu döndürür.</param>
        /// <param name="sayfa">Telefonda açılacak sayfa; verilmezse kod okuyucu.</param>
        public TelefonSunucusu(string sertifikaDosyasi, Control arayuz, Func<string, KodSonucu> isleyici, string sayfa = null)
        {
            this.sayfa = sayfa ?? TelefonSayfasi.Html;
            this.arayuz = arayuz;
            this.isleyici = isleyici;
            sertifika = SertifikaYukle(sertifikaDosyasi);
            jeton = JetonUret();

            for (int p = 8443; p < 8453 && dinleyici == null; p++)
            {
                try
                {
                    TcpListener d = new TcpListener(IPAddress.Any, p);
                    d.Start();
                    dinleyici = d;
                    Port = p;
                }
                catch (SocketException) { }
            }
            if (dinleyici == null) throw new EczaneException("Telefon okuyucu için boş port bulunamadı (8443-8452).");

            List<IPAddress> ipler = YerelAdresler();
            if (ipler.Count == 0)
            {
                dinleyici.Stop();
                throw new EczaneException("Bu bilgisayar bir ağa (Wi-Fi veya kablo) bağlı görünmüyor.");
            }
            Adres = AdresYap(ipler[0]);
            DigerAdresler = new List<string>();
            for (int i = 1; i < ipler.Count; i++) DigerAdresler.Add(AdresYap(ipler[i]));

            Thread t = new Thread(Dinle);
            t.IsBackground = true;
            t.Name = "Telefon okuyucu";
            t.Start();
        }

        private static string JetonUret()
        {
            byte[] rastgele = new byte[8];
            using (RandomNumberGenerator r = RandomNumberGenerator.Create()) r.GetBytes(rastgele);
            return BitConverter.ToString(rastgele).Replace("-", "").ToLowerInvariant();
        }

        /// <summary>Adresi değiştirir; önceki QR kod o anda geçersiz olur.</summary>
        public void JetonYenile()
        {
            string eski = jeton;
            jeton = JetonUret();
            Adres = Adres.Replace(eski, jeton);
        }

        private string AdresYap(IPAddress ip) { return "https://" + ip + ":" + Port + "/t/" + jeton + "/"; }

        /// <summary>Ağ geçidi olan, sanal olmayan arayüzlerin IPv4 adresleri; Wi-Fi ve Ethernet önce.</summary>
        private static List<IPAddress> YerelAdresler()
        {
            List<IPAddress> once = new List<IPAddress>(), sonra = new List<IPAddress>();
            foreach (NetworkInterface a in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (a.OperationalStatus != OperationalStatus.Up || a.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                    a.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
                IPInterfaceProperties o = a.GetIPProperties();
                bool gecit = false;
                foreach (GatewayIPAddressInformation g in o.GatewayAddresses)
                    if (g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any)) gecit = true;
                if (!gecit) continue;
                string tanim = (a.Description + " " + a.Name).ToLowerInvariant();
                bool sanal = tanim.Contains("virtual") || tanim.Contains("hyper-v") || tanim.Contains("vmware") ||
                             tanim.Contains("virtualbox") || tanim.Contains("vpn") || tanim.Contains("wsl");
                foreach (UnicastIPAddressInformation u in o.UnicastAddresses)
                    if (u.Address.AddressFamily == AddressFamily.InterNetwork)
                        (sanal ? sonra : once).Add(u.Address);
            }
            once.AddRange(sonra);
            return once;
        }

        /// <summary>Kendinden imzalı sertifikayı dosyadan yükler; yoksa veya süresi dolduysa üretir.</summary>
        private static X509Certificate2 SertifikaYukle(string dosya)
        {
            const string sifre = "eczane-telefon";
            if (File.Exists(dosya))
            {
                try
                {
                    X509Certificate2 c = new X509Certificate2(File.ReadAllBytes(dosya), sifre, X509KeyStorageFlags.UserKeySet);
                    if (c.HasPrivateKey && c.NotAfter > DateTime.Now.AddDays(7)) return c;
                }
                catch (CryptographicException) { }
            }
            using (RSA rsa = RSA.Create(2048))
            {
                CertificateRequest istek = new CertificateRequest("CN=Eczane Stok ve Satis - Telefon okuyucu", rsa,
                    HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
                istek.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(
                    new OidCollection { new Oid("1.3.6.1.5.5.7.3.1") }, false));       // sunucu kimlik doğrulaması
                using (X509Certificate2 c = istek.CreateSelfSigned(DateTimeOffset.Now.AddDays(-1), DateTimeOffset.Now.AddYears(3)))
                {
                    byte[] pfx = c.Export(X509ContentType.Pfx, sifre);
                    Directory.CreateDirectory(Path.GetDirectoryName(dosya));
                    File.WriteAllBytes(dosya, pfx);
                    return new X509Certificate2(pfx, sifre, X509KeyStorageFlags.UserKeySet);
                }
            }
        }

        private void Dinle()
        {
            while (!kapandi)
            {
                TcpClient istemci;
                try { istemci = dinleyici.AcceptTcpClient(); }
                catch (SocketException) { return; }
                catch (ObjectDisposedException) { return; }
                ThreadPool.QueueUserWorkItem(delegate { Isle(istemci); });
            }
        }

        private void Isle(TcpClient istemci)
        {
            try
            {
                using (istemci)
                using (SslStream ssl = new SslStream(istemci.GetStream(), false))
                {
                    istemci.ReceiveTimeout = istemci.SendTimeout = 15000;
                    ssl.AuthenticateAsServer(sertifika, false, SslProtocols.Tls12, false);   // telefon tarayıcılarının hepsi TLS 1.2 destekler
                    string yontem, yol;
                    byte[] govde;
                    if (!IstekOku(ssl, out yontem, out yol, out govde)) return;
                    Yanitla(ssl, yontem, yol, govde);
                }
            }
            catch (IOException) { }                    // tarayıcının yarım bıraktığı bağlantılar
            catch (AuthenticationException) { }        // sertifika uyarısı kabul edilmeden kapatılan bağlantılar
            catch (ObjectDisposedException) { }
            catch (SocketException) { }
            catch (Exception) { }                      // tek bir bozuk bağlantı programı asla kapatmamalı
        }

        private static bool IstekOku(Stream s, out string yontem, out string yol, out byte[] govde)
        {
            yontem = yol = null;
            govde = new byte[0];
            List<byte> baslik = new List<byte>();
            while (true)
            {
                int b = s.ReadByte();
                if (b < 0) return false;
                baslik.Add((byte)b);
                int n = baslik.Count;
                if (n >= 4 && baslik[n - 4] == 13 && baslik[n - 3] == 10 && baslik[n - 2] == 13 && baslik[n - 1] == 10) break;
                if (n > 16384) return false;
            }
            string[] satirlar = Encoding.ASCII.GetString(baslik.ToArray()).Split(new[] { "\r\n" }, StringSplitOptions.None);
            string[] ilk = satirlar[0].Split(' ');
            if (ilk.Length < 2) return false;
            yontem = ilk[0];
            yol = ilk[1];
            int uzunluk = 0;
            foreach (string satir in satirlar)
                if (satir.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase))
                    int.TryParse(satir.Substring(15).Trim(), out uzunluk);
            if (uzunluk < 0 || uzunluk > 8192) return false;
            govde = new byte[uzunluk];
            for (int okunan = 0; okunan < uzunluk; )
            {
                int k = s.Read(govde, okunan, uzunluk - okunan);
                if (k <= 0) return false;
                okunan += k;
            }
            return true;
        }

        private void Yanitla(Stream s, string yontem, string yol, byte[] govde)
        {
            string kok = "/t/" + jeton;
            if (yol == kok) { Yaz(s, "301 Moved Permanently", "text/plain", "", "Location: " + kok + "/\r\n"); return; }
            if (yontem == "GET" && yol == kok + "/") { Yaz(s, "200 OK", "text/html; charset=utf-8", sayfa); return; }
            if (yontem == "POST" && yol == kok + "/kod")
            {
                KodSonucu sonuc;
                try
                {
                    string kod = Encoding.UTF8.GetString(govde);
                    sonuc = (KodSonucu)arayuz.Invoke(isleyici, kod);
                }
                catch (Exception e) { sonuc = new KodSonucu(false, "Bilgisayar kodu işleyemedi: " + e.Message); }
                Yaz(s, "200 OK", "application/json; charset=utf-8",
                    "{\"ok\":" + (sonuc.Tamam ? "true" : "false") + ",\"mesaj\":\"" + Json(sonuc.Mesaj) + "\"" +
                    (sonuc.Veri == null ? "" : ",\"veri\":\"" + Json(sonuc.Veri) + "\"") + "}");
                return;
            }
            if (yol.StartsWith("/t/"))
            {
                Yaz(s, "403 Forbidden", "text/plain; charset=utf-8", "Bu bağlantı eski. Bilgisayardaki yeni QR kodu okutun.");
                return;
            }
            Yaz(s, "404 Not Found", "text/plain; charset=utf-8", "Bulunamadı");
        }

        private static void Yaz(Stream s, string durum, string tur, string icerik, string ekBaslik = "")
        {
            byte[] g = Encoding.UTF8.GetBytes(icerik);
            byte[] b = Encoding.ASCII.GetBytes("HTTP/1.1 " + durum + "\r\nContent-Type: " + tur + "\r\nContent-Length: " + g.Length +
                "\r\nCache-Control: no-store\r\nConnection: close\r\n" + ekBaslik + "\r\n");
            s.Write(b, 0, b.Length);
            s.Write(g, 0, g.Length);
            s.Flush();
        }

        private static string Json(string s)
        {
            StringBuilder b = new StringBuilder();
            foreach (char c in s ?? "")
            {
                if (c == '"' || c == '\\') b.Append('\\').Append(c);
                else if (c < ' ') b.Append("\\u").Append(((int)c).ToString("x4"));
                else b.Append(c);
            }
            return b.ToString();
        }

        public void Dispose()
        {
            kapandi = true;
            try { dinleyici.Stop(); } catch (SocketException) { }
        }
    }
}
