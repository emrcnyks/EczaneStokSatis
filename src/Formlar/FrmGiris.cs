using System;
using System.Drawing;
using System.Windows.Forms;

namespace EczaneStokSatis
{
    internal class FrmGiris : Form
    {
        private readonly TextBox ad = new TextBox(), sifre = new TextBox();
        public Kullanici Giren { get; private set; }

        public FrmGiris(EczaneServisi servis)
        {
            Text = "Eczane Stok ve Satış - Giriş";
            ClientSize = new Size(360, 170);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9.5f);
            sifre.UseSystemPasswordChar = true;
            Button giris = Arayuz.Dugme("Giriş yap", delegate
            {
                Giren = servis.GirisYap(ad.Text, sifre.Text);
                DialogResult = DialogResult.OK;
            });
            AcceptButton = giris;
            FlowLayoutPanel f = new FlowLayoutPanel();
            f.Controls.Add(giris);
            Controls.Add(Arayuz.Alanlar("Kullanıcı adı", ad, "Şifre", sifre, "", f));
        }
    }
}
