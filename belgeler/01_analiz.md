# Hafta 1 – Analiz ve veritabanı tasarımı

**Hedef:** İlaç stoğunu, son kullanma tarihlerini ve reçeteli/reçetesiz satışları yöneten eczane uygulaması.

## Roller

| İşlem | Yönetici | Eczacı | Kalfa |
|---|---|---|---|
| Satış, arama, hasta kaydı, raporlar | ✔ | ✔ | ✔ |
| İlaç, tedarikçi ve reçete kaydı, stok girişi | ✔ | ✔ | |
| Sipariş verme, mal kabul, iade alma | ✔ | ✔ | |
| Kullanıcı yönetimi, veritabanı yedeği alma | ✔ | | |

## Akış

ilaç ara → reçete kontrol → satış → stok düş

1. İlaç ad, barkod veya etken maddeyle aranır ve sepete eklenir.
2. Son kullanma tarihi geçmişse `SktGecmisException` ile durdurulur.
3. İlaç reçeteliyse geçerli reçete, reçetedeki ilaç ve adet kontrol edilir.
4. Fiyat ilacın türüne göre hesaplanır (SGK veya kampanya indirimi).
5. Satış kaydı, stok düşme ve reçetenin kapatılması tek işlemde yapılır. Biri başarısız olursa hepsi geri alınır.
6. Kritik seviyeye inen ilaç için uyarı gösterilir.

## Sınıf diyagramı

![Sınıf diyagramı](sinif_diyagrami.png)

## ER diyagramı

![ER diyagramı](er_diyagrami.png)
