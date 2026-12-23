-- Örnek veri: 3 tedarikçi, 20 ilaç, 5 hasta, 3 reçete.
-- Fiyatlar, barkodlar ve kişiler uydurmadır. Tarihler kurulum gününe göre hesaplanır.

INSERT INTO Tedarikciler (Ad, Telefon, Adres) VALUES
  ('Örnek Ecza Deposu A','0212 000 00 01','İstanbul'),
  ('Örnek Ecza Deposu B','0312 000 00 02','Ankara'),
  ('Örnek Ecza Deposu C','0232 000 00 03','İzmir');

INSERT INTO Ilaclar (Barkod, Ad, EtkenMadde, Receteli, FiyatKurus, KampanyaYuzde, StokMiktari, KritikStok, SonKullanma, TedarikciId) VALUES
  ('8690000000001','Parasetamol 500 mg Tablet','Parasetamol',0,4500,0,120,20,date('now','localtime','+400 days'),2),
  ('8690000000002','İbuprofen 400 mg Tablet','İbuprofen',0,7850,10,80,15,date('now','localtime','+320 days'),3),
  ('8690000000003','Naproksen 550 mg Tablet','Naproksen sodyum',0,9200,0,45,10,date('now','localtime','+210 days'),1),
  ('8690000000004','C Vitamini 1000 mg Efervesan','Askorbik asit',0,11000,15,60,10,date('now','localtime','+25 days'),2),
  ('8690000000005','D Vitamini Damla','Kolekalsiferol',0,8650,0,35,10,date('now','localtime','+500 days'),3),
  ('8690000000006','Çinko Şurup','Çinko sülfat',0,13500,20,18,8,date('now','localtime','+150 days'),1),
  ('8690000000007','Serum Fizyolojik 5 ml','Sodyum klorür',0,6000,0,200,30,date('now','localtime','+700 days'),2),
  ('8690000000008','Antiasit Süspansiyon','Magaldrat',0,7400,0,9,10,date('now','localtime','+90 days'),3),
  ('8690000000009','Boğaz Pastili','Flurbiprofen',0,9900,10,55,15,date('now','localtime','+6 days'),1),
  ('8690000000010','Dekspantenol Krem','Dekspantenol',0,12500,0,27,8,date('now','localtime','+18 days'),2),
  ('8690000000011','Amoksisilin 1000 mg Tablet','Amoksisilin',1,14200,0,40,12,date('now','localtime','+260 days'),3),
  ('8690000000012','Azitromisin 500 mg Tablet','Azitromisin',1,16800,0,22,8,date('now','localtime','+28 days'),1),
  ('8690000000013','Metformin 1000 mg Tablet','Metformin',1,9800,0,90,20,date('now','localtime','+450 days'),2),
  ('8690000000014','Amlodipin 5 mg Tablet','Amlodipin',1,8700,0,75,15,date('now','localtime','+380 days'),3),
  ('8690000000015','Atorvastatin 20 mg Tablet','Atorvastatin',1,15600,0,48,12,date('now','localtime','+340 days'),1),
  ('8690000000016','Pantoprazol 40 mg Tablet','Pantoprazol',1,11200,0,5,15,date('now','localtime','+300 days'),2),
  ('8690000000017','Salbutamol İnhaler','Salbutamol',1,13900,0,14,10,date('now','localtime','+5 days'),3),
  ('8690000000018','Levotiroksin 50 mcg Tablet','Levotiroksin',1,6900,0,66,15,date('now','localtime','+420 days'),1),
  ('8690000000019','Sertralin 50 mg Tablet','Sertralin',1,17400,0,30,10,date('now','localtime','+270 days'),2),
  ('8690000000020','Sefuroksim 500 mg Tablet','Sefuroksim',1,18900,0,16,10,date('now','localtime','-12 days'),3);

INSERT INTO Hastalar (Ad, Tc, Telefon, SgkTuru) VALUES
  ('Ayşe Örnek','10000000146','0500 000 00 01','Calisan'),
  ('Mehmet Deneme','10000000214','0500 000 00 02','Emekli'),
  ('Zeynep Test','10000000382','0500 000 00 03','Yok'),
  ('Ali Numune','10000000450','0500 000 00 04','Calisan'),
  ('Fatma Misal','10000000528','0500 000 00 05','Emekli');

-- R-1003 bilerek eskidir: süresi dolmuş reçete denemesi için.
INSERT INTO Receteler (ReceteNo, HastaId, Doktor, Tarih) VALUES
  ('R-1001',1,'Dr. Örnek Hekim',date('now','localtime')),
  ('R-1002',2,'Dr. Deneme Hekim',date('now','localtime','-2 days')),
  ('R-1003',3,'Dr. Örnek Hekim',date('now','localtime','-40 days'));

INSERT INTO ReceteKalemleri (ReceteId, IlacId, Adet) VALUES
  (1,11,2),(1,16,1),
  (2,13,2),(2,14,1),(2,20,1),
  (3,19,1);
