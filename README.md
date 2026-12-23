# Eczane Stok ve Satış Sistemi

C# Windows Forms ve SQLite ile yazılmış, ilaç stoğunu, son kullanma tarihlerini ve reçeteli/reçetesiz satışları yöneten uygulama.

## Çalıştırma (Windows 10/11, 64 bit)

1. `derle.bat` dosyasına çift tıklayın. Windows ile gelen C# derleyicisi kullanılır.
2. `bin\EczaneStokSatis.exe` dosyasını açın.

Visual Studio ile: `EczaneStokSatis.csproj` dosyasını açıp çalıştırın (".NET masaüstü geliştirme" bileşeni gerekir).

İlk açılışta `bin\veri\eczane.db` örnek veriyle oluşturulur. Baştan başlamak için `bin\veri` klasörünü silin.

| Kullanıcı | Şifre | Rol |
|---|---|---|
| `yonetici` | `1234` | Yönetici |
| `eczaci` | `1234` | Eczacı |
| `kalfa` | `1234` | Kalfa |

Bunlar yalnızca deneme hesaplarıdır. Örnek kişiler, barkodlar ve fiyatlar uydurmadır.

## Testler

`bin\Testler.exe` 20 maddelik test senaryosunu çalıştırır.

## Klasörler

| Klasör | İçerik |
|---|---|
| `src/Siniflar` | Ilac, ReceteliIlac, ReceteSizIlac, Recete, Hasta, Satis, Tedarikci, Fiyat, Stok |
| `src/Veri` | VeriTabani, sorgular ve satış akışı |
| `src/Formlar` | Windows Forms ekranları |
| `veritabani` | SQL scriptleri ve veritabanı yedeği |
| `testler` | 20 test |
| `belgeler` | Analiz, haftalık plan, rapor, test senaryosu, demo |

Haftalık planın durumu: [belgeler/HAFTALIK_PLAN.md](belgeler/HAFTALIK_PLAN.md)
