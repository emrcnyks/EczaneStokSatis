# Eczane Stok ve Satış Sistemi – Proje raporu

**Öğrenci:** Emircan Yukuş

## 1. Amaç
İlaç stoğunu, son kullanma tarihlerini ve reçeteli/reçetesiz satışları yöneten bir masaüstü uygulaması. Roller ve satış akışı [01_analiz.md](01_analiz.md) içindedir.

## 2. Teknoloji
C# (.NET Framework 4.8), Windows Forms ve SQLite. SQLite için Windows ile gelen `winsqlite3.dll` kullanılır, ayrıca kurulum gerekmez.

## 3. ER diyagramı
![ER diyagramı](er_diyagrami.png)

## 4. Sınıf diyagramı
![Sınıf diyagramı](sinif_diyagrami.png)

## 5. OOP konu-sınıf tablosu

| Konu | Sınıf | Nasıl kullanıldı |
|---|---|---|
| Kapsülleme | `Fiyat`, `Stok`, `Ilac` | `private set`; değerler yalnızca doğrulanarak değişir |
| Aşırı yüklenmiş kurucu | `Hasta` | `Hasta(ad, tc)` ve `Hasta(ad, tc, telefon, sgkTuru)`, `this(...)` ile zincirli |
| Kalıtım | `ReceteliIlac`, `ReceteSizIlac` | `Ilac` tabanından türer, `base(...)` çağırır |
| Çok şekillilik | `Ilac`, `Satis` | `virtual/override`; `ToplamHesapla(List<Ilac>)` türü sormadan doğru fiyatı bulur |
| Operatör yükleme | `Fiyat`, `Stok` | `+ - < > == !=`; stok giriş ve çıkışı bu operatörlerle |
| Özel istisna | `SktGecmisException`, `StokYetersizException`, `ReceteGerekliException` | `EczaneException` tabanından türer |
| Yıkıcı ve `IDisposable` | `Satis`, `VeriTabani` | `using` bitince işlem logu yazılır, bağlantı kapanır |
| Koleksiyon | `Satis`, `Recete`, `Siparis` | `List<Ilac>`, `Dictionary<int, int>`, `List<SiparisKalemi>` |

## 6. İş kuralları
- Reçeteli ilaç yalnızca geçerli ve kullanılmamış reçeteyle, reçetede yazan adede kadar satılır.
- Reçete geçerliliği projede 10 gün, SGK indirimi çalışan için %80, emekli için %90 kabul edilmiştir. Gerçek mevzuatın basitleştirilmiş halidir.
- Süresi geçmiş ilacın nesnesi oluşturulamaz.
- Bir reçete tek satışta kapanır; reçetedeki ilaçlar sonraya bırakılamaz.
- Satış tek işlem içinde yapılır; hata olursa hiçbir kayıt değişmez.
- İade yalnızca eczacı veya yönetici tarafından, satıştan sonraki 30 gün içinde alınır; ilaçlar stoğa döner, reçete yeniden kullanılabilir olur. İade edilen satış raporlara girmez.
- Sipariş teslim alınınca kalemler stoğa girer ve ilacın alış fiyatı siparişteki fiyatla güncellenir.
- Kâr = hastadan alınan + SGK'nın ödediği pay − alış fiyatı. SGK payı, reçeteli ilacın liste fiyatı ile hastanın ödediği arasındaki farktır.
- Her stok değişikliği (satış, iade, stok girişi, sipariş teslimi) stok hareketlerine yazılır.

## 6.1 Ek geliştirmeler
Haftalık plan tamamlandıktan sonra eklenenler: ana sayfa (özet kartları, 14 günlük ciro grafiği), satış geçmişi, iade, fiş yazdırma, nakit/kart, tedarikçi siparişi ve mal kabul, stok hareketleri, kullanıcı yönetimi, dönem raporları ve CSV dışa aktarma, 90 günlük örnek satış verisi. Ayrıca telefon barkod/karekod okuyucu olarak kullanılabilir: program yerel ağda kendinden imzalı sertifikalı küçük bir HTTPS sunucusu açar, bağlantı adresini kendi yazdığımız QR kod üreticisiyle ekrana çizer; telefondan gelen GS1 karekodu çözülür (GTIN, seri, parti, SKT) ve SKT'si geçmiş kutu satışa alınmaz.

## 7. Ekran görüntüleri
Programın kullanımını gösteren video (87 saniye): [tanitim.mp4](tanitim.mp4). Aşağıdaki görüntüler aynı Windows 11 kaydından alınmıştır.

![Giriş](ekran_goruntuleri/ekran_giris.png)

Giriş: şifreyle veya telefondan QR kod okutarak

| | |
|---|---|
| ![Satış](ekran_goruntuleri/satis.png) Satış: SGK indirimi | ![Reçetesiz satış engeli](ekran_goruntuleri/recetesiz_satis_engeli.png) Reçetesiz satış engeli |
| ![Kritik stok](ekran_goruntuleri/kritik_stok_uyarisi.png) Kritik stok uyarısı | ![SKT engeli](ekran_goruntuleri/skt_gecmis_engeli.png) Süresi geçmiş ilaç engeli |
| ![İlaç yönetimi](ekran_goruntuleri/ilac_yonetimi.png) İlaç yönetimi | ![Reçete](ekran_goruntuleri/recete.png) Reçete kaydı |
| ![SKT raporu](ekran_goruntuleri/skt_raporu.png) 30 günlük SKT raporu | ![Günlük satış](ekran_goruntuleri/gunluk_satis.png) Günlük satış raporu |
| ![En çok satılan](ekran_goruntuleri/en_cok_satilan.png) En çok satılanlar | ![Tedarikçi](ekran_goruntuleri/tedarikci.png) Tedarikçi kaydı |

## 8. Test
33 senaryonun tamamı geçti: [TEST_SENARYOSU.md](TEST_SENARYOSU.md)

## 9. Kapsam dışı
KDV ayrımı, aynı ilacın farklı partileri (lot bazlı SKT) ve Medula/İTS bağlantısı yoktur.
