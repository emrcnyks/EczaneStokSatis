namespace EczaneStokSatis
{
    /// <summary>
    /// Telefonun tarayıcısında açılan okuyucu sayfası. Kamerayı açar, kodu okur ve bilgisayara gönderir.
    /// Android Chrome'da tarayıcının kendi kod okuyucusu (BarcodeDetector) kullanılır; o yoksa (ör. iPhone)
    /// açık kaynak ZXing kütüphanesi internetten yüklenir. Kamera açılamazsa kod elle yazılabilir.
    /// </summary>
    internal static class TelefonSayfasi
    {
        public const string Html = @"<!doctype html>
<html lang='tr'><head><meta charset='utf-8'>
<meta name='viewport' content='width=device-width,initial-scale=1,maximum-scale=1'>
<meta name='theme-color' content='#a01820'>
<title>Emir Eczanesi - Telefon okuyucu</title>
<style>
*{box-sizing:border-box}
body{margin:0;font-family:system-ui,-apple-system,'Segoe UI',Roboto,sans-serif;background:#a01820;color:#fff}
header{padding:14px 16px 10px;font-weight:600;font-size:18px}
header span{display:block;font-weight:400;font-size:13px;color:#ffd6d6;margin-top:2px}
#kutu{position:relative;margin:0 12px;border-radius:14px;overflow:hidden;background:#000;aspect-ratio:3/4;max-height:62vh;width:calc(100% - 24px)}
video{width:100%;height:100%;object-fit:cover;display:block}
#cerceve{position:absolute;left:14%;right:14%;top:24%;bottom:24%;border:3px solid rgba(255,255,255,.9);border-radius:14px;box-shadow:0 0 0 999px rgba(0,0,0,.28);transition:border-color .2s}
#cerceve.ok{border-color:#69f0ae}#cerceve.hata{border-color:#ffd54f}
#durum{margin:12px;padding:12px 14px;border-radius:10px;background:#fff;color:#212529;min-height:48px;font-size:16px;line-height:1.35;border-left:6px solid #ffabab}
#durum.ok{border-left-color:#00a37a}#durum.hata{border-left-color:#c0392b}
form{display:flex;gap:8px;margin:0 12px 10px}
input{flex:1;min-width:0;padding:12px;font-size:16px;border-radius:8px;border:0}
button{padding:12px 16px;font-size:16px;border:0;border-radius:8px;background:#fff;color:#a01820;font-weight:600}
small{display:block;margin:0 16px 18px;color:#ffd6d6;line-height:1.4}
</style></head>
<body>
<header>Emir Eczanesi · Telefon okuyucu<span>Karekod, QR kod veya barkodu çerçeveye getirin</span></header>
<div id='kutu'><video id='v' playsinline muted autoplay></video><div id='cerceve'></div></div>
<div id='durum'>Kamera açılıyor…</div>
<form id='f'><input id='elle' placeholder='Barkodu elle yazın' inputmode='numeric' autocomplete='off'><button>Gönder</button></form>
<small>Okunan kod bilgisayarda açık olan sayfaya gider: Satış sayfasında ilaç sepete eklenir, İlaçlar sayfasında ilaç bulunur.</small>
<script>
var durum=document.getElementById('durum'),cerceve=document.getElementById('cerceve'),video=document.getElementById('v');
var son='',sonZaman=0,mesgul=false;
function goster(m,ok){durum.textContent=m;durum.className=ok?'ok':'hata';cerceve.className=ok?'ok':'hata';
 setTimeout(function(){cerceve.className='';},900);if(navigator.vibrate)navigator.vibrate(ok?70:[60,60,60]);}
function gonder(kod){
 var t=Date.now();if(mesgul||(kod===son&&t-sonZaman<3000))return;son=kod;sonZaman=t;mesgul=true;
 fetch('kod',{method:'POST',headers:{'Content-Type':'text/plain;charset=utf-8'},body:kod})
  .then(function(r){return r.json();}).then(function(j){goster(j.mesaj,j.ok);})
  .catch(function(e){goster('Bilgisayara ulaşılamadı. Uygulama açık mı, aynı Wi-Fi ağında mısınız?',false);})
  .then(function(){mesgul=false;});
}
document.getElementById('f').onsubmit=function(e){e.preventDefault();var i=document.getElementById('elle');
 if(i.value.trim()){son='';gonder(i.value.trim());i.value='';}};
function bilgi(m){durum.textContent=m;durum.className='';}
function yerlesik(){
 return navigator.mediaDevices.getUserMedia({video:{facingMode:{ideal:'environment'},width:{ideal:1280},height:{ideal:720}},audio:false})
 .then(function(akim){video.srcObject=akim;return video.play();})
 .then(function(){return BarcodeDetector.getSupportedFormats();})
 .then(function(formatlar){
  var istenen=['data_matrix','qr_code','ean_13','ean_8','code_128'].filter(function(x){return formatlar.indexOf(x)>=0;});
  var d=new BarcodeDetector({formats:istenen});
  bilgi('Hazır. Kodu çerçeveye getirin.');
  (function tara(){d.detect(video).then(function(s){if(s.length)gonder(s[0].rawValue);})
   .catch(function(){}).then(function(){setTimeout(tara,200);});})();
 });
}
function zxing(){
 bilgi('Kod okuyucu yükleniyor…');
 var sc=document.createElement('script');
 sc.src='https://unpkg.com/@zxing/library@0.21.3/umd/index.min.js';
 sc.onload=function(){
  var okuyucu=new ZXing.BrowserMultiFormatReader();
  okuyucu.decodeFromConstraints({video:{facingMode:{ideal:'environment'}}},'v',function(sonuc){if(sonuc)gonder(sonuc.getText());})
   .then(function(){bilgi('Hazır. Kodu çerçeveye getirin.');})
   .catch(function(e){goster('Kamera açılamadı ('+e.name+'). Kodu aşağıya elle yazabilirsiniz.',false);});
 };
 sc.onerror=function(){goster('Bu tarayıcıda kod okuyucu yok ve internetten yüklenemedi. Android\'de Chrome kullanın veya kodu elle yazın.',false);};
 document.head.appendChild(sc);
}
if(!window.isSecureContext||!navigator.mediaDevices){goster('Kamera için sayfa https ile açılmalı. Bilgisayardaki QR kodu yeniden okutun.',false);}
else if('BarcodeDetector' in window){yerlesik().catch(function(e){
 if(e&&e.name==='NotAllowedError')goster('Kamera izni verilmedi. Adres çubuğundaki kilit simgesinden izin verin veya kodu elle yazın.',false);
 else zxing();});}
else zxing();
</script>
</body></html>";
    }
}
