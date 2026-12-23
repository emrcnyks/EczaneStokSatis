# Demo akışı (5–7 dakika)

Önce `bin\veri` klasörünü silin ki örnek veri bugüne göre yeniden oluşsun.

| Süre | Yapılacak | Anlatılacak |
|---|---|---|
| 0:00 | `eczaci` / `1234` ile giriş | Roller, şifrelerin özet olarak saklanması |
| 0:30 | İlaçlar: "ibu" yaz, bir ilaca stok girişi yap | Arama, `Stok + Stok` |
| 1:30 | Satış: Amoksisilin'i reçetesiz ekle | `ReceteliIlac.SatisKontrol` engeli |
| 2:15 | `R-1001` reçetesini getir, tekrar ekle | SGK indirimi, 142,00 → 28,40 TL |
| 3:00 | İbuprofen ekle | Aynı metot, farklı sonuç: kampanya fiyatı 70,65 TL (çok şekillilik) |
| 3:30 | Dekspantenol Krem'den 19 kutu ekle, satışı tamamla | `Stok - Stok`, kritik stok uyarısı |
| 4:15 | `bin\veri\islem_log.txt` dosyasını aç | `using` ve `Dispose` |
| 4:45 | Sefuroksim eklemeyi dene | `SktGecmisException` |
| 5:15 | Raporlar: SKT ve günlük satış | Kırmızı/sarı renklendirme |
| 6:00 | `bin\Testler.exe` çalıştır | 20 test |

## Hazırlanılacak sorular
- `virtual` / `override` olmasa `List<Ilac>` toplamı ne çıkardı?
- `Dispose` ile yıkıcı arasındaki fark nedir, neden `GC.SuppressFinalize` çağrılıyor?
- `==` yazılınca neden `Equals` ve `GetHashCode` da yazılır?
- Parametreli sorgu SQL enjeksiyonunu nasıl önler?
- Satış neden tek işlem (transaction) içinde?
