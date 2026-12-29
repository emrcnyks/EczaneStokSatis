# Emir Eczanesi — Stok ve Satış Sistemi

C# Windows Forms ve SQLite ile yazılmış, ilaç stoğunu, son kullanma tarihlerini ve reçeteli/reçetesiz satışları yöneten uygulama.

## Özellikler

- **Ana sayfa:** bugünkü ciro ve kâr, satış sayısı, kritik stok, yaklaşan SKT, bekleyen sipariş kartları; son 14 günün ciro grafiği.
- **Satış:** barkod/ad/etken maddeyle arama, reçete kontrolü, SGK ve kampanya indirimi, nakit/kart, fiş önizleme ve yazdırma.
- **Satış geçmişi:** tarih aralığına göre liste, satış ayrıntısı, fişi yeniden yazdırma, iade (stok geri girer, reçete yeniden açılır).
- **Siparişler:** tedarikçiye sipariş, kritik stok önerisi, mal kabul (stok ve alış fiyatı güncellenir), iptal.
- **Raporlar:** dönem özeti (ciro, SGK payı, kâr, grafik), en çok satılanlar, kullanıcıya göre, tür ve ödeme kırılımı, günlük satış, SKT, kritik stok, stok değeri, stok hareketleri. Her rapor Excel için CSV'ye aktarılır.
- **Kayıtlar:** ilaç (alış ve satış fiyatı), reçete, hasta (arama), tedarikçi.
- **Kullanıcılar:** yönetici kullanıcı ekler, şifre sıfırlar, siler; herkes kendi şifresini değiştirebilir. Oturum kapatıp başka kullanıcıyla girilebilir.
- **Telefon okuyucu:** telefonun kamerası barkod ve karekod (GS1 DataMatrix/QR) okuyucu olur; telefona uygulama kurulmaz. Ekrandaki QR okutulur, okunan kutu Satış sayfasında sepete eklenir, İlaçlar sayfasında seçilir. Karekoddaki SKT geçmişse kutu reddedilir.
- **Telefonla giriş (QR):** giriş ekranında **Telefonla gir (QR)** seçilir, kod telefonla okutulur ve telefonda onaylanır. Telefon ilk seferde şifreyle eşleşir. Kod 2 dakika geçerli ve tek kullanımlıktır; şifre değişince eşleşme kalkar.
- **Kısayollar:** F1–F9 menüdeki sayfaları açar.

## Çalıştırma (Windows 10/11, 64 bit)

1. `derle.bat` dosyasına çift tıklayın. Windows ile gelen C# derleyicisi kullanılır.
2. `bin\EczaneStokSatis.exe` dosyasını açın.

Visual Studio ile: `EczaneStokSatis.csproj` dosyasını açıp çalıştırın (".NET masaüstü geliştirme" bileşeni gerekir).

İlk açılışta `bin\veri\eczane.db` örnek veriyle oluşturulur: 60 ilaç, 25 hasta, 5 tedarikçi, açık reçeteler (R-1001, R-1002, R-1004 … R-1008), 90 günlük satış geçmişi ve siparişler. Baştan başlamak için `bin\veri` klasörünü silin.

Önceki sürümle oluşturulmuş bir veritabanı açılırsa yeni sütun ve tablolar otomatik eklenir, mevcut veri silinmez (ancak satış geçmişi gibi zengin örnek veri eklenmez).

| Kullanıcı | Şifre | Rol |
|---|---|---|
| `yonetici` | `1234` | Yönetici |
| `eczaci` | `1234` | Eczacı |
| `kalfa` | `1234` | Kalfa |

### Telefon okuyucu

1. Telefon ve bilgisayar aynı Wi-Fi ağında olmalı.
2. Satış veya İlaçlar sayfasında **Telefonla okut**'a (ya da soldaki **Telefon okuyucu**'ya) basın, ekrandaki QR'ı telefonun kamerasıyla okutun.
3. Telefon "Bağlantınız gizli değil" derse Gelişmiş → Devam et deyin (sertifika bu bilgisayarda üretilir) ve kamera iznini verin.
4. Windows Güvenlik Duvarı sorarsa yalnızca **Özel ağlar** için izin verin.

Adresteki rastgele jeton her açılışta değişir; ağdaki başka cihazlar kod gönderemez. Deneme için İlaçlar sayfasındaki **Örnek karekod göster** ekrana bir karekod çizer.

Bunlar yalnızca deneme hesaplarıdır. Örnek kişiler, barkodlar ve fiyatlar uydurmadır.

## Testler

`bin\Testler.exe` 33 maddelik test senaryosunu çalıştırır.

## Klasörler

| Klasör | İçerik |
|---|---|
| `src/Siniflar` | Ilac, ReceteliIlac, ReceteSizIlac, Recete, Hasta, Satis, Siparis, Tedarikci, Fiyat, Stok |
| `src/Veri` | VeriTabani, sorgular, satış/iade/sipariş akışı, raporlar, örnek veri üretimi |
| `src/Formlar` | Windows Forms ekranları |
| `veritabani` | SQL scriptleri ve veritabanı yedeği |
| `testler` | 33 test |
| `belgeler` | Analiz, haftalık plan, rapor, test senaryosu, demo |

Haftalık planın durumu: [belgeler/HAFTALIK_PLAN.md](belgeler/HAFTALIK_PLAN.md)
