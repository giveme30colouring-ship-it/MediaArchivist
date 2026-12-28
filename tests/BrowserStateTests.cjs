
'use strict';
const fs=require('fs'),vm=require('vm'),assert=require('assert/strict');
const source=fs.readFileSync(require('path').join(__dirname,'../source/Program.cs'),'utf8');
const start=source.indexOf('<script nonce="__NONCE__">');
const end=source.indexOf('</script>',start);
if(start<0||end<0)throw Error('dashboard script missing');
const script=source.slice(start+'<script nonce="__NONCE__">'.length,end).replaceAll('__READONLY__','false').replaceAll('__TMDB_LOGO_URL__','');
new vm.Script(script);
let count=0;function check(value,name){assert.ok(value,name);console.log('PASS '+name);count++}
function section(a,b){let i=script.indexOf(a);let j=script.indexOf(b,i+a.length);if(i<0||j<0)throw Error('Missing section '+a);return script.slice(i,j)}
function deferred(){let resolve,reject;let promise=new Promise((a,b)=>{resolve=a;reject=b});return{promise,resolve,reject}}
(async()=>{
let pending=deferred(),reopened=0,draws=0,alerts=0;
const laterCtx=vm.createContext({Set,JSON,readOnly:false,draw:()=>draws++,postExtra:()=>pending.promise,showMedia:()=>reopened++,alert:()=>alerts++});
vm.runInContext(section('let laterTitles=new Set()','function viewPicker'),laterCtx);
let dialog={open:true,isConnected:true,close(){this.open=false},remove(){this.isConnected=false}};
let action=laterCtx.toggleLater({InterestKey:'M:fixture'},dialog);dialog.open=false;pending.resolve('["M:fixture"]');await action;
check(reopened===0&&draws===1,'051 no Watch Later dialog reopened after deliberate dismissal');
pending=deferred();dialog={open:true,isConnected:true,close(){this.open=false},remove(){this.isConnected=false}};action=laterCtx.toggleLater({InterestKey:'M:fixture'},dialog);pending.resolve('[]');await action;
check(reopened===1&&!dialog.isConnected,'051 open detail replaced without stale duplicate dialog');
let reqs=[],timers=[],released=0,notified=0,reloads=0;
const status={textContent:''};
let nextDash=deferred(),optionalFailure=false;
const ctx=vm.createContext({Set,JSON,Promise,AbortController,URLSearchParams,console,
 setTimeout:(fn,ms)=>{timers.push({fn,ms});return timers.length},clearTimeout:()=>{},fetch:(route,opts)=>{reqs.push({route,opts});if(route==='/api/dashboard')return nextDash.promise;if(optionalFailure)return Promise.reject(Error('fixture preferences offline'));return Promise.resolve({status:200,ok:true,json:async()=>['M:pref']})},
 document:{querySelector:()=>({value:'fixture-csrf'})},location:{reload:()=>reloads++},readOnly:false,
 $:()=>status,draw:()=>released++,notifyBrowser:()=>notified++,data:{status:'old'},ignoredTitles:new Set(['old']),laterTitles:new Set(['old']),interestBusy:false,laterBusy:false
});
vm.runInContext(section('let loadBusy=false','$(\'refresh\').onclick')+section('async function postExtra','function rate('),ctx);
let a=ctx.load(),b=ctx.load();await b;check(reqs.filter(x=>x.route==='/api/dashboard').length===1,'052 overlapping dashboard loads coalesce');
vm.runInContext('mutationEpoch++',ctx);nextDash.resolve({status:200,ok:true,json:async()=>({status:'stale'})});await a;
check(ctx.data.status==='old'&&released===0,'052 stale dashboard response cannot overwrite new mutation');
nextDash=deferred();optionalFailure=true;a=ctx.load();nextDash.resolve({status:200,ok:true,json:async()=>({status:'fresh'})});await a;
check(ctx.data.status==='fresh'&&released===1&&ctx.ignoredTitles.has('old')&&ctx.laterTitles.has('old'),'053 failed optional preferences do not hide main dashboard or wipe state');
ctx.fetch=()=>Promise.resolve({status:401,ok:false});let rejected=false;try{await ctx.postExtra('/api/library/state',{})}catch(e){rejected=/expired/.test(e.message)}
check(rejected&&reloads===1&&vm.runInContext('mutationPending',ctx)===0,'054 expired mutation fails explicitly and releases pending guard');
const safeCtx=vm.createContext({URL});vm.runInContext(section('function safeBrowserUrl','async function loadSystem'),safeCtx);
check(safeCtx.safeBrowserUrl('https://example.invalid/?%2574oken=secret')===''&&safeCtx.safeBrowserUrl('https://example.invalid/?id=1')!=='','055 encoded URL credential rejects, ordinary link retained');
check(safeCtx.safeBrowserUrl('javascript:alert(1)')===''&&safeCtx.safeBrowserUrl('https://u:p@example.invalid/')==='','055 dangerous and credential-bearing scheme/authority rejected');
check(script.includes("d.setAttribute('aria-labelledby',dialogTitle.id)")&&script.includes("dialogTitle.id='media-title-'+(++dialogSequence)"),'056 detail dialogs reference unique visible heading (source wiring)');
check(source.includes('id="status" class="muted" role="status" aria-live="polite" aria-atomic="true"'),'057 status is nonintrusive accessible live region (markup)');
let focus=0;
const nav={hidden:true,querySelector:()=>({focus:()=>focus++})},toggle={setAttribute(){},textContent:''},form={hidden:true};
const menuCtx=vm.createContext({$:id=>({nav,menuToggle:toggle,signoutForm:form}[id]),document:{addEventListener(){}}});
vm.runInContext(section('function setMenu','let laterTitles='),menuCtx);toggle.onclick();
check(!nav.hidden&&focus===1,'058 opening menu focuses first navigation button');toggle.onclick();check(nav.hidden&&focus===1,'058 closing menu leaves focus on existing trigger');
check(timers.every(x=>x.ms===20000)&&reqs.every(x=>x.opts.signal instanceof AbortSignal),'059 route fetch carries bounded abort signal');let sig=reqs[0].opts.signal;timers[0].fn();check(sig.aborted,'059 deadline aborts request signal');
let torrentPending=deferred(),tDraw=0;const tCtx=vm.createContext({tab:'Torrent Clients',torrentData:{old:true},extraMessage:'',browserFetch:()=>torrentPending.promise,location:{reload(){}},draw:()=>tDraw++});
vm.runInContext(section('let torrentLoadBusy=false','async function postExtra'),tCtx);
a=tCtx.extraLoad();b=tCtx.extraLoad();await b;tCtx.tab='Overview';torrentPending.reject(Error('late fixture error'));await a;
check(tDraw===0&&tCtx.extraMessage==='','060 stale torrent response failure does not redraw different page');
tCtx.tab='Torrent Clients';torrentPending=deferred();a=tCtx.extraLoad();torrentPending.resolve({status:200,ok:true,json:async()=>[{Id:"fixture",Name:"Fixture"}]});await a;
check(tDraw===1&&tCtx.torrentData[0].Id==="fixture",'060 current torrent page still updates');
check(source.includes('Process.Start(new ProcessStartInfo(verified){UseShellExecute=true});ExitDesktop();'),'066 installer launch explicitly exits instead of CloseToTray (source wiring)');
check(source.includes('var fetchedFavorites=await FetchMedia(baseUrl,true);if(!ReferenceEquals(config,cfg))return;favorites=fetchedFavorites;'),'073 stale favourites response is gated before assignment (source wiring)');
check(source.includes('await RestoreIndex(baseUrl,config);if(!ReferenceEquals(config,cfg))return;'),'074 restored index await rechecks config before subsequent read (source wiring)');
check(source.includes('capturedEpoch==mediaStateEpoch')&&source.includes('favorites=favorites.Select(UpdatePlayed).ToList();resume=resume.Select(UpdatePlayed).Where(m=>!m.Played).ToList();'),'079 watched reconciliation gates concurrent mutations and updates multiple views (source wiring)');
check(source.includes('healthConfig=config;monitorAt=DateTime.MinValue;health.Clear();resume.Clear();'),'080 health scope clears old state and throttle (source wiring)');
check(source.includes('var external=await ExternalPosterBytes(a.Url);return ReferenceEquals(a.Config,cfg)?external:null;'),'094 old detail artwork result discarded after profile change (source wiring)');
check(source.includes('InvalidateProviderView(cfg,next);cfg=next;')&&source.includes('items=new();favorites=new();resume=new();upgrades=new();upcoming=new();downloads=new();missingUpcoming=new();health=new();discoveryResults=new();'),'095 provider-scoped data cleared immediately before new configuration (source wiring)');
check(source.includes('Browser snapshot refresh failed; previous snapshot retained only for unchanged settings.'),'097 snapshot generation failure is explicit (source wiring)');
console.log('Browser synthetic JS summary '+count+'/'+count+' passed (actual source functions; no external sites or real profile)');
})().catch(e=>{console.error(e);process.exitCode=1});





