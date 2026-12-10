
const fs=require('node:fs'),path=require('node:path'),os=require('node:os'),{spawn}=require('node:child_process');
const pause=ms=>new Promise(r=>setTimeout(r,ms));
async function until(fn,desc,timeout=15000){const end=Date.now()+timeout;let error;while(Date.now()<end){try{const v=await fn();if(v)return v}catch(e){error=e}await pause(200)}throw Error(desc+(error?': '+error.message:''))}
const fixtureExe=process.argv[2];let fixture,edge,socket,profile;
(async()=>{try{
if(typeof WebSocket!=='function')throw Error('Node WebSocket requires a recent Node runtime');
fixture=spawn(fixtureExe,['--browser-fixture'],{windowsHide:true,stdio:'ignore'});
const dir=path.join(os.tmpdir(),'NewShit-fixture-'+fixture.pid);const ready=await until(()=>JSON.parse(fs.readFileSync(path.join(dir,'ready.json'),'utf8')),'Fixture did not start',30000);const origin='http://127.0.0.1:'+ready.port;
for(const route of ['/api/dashboard','/api/torrents','/api/discover']){const r=await fetch(origin+route);if(r.status!==401)throw Error('Unauthenticated endpoint not rejected: '+route)}
console.log('PASS: private endpoints reject unauthenticated requests');
profile=fs.mkdtempSync(path.join(os.tmpdir(),'NewShit-edge-test-'));
edge=spawn('C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe',['--headless=new','--remote-debugging-port=0','--user-data-dir='+profile,'--no-first-run','--disable-background-networking','--disable-extensions','--disable-sync','about:blank'],{stdio:'ignore',windowsHide:true});
const port=await until(()=>Number(fs.readFileSync(path.join(profile,'DevToolsActivePort'),'utf8').split(/\r?\n/)[0]),'Headless Edge failed to start');
const tab=await until(async()=>{const targets=await (await fetch('http://127.0.0.1:'+port+'/json/list')).json();return targets.find(t=>t.type==='page')},'Browser target missing');
socket=new WebSocket(tab.webSocketDebuggerUrl);await new Promise((resolve,reject)=>{socket.addEventListener('open',resolve,{once:true});socket.addEventListener('error',reject,{once:true})});
let id=0;const pending=new Map(),errors=[];socket.addEventListener('message',event=>{const msg=JSON.parse(event.data);if(msg.id){let cb=pending.get(msg.id);if(cb){pending.delete(msg.id);msg.error?cb.reject(Error(msg.error.message)):cb.resolve(msg.result)}}else if(msg.method==='Runtime.exceptionThrown')errors.push(msg.params.exceptionDetails.text)});
function call(method,params={}){return new Promise((resolve,reject)=>{let n=++id;pending.set(n,{resolve,reject});socket.send(JSON.stringify({id:n,method,params}));setTimeout(()=>{if(pending.delete(n))reject(Error('CDP timeout '+method))},12000)})}
async function ev(expression){const r=await call('Runtime.evaluate',{expression,returnByValue:true,awaitPromise:true});if(r.exceptionDetails)throw Error('Browser script failed: '+r.exceptionDetails.text);return r.result?.value}
const check=(expression,desc)=>until(()=>ev(expression),desc);
const button=(label)=>ev('Array.from(document.querySelectorAll("button")).find(b=>b.textContent.trim()==='+JSON.stringify(label)+')?.click()');
await call('Runtime.enable');await call('Page.enable');await call('Page.navigate',{url:origin+'/'});
await check('!!document.querySelector("#password")','Login form missing');await ev('document.querySelector("#password").value='+JSON.stringify(ready.password)+';document.querySelector("form").requestSubmit();true');
await check('document.querySelectorAll("article.card").length===36','Signed-in media cards did not load');console.log('PASS: actual sign-in and overview media cards');
await button('Next ›');await check('document.querySelector(".pager")?.textContent.includes("Page 2 of 3")','Next-page navigation failed');
await ev('(()=>{let c=document.querySelector(".pager select");c.value="12";c.dispatchEvent(new Event("change"));return true})()');await check('document.querySelectorAll("article.card").length===12','Page-size selector failed');console.log('PASS: pagination and per-page selection');
await button('Torrent Clients');await check('document.querySelectorAll(".torRow").length===25','Torrent rows not loaded');console.log('PASS: authenticated torrent monitoring');
await button('Discover');await check('Array.from(document.querySelectorAll("article.card")).some(x=>x.textContent.includes("Fixture suggestion"))','Discover not loaded');await ev('window.confirm=()=>true;true');await button('Request for review');await check('Array.from(document.querySelectorAll("button")).some(x=>x.textContent==="Requested")','Request did not enter review queue');console.log('PASS: Discover and fixture-only review request');
await button('Show pending requests (1)');await check('Array.from(document.querySelectorAll("button")).some(x=>x.textContent==="Cancel request")','Pending request missing');
await button('Cancel request');await check('Array.from(document.querySelectorAll("button")).some(x=>x.textContent==="Request for review")','Request cancellation failed');console.log('PASS: pending request cancellation');
await button('Dismiss suggestion');await check('document.querySelectorAll("article.card").length===0','Dismissed suggestion still visible');await ev('Array.from(document.querySelectorAll("label")).find(x=>x.textContent.includes("Show dismissed")).querySelector("input").click();true');await check('Array.from(document.querySelectorAll("button")).some(x=>x.textContent==="Restore suggestion")','Dismissed suggestion not recoverable');await button('Restore suggestion');await check('Array.from(document.querySelectorAll("button")).some(x=>x.textContent==="Dismiss suggestion")','Restore failed');console.log('PASS: dismissal and restore');
await button('Analytics');await check('Array.from(document.querySelectorAll("h3")).some(x=>x.textContent==="Monitoring history")','Monitoring view missing');await check('document.body.textContent.includes("Fixture torrent client")','Monitoring client missing');console.log('PASS: browser monitoring history');
await button('Activity');await check('Array.from(document.querySelectorAll("input")).some(x=>x.placeholder==="Search activity")','Activity search missing');console.log('PASS: activity filters');
await check('document.getElementById("mascotPose").naturalWidth>0','Mascot image missing');console.log('PASS: status mascot rendered');
const csrf=await ev('fetch("/api/discover/request",{method:"POST",body:new URLSearchParams({id:"123",tv:"false"})}).then(r=>r.status)');if(csrf!==403)throw Error('CSRF rejection failed');console.log('PASS: CSRF protection');
if(errors.length)throw Error('Unhandled page errors: '+errors.join(', '));console.log('PASS: no unhandled browser JS errors');
}catch(e){console.error('FAIL: '+e.message);process.exitCode=1}finally{if(socket)socket.close();if(edge)edge.kill();if(fixture)fixture.kill();await pause(300);if(profile)try{fs.rmSync(profile,{recursive:true,force:true})}catch{};if(fixture)try{fs.rmSync(path.join(os.tmpdir(),'NewShit-fixture-'+fixture.pid),{recursive:true,force:true})}catch{}}})()
