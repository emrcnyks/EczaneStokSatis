using System;
using System.IO;
using System.Windows.Forms;

namespace EczaneStokSatis
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Arayuz.Dene(delegate
            {
                string veri = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "veri");
                using (VeriTabani vt = new VeriTabani(Path.Combine(veri, "eczane.db"), true))
                {
                    EczaneServisi s = new EczaneServisi(vt);
                    // "Oturumu kapat" seçilirse giriş ekranına dönülür.
                    while (true)
                    {
                        Kullanici k;
                        using (FrmGiris g = new FrmGiris(s, Path.Combine(veri, "telefon_sertifika.pfx")))
                        {
                            if (g.ShowDialog() != DialogResult.OK) return;
                            k = g.Giren;
                        }
                        using (FrmAna a = new FrmAna(s, k, Path.Combine(veri, "islem_log.txt")))
                        {
                            Application.Run(a);
                            if (!a.OturumKapatildi) return;
                        }
                    }
                }
            });
        }
    }
}
