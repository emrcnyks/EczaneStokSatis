# Test senaryosu (20 madde)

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

Bu sonuçlar geliştirme ortamında (Linux, Mono 6.8) alınmıştır. Windows'ta `bin\Testler.exe` ile yeniden çalıştırılabilir.
