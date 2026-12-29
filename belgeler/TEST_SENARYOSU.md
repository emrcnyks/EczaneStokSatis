# Test senaryosu (33 madde)

Testler `testler/TestProgrami.cs` içindedir. Her biri geçici ve boş bir veritabanında çalışır.

| No | Senaryo | Sonuç |
|---|---|---|
| 01 | Kurulumda 20 ilaç, 5 hasta, 3 tedarikçi var | Geçti |
| 02 | Yanlış şifreyle giriş reddedilir | Geçti |
| 03 | Reçeteli ilaç reçetesiz satılamaz | Geçti |
| 04 | Geçerli reçeteyle satış yapılır, SGK indirimi uygulanır (142 TL -> 28,40 TL) | Geçti |
| 05 | Reçetede yazmayan ilaç satılamaz | Geçti |
| 06 | Reçetede yazandan fazla kutu satılamaz | Geçti |
| 07 | Süresi dolmuş reçete reddedilir | Geçti |
| 08 | Aynı reçete ikinci kez kullanılamaz | Geçti |
| 09 | Son kullanma tarihi geçmiş ilaç satılamaz | Geçti |
| 10 | Kurucu, süresi geçmiş ilacı reddeder; bugün dolan kabul edilir | Geçti |
| 11 | Stok yetersizse satış yapılmaz ve hiçbir kayıt değişmez | Geçti |
| 12 | Negatif ve sıfır adet engellenir | Geçti |
| 13 | Kampanya indirimi uygulanır (78,50 TL, %10 -> 70,65 TL) | Geçti |
| 14 | List&lt;Ilac> ile çok şekilli toplam doğru hesaplanır | Geçti |
| 15 | Fiyat ve Stok operatörleri doğru çalışır | Geçti |
| 16 | Kritik seviyeye inen ilaç için uyarı verilir | Geçti |
| 17 | Satış kapanınca Dispose işlem logu yazar | Geçti |
| 18 | 30 günlük SKT raporu doğru ilaçları getirir | Geçti |
| 19 | Ad, barkod ve etken maddeye göre arama (Türkçe harflerle) | Geçti |
| 20 | Hasta kurucuları ve TC doğrulaması | Geçti |
| 21 | İade: stok geri girer, reçete yeniden kullanılabilir, ikinci iade reddedilir | Geçti |
| 22 | Kalfa iade alamaz ve sipariş veremez | Geçti |
| 23 | Sipariş önerisi kritik stokları getirir; teslim alınınca stok ve alış fiyatı güncellenir | Geçti |
| 24 | Bekleyen sipariş iptal edilir, teslim alınmış sipariş iptal edilemez | Geçti |
| 25 | Kullanıcı yönetimi yetkileri ve şifre değiştirme | Geçti |
| 26 | Dönem raporu: ciro, SGK payı ve kâr (28,40 + 113,60 - 102,24 = 39,76 TL) | Geçti |
| 27 | Satış ve stok girişi stok hareketlerine yazılır | Geçti |
| 28 | Zengin örnek veri: 60 ilaç, 25 hasta, 5 tedarikçi, 90 günlük satış; TC'ler geçerli | Geçti |
| 29 | Karekod (GS1) çözümleme: GTIN, seri, parti, SKT; GS ayırıcılı, parantezli ve `]d2` önekli biçimler | Geçti |
| 30 | Düz EAN-13 barkod ve 14 haneli GTIN tanınır; hatalı karekod reddedilir | Geçti |
| 31 | Karekoddan okunan barkodla ilaç bulunur | Geçti |
| 32 | Üretilen QR kod bağımsız bir okuyucuyla geri okunur (sürüm 1–10) | Geçti |
| 33 | Telefonla giriş: eşleşen telefon tanınır, anahtar açık saklanmaz, şifre değişince eşleşme kalkar | Geçti |

01–20 ilk olarak geliştirme ortamında (Linux, Mono 6.8) çalıştırıldı. 01–32 Windows 11'de `bin\Testler.exe` ile yeniden çalıştırıldı ve geçti. 33 geliştirme ortamında geçti.
