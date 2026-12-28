
'use strict';
const fs=require('fs'),vm=require('vm'),assert=require('assert/strict');
const source=fs.readFileSync(require('path').join(__dirname,'../source/Program.cs'),'utf8');
const start=source.indexOf('<script nonce="__NONCE__">'),end=source.indexOf('</script>',start);
const script=source.slice(start+'<script nonce="__NONCE__">'.length,end).replaceAll('__READONLY__','false').replaceAll('__TMDB_LOGO_URL__','');new vm.Script(script);
let count=0;function check(value,name){assert.ok(value,name);console.log('PASS '+name);count++}
function section(a,b){let i=script.indexOf(a),j=script.indexOf(b,i+a.length);if(i<0||j<0)throw Error('Missing '+a);return script.slice(i,j)}
function deferred(){let resolve,reject;let promise=new Promise((a,b)=>{resolve=a;reject=b});return{promise,resolve,reject}}
(async()=>{
let ctx=vm.createContext({});vm.runInContext(section('function validatedWebPrefs','try{webLocalPrefs='),ctx);
let prefs=ctx.validatedWebPrefs(JSON.parse('{"Accent":"bad","Animate":"false","Cards":false,"View":"List","__proto__":{"bad":1},"Extra":true}'),{Accent:'Purple',Animate:true,Cards:true});
check(prefs.Accent==='Purple'&&prefs.Animate===true&&prefs.Cards===false&&prefs.View==='List'&&!prefs.bad&&!prefs.Extra,'081 only allowed typed local display prefs retained');
function el(tag,text){return {tag,text,attrs:{},children:[],setAttribute(k,v){this.attrs[k]=v},append(x){this.children.push(x)}}}
ctx=vm.createContext({el});vm.runInContext(section('function choices','let torrentLoadBusy'),ctx);
let choice=ctx.choices([{value:'id1',label:'Readable client'}],'id1',()=>{},'Torrent client');
check(choice.attrs['aria-label']==='Torrent client'&&choice.children[0].value==='id1'&&choice.children[0].text==='Readable client','082 labelled control separates value from display name');
check(script.includes("q.setAttribute('aria-label','Search discovery title')")&&script.includes("q.setAttribute('aria-label','Search activity')")&&script.includes("search.setAttribute('aria-label','Search torrent names')"),'083 search controls have explicit labels (source wiring)');
ctx=vm.createContext({});vm.runInContext(section('function rate(','function torMatch'),ctx);
check(ctx.rate(-1)==='Unknown'&&ctx.rate(NaN)==='Unknown'&&ctx.rate(1048576)==='1.0 MiB/s','084 rates show invalid/negative values as unknown');
ctx=vm.createContext({});vm.runInContext(section('function torrentOptions','function webTorrents'),ctx);
let opts=ctx.torrentOptions([{Id:'abcdef111',Name:'Client'},{Id:'abcdef222',Name:'Client'}],'missing');
check(opts.current==='All'&&opts.options[1].value!==opts.options[2].value,'085 stable full torrent client IDs despite colliding display prefix; removed selection resets');
let pending=deferred(),draws=0,timers=[],browsed=0;const dCtx=vm.createContext({tab:'Discover',document:{hidden:false,addEventListener(){}},readOnly:false,discoverData:{busy:false},browserFetch:()=>pending.promise,draw:()=>draws++,browseDiscover:async()=>browsed++,extraMessage:'',setTimeout:(fn,ms)=>{timers.push({fn,ms});return timers.length},clearTimeout(){},location:{reload(){}}});
vm.runInContext(section('let discoverPoll=null','async function browseDiscover'),dCtx);
vm.runInContext("discoverDraft={query:'typed by user'}",dCtx);
let a=dCtx.loadDiscoverResults(false);pending.resolve({status:200,ok:true,json:async()=>({busy:true,query:'server old'})});await a;
check(vm.runInContext('discoverDraft.query',dCtx)==='typed by user','086 discovery poll retains in-progress user draft');
dCtx.document.hidden=true;vm.runInContext('stopDiscoverPoll();scheduleDiscoverPoll()',dCtx);check(vm.runInContext('discoverPoll===null',dCtx),'087 hidden dashboard cancels and does not schedule discovery polls');
let mCtx=vm.createContext({monitorLoading:false,monitorData:{old:true},monitorError:false,monitorAt:0,tab:'Analytics',browserFetch:()=>Promise.reject(Error('fixture unavailable')),location:{reload(){}},document:{querySelector:()=>null},draw:()=>draws++});
vm.runInContext(section('async function loadMonitoring','function webActionCentre'),mCtx);await mCtx.loadMonitoring();
check(mCtx.monitorData.old&&mCtx.monitorError&&!mCtx.monitorLoading&&script.includes('Showing last known samples.'),'088 monitoring failures retain snapshot and mark visible stale state');
ctx=vm.createContext({});vm.runInContext(section('function dailyCounts','function additionsChart'),ctx);
let items=Array.from({length:100000},(_,i)=>({Date:i%2?'2026-12-01':'2026-12-02'}));let counts=ctx.dailyCounts(items,['2026-12-01','2026-12-02','2026-12-03']);
check(counts.get('2026-12-01')===50000&&counts.get('2026-12-02')===50000&&counts.get('2026-12-03')===0,'089 single-pass chart aggregation exact for 100k fictional items');
ctx=vm.createContext({});vm.runInContext(section('function notificationRows','function notifyBrowser'),ctx);
let rows=ctx.notificationRows([null,{Category:'Library',At:'now',Message:'fixture'},{Category:'Untrusted',At:'later',Message:'bad'},{Category:'Downloads',At:0,Message:'malformed'}]);
check(rows.length===1&&ctx.notificationRows({}).length===0,'090 malformed notifications ignored instead of breaking dashboard');
console.log('Browser UX synthetic summary '+count+'/'+count+' passed');
})().catch(e=>{console.error(e);process.exitCode=1});

