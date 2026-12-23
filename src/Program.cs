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
                using (VeriTabani vt = new VeriTabani(Path.Combine(veri, "eczane.db")))
                {
                    EczaneServisi s = new EczaneServisi(vt);
                    using (FrmGiris g = new FrmGiris(s))
                    {
                        if (g.ShowDialog() != DialogResult.OK) return;
                        Application.Run(new FrmAna(s, g.Giren, Path.Combine(veri, "islem_log.txt")));
                    }
                }
            });
        }
    }
}
