namespace EczaneStokSatis
{
    /// <summary>
    /// Giriş ekranındaki QR okutulunca telefonda açılan sayfa. Telefon ilk seferde kullanıcı adı ve şifreyle
    /// eşleşir; sonraki girişlerde yalnızca onay istenir. Eşleşme anahtarı telefonun tarayıcısında saklanır.
    /// </summary>
    internal static class GirisSayfasi
    {
        public const string Html = @"<!doctype html>
<html lang='tr'><head><meta charset='utf-8'>
<meta name='viewport' content='width=device-width,initial-scale=1'>
<meta name='theme-color' content='#c62828'>
<title>Emir Eczanesi - Giriş onayı</title>
<style>
*{box-sizing:border-box}[hidden]{display:none!important}
body{margin:0;min-height:100vh;display:flex;flex-direction:column;font:17px/1.45 system-ui,-apple-system,Roboto,sans-serif;background:#c62828;color:#fff}
header{padding:28px 20px 22px;font-size:26px;font-weight:700}
main{flex:1;background:#fff;color:#212529;border-radius:22px 22px 0 0;padding:28px 20px 40px}
h1{font-size:25px;line-height:1.2;margin:0 0 8px}p{margin:0 0 20px;color:#5c656d}
label{display:block;font-weight:600;margin:0 0 6px}
input{width:100%;height:52px;font-size:17px;padding:0 14px;border:1px solid #ccc4c4;border-radius:12px;margin-bottom:16px}
button{width:100%;min-height:58px;border:0;border-radius:14px;font-size:19px;font-weight:700;background:#c62828;color:#fff}
button.ince{background:none;color:#a01820;font-size:16px;font-weight:600;margin-top:10px}
button:disabled{opacity:.5}
#hata{background:#ffd6d6;color:#7d1017;border-radius:12px;padding:12px 14px;margin-bottom:18px}
#tik{width:104px;height:104px;border-radius:50%;background:#c62828;margin:24px auto;display:block}
#tik path{fill:none;stroke:#fff;stroke-width:9;stroke-linecap:round;stroke-linejoin:round;stroke-dasharray:90;animation:c .5s ease-out}
@keyframes c{from{stroke-dashoffset:90}to{stroke-dashoffset:0}}
@media(prefers-reduced-motion:reduce){#tik path{animation:none}}
.orta{text-align:center}
</style></head>
<body><header>Emir Eczanesi</header><main>
<div id='hata' role='alert' hidden></div>
<section id='bekle'><h1>Bağlanıyor…</h1></section>
<section id='onay' hidden><h1>Bilgisayarda giriş yapılsın mı?</h1><p>Program <b id='ad'></b> kullanıcısıyla açılacak.</p>
<button id='evet'>Onayla</button><button id='unut' class='ince'>Bu telefonun eşleşmesini kaldır</button></section>
<form id='esles' hidden><h1>Bu telefonu eşleştirin</h1><p>Bir kez şifreyle girin. Sonraki girişlerde yalnızca onaylarsınız.</p>
<label for='k'>Kullanıcı adı</label><input id='k' autocomplete='username' autocapitalize='none' autocorrect='off' required>
<label for='s'>Şifre</label><input id='s' type='password' autocomplete='current-password' required>
<button id='gir'>Eşleştir ve giriş yap</button></form>
<section id='bitti' class='orta' hidden><svg id='tik' viewBox='0 0 104 104' aria-hidden='true'><path d='M30 54l15 15 30-33'/></svg><h1>Giriş onaylandı</h1><p>Bilgisayardaki program açılıyor.</p></section>
</main><script>
var $=function(i){return document.getElementById(i)},ANAHTAR='eczane-giris',yedek='';
function oku(){try{return localStorage.getItem(ANAHTAR)||yedek}catch(e){return yedek}}
function yaz(v){yedek=v;try{v?localStorage.setItem(ANAHTAR,v):localStorage.removeItem(ANAHTAR)}catch(e){}}
function goster(i){['bekle','onay','esles','bitti'].forEach(function(x){$(x).hidden=x!==i})}
function hata(m){$('hata').textContent=m||'';$('hata').hidden=!m}
function gonder(){
 var dizi=[].slice.call(arguments);document.querySelectorAll('button').forEach(function(b){b.disabled=true});hata('');
 return fetch('kod',{method:'POST',headers:{'Content-Type':'text/plain;charset=utf-8'},body:dizi.join('\n')})
  .then(function(r){if(r.status===403)throw new Error('Kodun süresi doldu. Bilgisayardaki yeni QR kodu okutun.');return r.json()},
        function(){throw new Error('Bilgisayara ulaşılamadı. Aynı ağda olduğunuzu kontrol edip yeni QR kodu okutun.')})
  .catch(function(e){hata(e.message);return null})
  .then(function(j){document.querySelectorAll('button').forEach(function(b){b.disabled=false});return j});
}
function bitir(j){if(!j)return;if(!j.ok){hata(j.mesaj);return}if(j.veri)yaz(j.veri);goster('bitti');if(navigator.vibrate)navigator.vibrate(80)}
$('evet').onclick=function(){gonder('onay',oku()).then(function(j){if(j&&!j.ok){yaz('');goster('esles')}bitir(j)})};
$('unut').onclick=function(){gonder('unut',oku()).then(function(j){if(j){yaz('');goster('esles')}})};
$('esles').onsubmit=function(e){e.preventDefault();gonder('esles',$('k').value,$('s').value).then(function(j){$('s').value='';bitir(j)})};
gonder('durum',oku()).then(function(j){if(!j){$('bekle').hidden=true;return}if(j.ok){$('ad').textContent=j.mesaj;goster('onay')}else{yaz('');goster('esles')}});
</script></body></html>";
    }
}
