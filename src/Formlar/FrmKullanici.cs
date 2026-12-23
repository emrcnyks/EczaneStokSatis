using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace EczaneStokSatis
{
    /// <summary>Yönetici için kullanıcı ekleme, şifre sıfırlama ve silme.</summary>
    internal class FrmKullanici : SayfaFormu
    {
        private static readonly string[] Roller = { "Yonetici", "Eczaci", "Kalfa" };
        private readonly DataGridView tablo = Arayuz.Tablo();
        private readonly TextBox ad = new TextBox(), sifre = new TextBox();
        private readonly ComboBox rol = Arayuz.Liste();

        public FrmKullanici(EczaneServisi s, Kullanici k) : base(s, k, "Kullanıcılar")
        {
            sifre.UseSystemPasswordChar = true;
            foreach (string r in Roller) rol.Items.Add(Kullanici.RolGoster(r));
            rol.SelectedIndex = 2;

            FlowLayoutPanel d = new FlowLayoutPanel();
            d.Controls.Add(Arayuz.Dugme("Kullanıcı ekle", delegate
            {
                Servis.KullaniciEkle(ad.Text, sifre.Text, Roller[rol.SelectedIndex], Kullanici);
                ad.Text = sifre.Text = "";
                Yenile();
            }));
            d.Controls.Add(Arayuz.IkinciDugme("Şifreyi sıfırla", delegate
            {
                DataRow r = Arayuz.Secili(tablo);
                if (!Arayuz.Sor((string)r["KullaniciAdi"] + " kullanıcısının şifresi, \"Şifre\" kutusundaki değer yapılsın mı?")) return;
                Servis.SifreSifirla(EczaneServisi.Sayi(r["Id"]), sifre.Text, Kullanici);
                sifre.Text = "";
                Arayuz.Bilgi("Şifre değiştirildi.");
            }));
            d.Controls.Add(Arayuz.TehlikeDugme("Sil", delegate
            {
                DataRow r = Arayuz.Secili(tablo);
                if (!Arayuz.Sor((string)r["KullaniciAdi"] + " silinsin mi?")) return;
                Servis.KullaniciSil(EczaneServisi.Sayi(r["Id"]), Kullanici);
                Yenile();
            }));

            Label not = Arayuz.Yazi("Yönetici: her şey.  Eczacı: kayıt, sipariş, iade.\nKalfa: satış, arama, hasta kaydı, raporlar.\n" +
                                    "Satış veya sipariş kaydı olan kullanıcı silinemez.");
            not.ForeColor = Arayuz.Soluk;
            not.AutoSize = false;
            not.Size = new Size(300, 76);
            not.Font = new Font("Segoe UI", 8.75f);
            FlowLayoutPanel notKutu = new FlowLayoutPanel();
            notKutu.Controls.Add(not);

            Controls.Add(tablo);
            SagPanel(Arayuz.Alanlar("Kullanıcı adı", ad, "Şifre", sifre, "Rol", rol, "", d, "", notKutu), 430, "Kullanıcı bilgileri");
            Load += delegate { Arayuz.Dene(Yenile); };
        }

        private void Yenile()
        {
            DataTable t = Servis.Kullanicilar();
            t.Columns.Add("RolAdi", typeof(string));
            foreach (DataRow r in t.Rows) r["RolAdi"] = Kullanici.RolGoster((string)r["Rol"]);
            tablo.DataSource = t;
            Arayuz.Gizle(tablo, "Id", "Rol");
            Arayuz.Basliklar(tablo, "KullaniciAdi", "Kullanıcı adı", "RolAdi", "Rol", "SatisSayisi", "Satış sayısı");
        }
    }

    /// <summary>Oturumdaki kullanıcının kendi şifresini değiştirmesi.</summary>
    internal class FrmSifre : Form
    {
        public FrmSifre(EczaneServisi s, Kullanici k)
        {
            Text = "Şifremi değiştir";
            ClientSize = new Size(420, 230);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Font = Arayuz.YaziTipi;
            BackColor = Color.White;

            TextBox mevcut = new TextBox(), yeni = new TextBox(), tekrar = new TextBox();
            foreach (TextBox t in new TextBox[] { mevcut, yeni, tekrar }) t.UseSystemPasswordChar = true;
            FlowLayoutPanel d = new FlowLayoutPanel();
            Button kaydet = Arayuz.Dugme("Kaydet", delegate
            {
                if (yeni.Text != tekrar.Text) throw new EczaneException("Yeni şifreler aynı değil.");
                s.KendiSifreniDegistir(k, mevcut.Text, yeni.Text);
                Arayuz.Bilgi("Şifreniz değiştirildi.");
                DialogResult = DialogResult.OK;
            });
            d.Controls.Add(kaydet);
            d.Controls.Add(Arayuz.IkinciDugme("Vazgeç", delegate { DialogResult = DialogResult.Cancel; }));
            AcceptButton = kaydet;
            Controls.Add(Arayuz.Alanlar("Mevcut şifre", mevcut, "Yeni şifre", yeni, "Yeni şifre (tekrar)", tekrar, "", d));
        }
    }
}
