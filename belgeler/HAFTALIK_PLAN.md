# Haftalık plan ve karşılıkları

Commit'ler plandaki haftalara göre ayrılmıştır; tarihleri gerçek yükleme tarihidir.

## Hafta 1 – Analiz ve veritabanı tasarımı
- [x] Roller ve akış → `belgeler/01_analiz.md`
- [x] Sınıf diyagramı → `belgeler/sinif_diyagrami.png`
- [x] ER diyagramı → `belgeler/er_diyagrami.png`
- [x] SQL scripti, 20 ilaç, 5 hasta → `veritabani/01_tablolar.sql`, `02_ornek_veri.sql`
- [x] Çözüm iskeleti → `EczaneStokSatis.csproj`, `derle.bat`

## Hafta 2 – Sınıflar, kurucular ve veri erişimi
- [x] `VeriTabani` ve parametreli sorgular → `src/Veri/VeriTabani.cs`
- [x] `Hasta` aşırı yüklenmiş kurucuları → `src/Siniflar/Hasta.cs`
- [x] İlaç yönetim formu (DataGridView) → `src/Formlar/FrmIlac.cs`
- [x] Tedarikçi kayıt formu → `src/Formlar/FrmTedarikci.cs`

## Hafta 3 – Kalıtım ve çok şekillilik
- [x] `virtual SatisFiyatiHesapla()` ve `virtual SatisKontrol()` → `src/Siniflar/Ilac.cs`
- [x] `ReceteliIlac` (reçete zorunlu, SGK indirimi), `ReceteSizIlac` (kampanya)
- [x] Kurucuda `SktGecmisException` → `src/Siniflar/Ilac.cs`
- [x] Satış formu, `List<Ilac>` ile fiyat hesabı → `src/Formlar/FrmSatis.cs`, `Satis.ToplamHesapla`

## Hafta 4 – Operatörler ve kaynak temizliği
- [x] `Fiyat` ve `Stok` içinde `+ - < > == !=`; giriş `Stok + Stok`, çıkış `Stok - Stok`
- [x] `IDisposable` ve yıkıcı ile işlem logu → `src/Siniflar/Satis.cs`
- [x] Reçete kayıt ekranı → `src/Formlar/FrmRecete.cs`
- [x] Otomatik stok düşme ve kritik stok uyarısı → `EczaneServisi.SatisYap`

## Hafta 5 – İş kuralları ve raporlar
- [x] 30 günlük SKT raporu, kırmızı/sarı → `src/Formlar/FrmRapor.cs`
- [x] Günlük satış, en çok satılan ve kritik stok raporları
- [x] Ad, barkod ve etken maddeye göre arama → `EczaneServisi.IlacAra`
- [x] Reçetesiz satış ve negatif adet engeli

## Hafta 6 – Test, rapor ve sunum
- [x] 20 maddelik test senaryosu → `testler/TestProgrami.cs`, `belgeler/TEST_SENARYOSU.md`
- [x] Kod temizliği ve açıklama satırları
- [x] Rapor → `belgeler/RAPOR.md`
- [x] Veritabanı yedeği → `veritabani/yedek/eczane_yedek.db`
- [ ] 5–7 dakikalık demo → akışı `belgeler/DEMO.md` içinde, sunumu öğrenci yapacak
