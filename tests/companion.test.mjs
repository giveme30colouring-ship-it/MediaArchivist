import test from 'node:test';
import assert from 'node:assert/strict';
import {readFile} from 'node:fs/promises';
import {parseServer,configuredServer,viewUrl} from '../extension/urls.mjs';
import {initPopup,STORAGE_KEY} from '../extension/popup.mjs';

const secure='https://media.example.local:8443';
const privateOrigin='http://192.168.1.33:8097';
test('normal HTTPS root canonicalizes safe scheme, case and port',()=>{
  assert.deepEqual(parseServer('  HTTPS://Media.Example.Local:443/ '),{origin:'https://media.example.local',http:false});
  assert.deepEqual(parseServer(secure),{origin:secure,http:false});
  assert.deepEqual(parseServer('https://[fd00::12]:8097'),{origin:'https://[fd00::12]:8097',http:false});
});
for(const host of ['localhost','127.0.0.1','10.0.0.1','172.16.1.2','172.31.9.5','192.168.0.12','[::1]','[fd12::100]','[fc00::7]']){
  test('private HTTP requires deliberate consent: '+host,()=>{
    const url='http://'+host+':8097';
    assert.throws(()=>parseServer(url),/Confirm/);
    assert.deepEqual(parseServer(url,{allowHttp:true}),{origin:url,http:true});
  });
}
for(const value of ['', 'example.com', 'javascript:alert(1)', 'data:text/html,abc','file:///tmp/sample',
  'https:///media.example','https://user:secret@example.com','https://user@example.com',
  'https://example.com/x','https://example.com/./','https://example.com/x/..',
  'https://example.com?token=abc','https://example.com?','https://example.com#',
  'https://example.com/#calendar','https://exa mple.com','https://example.com:0',
  'https://example.com:','https://example.com:65536','https://%65xample.com',
  'https://example.com.','https://0.0.0.0','https://[::]','https://-example.com',
  'https://example.com\\evil', 'https://127.1','https://0x7f000001','https://2130706433',
  'http://8.8.8.8','http://example.com','http://192.169.0.1','http://172.15.0.1',
  'http://172.32.0.1','http://100.64.0.1','http://[::ffff:192.168.1.1]','http://[2001:db8::3]',
  'http://[fe80::1]','http://my-media.local','https://localhost:bad']){
  test('reject unsafe or non-root input: '+value,()=>assert.throws(()=>parseServer(value,{allowHttp:true})));
}
test('only verified saved origins and known views can be opened',()=>{
  assert.equal(viewUrl({origin:secure,http:false},'dashboard'),secure+'/');
  assert.equal(viewUrl({origin:privateOrigin,http:true},'calendar'),privateOrigin+'/#calendar');
  assert.equal(configuredServer({origin:privateOrigin,http:false}),null);
  assert.equal(configuredServer({origin:'https://example.com/',http:false}),null);
  assert.equal(configuredServer({origin:'data:text/html,x',http:false}),null);
  assert.equal(configuredServer({origin:secure,http:'false'}),null);
  assert.throws(()=>viewUrl({origin:secure,http:false},'https://evil.invalid'));
});

const ids='setup server http-confirm http-confirm-row dashboard calendar saved-origin configured-label clear save message'.split(' ');
function fakeUI(seed=null){
  const data=seed?{[STORAGE_KEY]:seed}:{}, opened=[];
  function element(){
    const listeners={}, classes=new Set();
    return {value:'',checked:false,hidden:false,disabled:false,textContent:'',
      classList:{toggle(c,value){value?classes.add(c):classes.delete(c)},contains(c){return classes.has(c)}},
      addEventListener(name,f){listeners[name]=f},async fire(name){return listeners[name]({preventDefault(){}})}};
  }
  const doc={};
  for(const id of ids) doc[id]=element();
  const api={storage:{local:{async get(key){return {[key]:data[key]}},async set(values){Object.assign(data,values)},async remove(key){delete data[key]}}},
    tabs:{async create({url}){opened.push(url)}}};
  return {doc:{getElementById:id=>doc[id]},ui:doc,api,data,opened};
}
test('popup first-use, save, open and forget through mocked Chrome APIs',async()=>{
  const {doc,ui,api,data,opened}=fakeUI();
  await initPopup(doc,api);
  assert.equal(ui.dashboard.disabled,true);
  assert.equal(ui.calendar.disabled,true);
  assert.deepEqual(opened,[]);
  ui.server.value=secure; await ui.server.fire('input'); await ui.setup.fire('submit');
  assert.deepEqual(data[STORAGE_KEY],{origin:secure,http:false});
  assert.equal(ui.dashboard.disabled,false);
  assert.equal(ui['saved-origin'].textContent,secure);
  assert.equal(ui['configured-label'].textContent,'Address saved');
  assert.deepEqual(opened,[]); // saving never navigates
  await ui.dashboard.fire('click');await ui.calendar.fire('click');
  assert.deepEqual(opened,[secure+'/',secure+'/#calendar']);
  await ui.clear.fire('click');
  assert.equal(ui.dashboard.disabled,true);
  assert.equal(data[STORAGE_KEY],undefined);
  assert.equal(ui.server.value,'');
});
test('HTTP acknowledgement, edit resets consent, and reload restores saved destination',async()=>{
  const {doc,ui,api,data,opened}=fakeUI();
  await initPopup(doc,api);
  ui.server.value=privateOrigin;await ui.server.fire('input');
  assert.equal(ui['http-confirm-row'].hidden,false);
  await ui.setup.fire('submit');
  assert.equal(ui.message.classList.contains('error'),true);
  assert.equal(data[STORAGE_KEY],undefined);
  ui['http-confirm'].checked=true;await ui.setup.fire('submit');
  assert.deepEqual(data[STORAGE_KEY],{origin:privateOrigin,http:true});
  const restored=fakeUI(data[STORAGE_KEY]);
  await initPopup(restored.doc,restored.api);
  assert.equal(restored.ui['http-confirm'].checked,true);
  assert.equal(restored.ui.server.value,privateOrigin);
  assert.equal(restored.ui.dashboard.disabled,false);
  restored.ui.server.value='http://192.168.1.34:8097';await restored.ui.server.fire('input');
  assert.equal(restored.ui['http-confirm'].checked,false);
  await restored.ui.setup.fire('submit');
  assert.deepEqual(restored.data[STORAGE_KEY],{origin:privateOrigin,http:true});
  assert.deepEqual(opened,[]);
});
test('failed storage write preserves current configuration, stale invalid data never launches',async()=>{
  const {doc,ui,api,data,opened}=fakeUI({origin:secure,http:false});
  await initPopup(doc,api);
  ui.server.value='https://new.example.local';
  api.storage.local.set=async()=>{throw new Error('Storage unavailable')};
  await ui.setup.fire('submit');
  assert.match(ui.message.textContent,/Storage unavailable/);
  assert.equal(ui['saved-origin'].textContent,secure);
  data[STORAGE_KEY]={origin:'https://user:secret@example.com',http:false};
  await ui.dashboard.fire('click');
  assert.equal(opened.length,0);
  assert.equal(ui.dashboard.disabled,true);
  assert.equal(ui.message.classList.contains('error'),true);
});
test('manifest requests only local storage; no host permissions, scripts, remote execution or network',async()=>{
  const m=JSON.parse(await readFile(new URL('../extension/manifest.json',import.meta.url)));
  assert.equal(m.manifest_version,3);
  assert.deepEqual(m.permissions,['storage']);
  assert.equal(m.version,'0.1.0');
  assert.match(m.version_name,/developer source beta/);
  for(const key of ['host_permissions','optional_host_permissions','content_scripts','background','externally_connectable','web_accessible_resources']) assert.equal(key in m,false);
  assert.equal(m.action.default_popup,'popup.html');
  assert.equal(m.options_ui.page,'popup.html');
  assert.match(m.content_security_policy.extension_pages,/connect-src 'none'/);
  assert.deepEqual(Object.keys(m.icons),['16','32','48','128']);
  const html=await readFile(new URL('../extension/popup.html',import.meta.url),'utf8');
  for (const id of ids) assert.match(html,new RegExp('id="'+id+'"'));
  assert.doesNotMatch(html,/<script(?![^>]*src=)/i);
  assert.doesNotMatch(html,/\son[a-z]+=/i);
  for(const js of ['popup.mjs','urls.mjs']){
    const src=await readFile(new URL('../extension/'+js,import.meta.url),'utf8');
    assert.doesNotMatch(src,/\b(?:fetch|XMLHttpRequest|WebSocket|sendBeacon|eval|Function)\s*\(/);
    assert.doesNotMatch(src,/chrome\.(?:cookies|webRequest|scripting)/);
  }
  for(const [size,path] of Object.entries(m.icons)){
    const png=await readFile(new URL('../extension/'+path,import.meta.url));
    assert.equal(png.subarray(0,8).toString('hex'),'89504e470d0a1a0a');
    assert.equal(png.readUInt32BE(16),Number(size));assert.equal(png.readUInt32BE(20),Number(size));
  }
});
