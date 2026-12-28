'use strict';
const fs=require('fs'), path=require('path'), os=require('os'), http=require('http'), cp=require('child_process');
const exe=path.resolve(process.argv[2]||'');
if (!fs.existsSync(exe) || path.basename(exe)!=='MediaArchivist.exe') throw Error('Supply staged QA executable');
const scratch=path.resolve(process.argv[3]||'');
if (!scratch.includes('MediaArchivist-OfflineAttribution-PRIVATE-QA-20261228') || !scratch.endsWith('security-http-fixture-temp')) throw Error('Isolated scratch required');
fs.mkdirSync(scratch,{recursive:true});
const child=cp.spawn(exe,['--browser-fixture'],{windowsHide:true,env:{...process.env,TEMP:scratch,TMP:scratch,MEDIAARCHIVIST_DEMO_DIR:''},stdio:'ignore'});
const readyPath=path.join(scratch,'MediaArchivist-fixture-'+child.pid,'ready.json');
const nap=ms=>new Promise(r=>setTimeout(r,ms));
async function readiness(){for(let i=0;i<100;i++){if(child.exitCode!==null)throw Error('fixture exited');if(fs.existsSync(readyPath)){const s=JSON.parse(fs.readFileSync(readyPath,'utf8').replace(/^\uFEFF/,''));if(Number.isInteger(s.port)&&s.port>1024&&s.port<=65535)return s.port;}await nap(400)}throw Error('fixture not ready')}
function req(port,headers={},route='/'){return new Promise((resolve,reject)=>{const x=http.request({hostname:'127.0.0.1',port,path:route,method:'GET',headers,timeout:5500},r=>{let n=0;r.on('data',q=>{n+=q.length;if(n>2*1024*1024)x.destroy(Error('oversize fixture response'))});r.on('end',()=>resolve({status:r.statusCode,headers:r.headers}));});x.on('timeout',()=>x.destroy(Error('timeout')));x.on('error',reject);x.end()})}
let passed=0;
function check(ok,label){if(!ok)throw Error('FAIL: '+label);++passed;console.log('PASS: '+label)}
(async()=>{try{
const port=await readiness();
const base=await req(port);
check(base.status===200,'numeric loopback fixture login reachable');
check(base.headers['permissions-policy']==='camera=(), microphone=(), geolocation=(), payment=(), usb=()','permissions policy denies unnecessary device APIs');
check(base.headers['cache-control']==='no-store'&&base.headers['x-content-type-options']==='nosniff'&&base.headers['x-frame-options']==='DENY','no-store, MIME and iframe protection');
check(!('server' in base.headers),'server implementation header suppressed');
const bad=await req(port,{Host:'qa.invalid'});
check(bad.status===403,'invalid host rejected even on loopback');
const forwarded=await req(port,{Host:'qa.invalid','X-Forwarded-Proto':'https','X-Forwarded-For':'127.0.0.1'});
check(forwarded.status===403,'spoofed forwarded origin rejected without configured HTTPS origin');
const unauth=await req(port,{},'/api/dashboard');
check(unauth.status===401,'unauthenticated API does not expose fixture data');
const many={};for(let i=0;i<70;i++)many['X-QA-'+i]='fixture';
const maxheaders=await req(port,many);
check(maxheaders.status===400||maxheaders.status===431,'excess request headers rejected');
const huge=await req(port,{'X-QA-Large':'a'.repeat(18000)});
check(huge.status===400||huge.status===431,'oversized request headers rejected');
console.log('security focused pass='+passed);
}catch(e){console.error(e.message);process.exitCode=1}finally{
if(child.exitCode===null){child.kill();await Promise.race([new Promise(r=>child.once('exit',r)),nap(5000)])}
const fixturePath=path.dirname(readyPath);
/* QA evidence preserved; no recursive cleanup. */
}})();


