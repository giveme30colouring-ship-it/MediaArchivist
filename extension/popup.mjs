import {parseServer, configuredServer, viewUrl} from './urls.mjs';
export const STORAGE_KEY='mediaArchivistServer';
export async function initPopup(doc=globalThis.document,api=globalThis.chrome) {
  const byId=id=>doc.getElementById(id);
  const form=byId('setup'), input=byId('server'), confirm=byId('http-confirm'), row=byId('http-confirm-row');
  const dashboard=byId('dashboard'), calendar=byId('calendar'), saved=byId('saved-origin'), label=byId('configured-label');
  const clear=byId('clear'), save=byId('save'), msg=byId('message');
  let current=null,busy=false;
  function message(text,error=false) {msg.textContent=text;msg.classList.toggle('error',error);}
  function syncHttp() {
    const http=/^http:\/\//i.test(input.value.trim());
    row.hidden=!http;
    if(!http) confirm.checked=false;
  }
  function render() {
    dashboard.disabled=calendar.disabled=clear.disabled=busy||!current;
    input.disabled=confirm.disabled=save.disabled=busy;
    saved.textContent=current?.origin ?? 'No server saved';
    label.textContent=current?'Address saved':'Not configured';
    label.classList.toggle('ready',!!current);
  }
  async function guarded(task) {
    if(busy) return;
    busy=true; render();
    try { await task(); } catch (error) { message(error instanceof Error?error.message:'Could not complete this action.',true); }
    finally { busy=false;render(); }
  }
  input.addEventListener('input',()=>{confirm.checked=false;syncHttp();message('');});
  form.addEventListener('submit',event=>{
    event.preventDefault();
    return guarded(async()=>{
      const parsed=parseServer(input.value,{allowHttp:confirm.checked});
      await api.storage.local.set({[STORAGE_KEY]:parsed});
      current=parsed;
      input.value=parsed.origin;syncHttp();
      message('Server address saved locally.');
    });
  });
  clear.addEventListener('click',()=>guarded(async()=>{
    await api.storage.local.remove(STORAGE_KEY);
    current=null;input.value='';confirm.checked=false;syncHttp();message('Server address forgotten.');
  }));
  const open=view=>guarded(async()=>{
    const latest=await api.storage.local.get(STORAGE_KEY);
    current=configuredServer(latest[STORAGE_KEY]);
    await api.tabs.create({url:viewUrl(current,view)});
    message('Opened your server in a new tab.');
  });
  dashboard.addEventListener('click',()=>open('dashboard'));
  calendar.addEventListener('click',()=>open('calendar'));
  render();
  await guarded(async()=>{
    const data=await api.storage.local.get(STORAGE_KEY);
    current=configuredServer(data[STORAGE_KEY]);
    if(current){input.value=current.origin;confirm.checked=current.http;syncHttp();}
    else if(data[STORAGE_KEY]) message('The saved address was invalid. Please enter it again.',true);
    else syncHttp();
  });
}
if(typeof document!=='undefined' && typeof chrome!=='undefined') initPopup().catch(()=>{
  const message=document.getElementById('message');
  if(message){message.textContent='Could not initialise the companion. Close and reopen it.';message.classList.add('error');}
});
