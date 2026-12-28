'use strict';
(function(root){
function parseOrigin(entered){
 if(typeof entered!=='string'||entered.length>253||entered!==entered.trim()||/[^\x21-\x7e]|[%\\]/.test(entered))return null;
 const m=/^(https?):\/\/([A-Za-z0-9.-]+)(?::([1-9][0-9]{0,4}))?\/?$/i.exec(entered);
 if(!m)return null;
 let scheme=m[1].toLowerCase(),host=m[2].toLowerCase(),port=m[3]||'';
 if(port&&Number(port)>65535||host.length>253||host.split('.').some(s=>!s||s.length>63||!/^[a-z0-9](?:[a-z0-9-]*[a-z0-9])?$/.test(s)))return null;
 // Reject ambiguous/noncanonical numeric host syntax instead of relying on browser normalization.
 let ip=host.split('.'),numeric=ip.every(x=>/^[0-9]+$/.test(x));
 if(numeric&&(ip.length!==4||ip.some(x=>String(+x)!==x||+x>255)))return null;
 // WHATWG may interpret hexadecimal/octal/numeric host variants or change host: compare normalized result.
 let url;try{url=new URL(scheme+'://'+host+(port?':'+port:'')+'/')}catch{return null}
 if(url.hostname!==host)return null;
 let privateIp=numeric&&(ip[0]==='10'||ip[0]==='192'&&ip[1]==='168'||ip[0]==='172'&&+ip[1]>=16&&+ip[1]<=31);
 if(scheme==='http'&&!privateIp)return null;
 return Object.freeze({origin:url.origin+'/',unencrypted:scheme==='http'});
}
const api={parseOrigin};if(typeof module!=='undefined')module.exports=api;else root.OriginPolicy=api;
})(globalThis);
