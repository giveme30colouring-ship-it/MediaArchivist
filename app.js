'use strict';
const $=id=>document.getElementById(id),FORM=$('connect'),address=$('address'),panel=$('confirmation'),open=$('open');
let reviewed=null;
function clear(){reviewed=null;panel.hidden=true;open.removeAttribute('href');$('destination').textContent='';$('warning').textContent=''}
address.addEventListener('input',()=>{clear();$('error').textContent=''});
FORM.addEventListener('submit',e=>{e.preventDefault();clear();const result=OriginPolicy.parseOrigin(address.value);if(!result){$('error').textContent='Enter a valid HTTPS origin only. An explicit RFC1918 private IPv4 HTTP address is allowed only on trusted home Wi-Fi.';return}
reviewed=result;panel.hidden=false;$('destination').textContent=result.origin;$('warning').textContent=result.unencrypted?'Warning: HTTP is not encrypted. Continue only on your own trusted Wi-Fi. Do not enter sensitive or reused passwords.':'Your browser checks the HTTPS certificate. Continue only if you control or trust this server.';open.href=result.origin;$('error').textContent='';open.focus();});
open.addEventListener('click',e=>{if(!reviewed||OriginPolicy.parseOrigin(address.value)?.origin!==reviewed.origin){e.preventDefault();clear()}});
$('cancel').addEventListener('click',()=>{clear();address.focus()});
const poses={normal:['Archivist.png','Original mascot'],busy:['Archivist-Busy.png','Busy mascot'],happy:['Archivist-Happy.png','Happy mascot'],relaxed:['Archivist-Relaxed.png','Relaxed mascot'],searching:['Archivist-Searching.png','Searching mascot'],warning:['Archivist-Warning.png','Warning mascot']};
for(const b of document.querySelectorAll('[data-pose]'))b.addEventListener('click',()=>{const p=poses[b.dataset.pose];if(p){$('mascot').src='./art/'+p[0];$('mascot').alt=p[1];$('pose-label').textContent=p[1]}});
if('serviceWorker'in navigator&&isSecureContext)navigator.serviceWorker.register('./sw.js',{scope:'./'}).catch(()=>{});
