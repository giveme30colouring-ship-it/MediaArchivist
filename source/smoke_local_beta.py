#!/usr/bin/env python3
"""Starts the exact built local-beta CLI and synthetic localhost providers. Never uses live data."""
import hashlib, collections, http.server, json, os, re, secrets, signal, socket, subprocess, sys, threading, time, urllib.error, urllib.parse, urllib.request
from pathlib import Path
password=secrets.token_hex(24)
keys={k:secrets.token_hex(16) for k in ("Jellyfin","Sonarr","Radarr")}
calls=[]; trap=0; redirect=False; failures=[]
class Mock(http.server.BaseHTTPRequestHandler):
    def log_message(self,*args): pass
    def do_GET(self):
        global trap
        p=urllib.parse.urlsplit(self.path); parts=p.path.strip('/').split('/',1)
        if p.path=="/trap":
            trap+=1; self.send_error(500);return
        if len(parts)!=2 or parts[0] not in keys: self.send_error(404);return
        kind,route=parts; key=keys[kind]
        if kind=="Jellyfin":
            auth='Token="'+key+'"' in self.headers.get('Authorization','') and self.headers.get('X-Api-Key') is None
        else:
            auth=self.headers.get('X-Api-Key')==key and self.headers.get('Authorization') is None
        calls.append((kind,route,auth))
        if not auth:self.send_error(401);return
        if kind=="Radarr" and redirect:
            self.send_response(302);self.send_header("Location","http://127.0.0.1:"+str(self.server.server_port)+"/trap");self.end_headers();return
        if kind=="Jellyfin" and route=="Users": data=[{"Id":"synthetic-id","Name":"Private fixture"}]
        elif kind=="Jellyfin" and route=="Items":
            data={"Items":[{"Id":"fixture-id","Name":"Synthetic <script>alert(1)</script> movie","Type":"Movie","DateCreated":"2026-12-25T00:00:00Z","Overview":"fixture-not-rendered","UserData":{"IsFavorite":True,"Played":False}}],"TotalRecordCount":1}
        elif kind!="Jellyfin" and route=="api/v3/calendar":
            if kind=="Sonarr":
                data=[{"id":1,"title":"Synthetic episode","seasonNumber":1,"episodeNumber":2,"airDateUtc":"2026-12-29T00:00:00Z","monitored":True,"hasFile":False,"series":{"title":"Fixture show","monitored":True}}]
            else:
                data=[{"id":2,"title":"Synthetic film","digitalRelease":"2026-12-30","monitored":True,"hasFile":False}]
        elif kind!="Jellyfin" and route=="api/v3/queue":
            data={"records":[{"id":1,"title":"Fixture download","size":1000,"sizeleft":500,"status":"downloading","timeleft":"00:10:00"}],"totalRecords":1}
        else:self.send_error(404);return
        body=json.dumps(data).encode();self.send_response(200);self.send_header("Content-Type","application/json");self.send_header("Content-Length",str(len(body)));self.end_headers();self.wfile.write(body)
    def do_POST(self): failures.append("unexpected provider write");self.send_error(405)
server=http.server.ThreadingHTTPServer(("127.0.0.1",0),Mock)
threading.Thread(target=server.serve_forever,daemon=True).start()
with socket.socket() as sock:
    sock.bind(("127.0.0.1",0)); port=sock.getsockname()[1]
origin="http://127.0.0.1:"+str(port)
env=os.environ.copy()
for k in list(env):
    if k.startswith("MEDIAARCHIVIST_"):env.pop(k)
env.update(MEDIAARCHIVIST_PORT=str(port),MEDIAARCHIVIST_PASSWORD=password,MEDIAARCHIVIST_JELLYFIN_PROFILE="synthetic-id")
for k,key in keys.items():
    env["MEDIAARCHIVIST_"+k.upper()+"_KEY"]=key
    env["MEDIAARCHIVIST_"+k.upper()+"_URL"]="http://127.0.0.1:"+str(server.server_port)+"/"+k+"/"
app=[sys.argv[1],sys.argv[2],"--serve-local"]
checks=[]
def check(ok,name):
    if not ok: raise AssertionError(name)
    checks.append(name); print("PASS",name,flush=True)
bad=env.copy();bad["MEDIAARCHIVIST_JELLYFIN_URL"]="http://192.0.2.1:8096/"
p=subprocess.run(app,env=bad,capture_output=True,timeout=5)
check(p.returncode==2 and not calls and not any(v.encode() in p.stdout+p.stderr for v in [password,*keys.values()]),"non-loopback rejected before network; no credentials disclosed")
bad=env.copy();bad["MEDIAARCHIVIST_PASSWORD"]="short"
p=subprocess.run(app,env=bad,capture_output=True,timeout=5)
check(p.returncode==2 and not calls,"short password refused before network")
class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self,*args,**kwargs): return None
client=urllib.request.build_opener(urllib.request.ProxyHandler({}),NoRedirect)
def request(path,headers=None,form=None,method=None):
    d=urllib.parse.urlencode(form).encode() if form is not None else None
    req=urllib.request.Request(origin+path,data=d,headers=headers or {},method=method)
    try:
        with client.open(req,timeout=5) as r:return r.status,r.headers,r.read().decode()
    except urllib.error.HTTPError as e:return e.code,e.headers,e.read().decode()
def cookie(h,name=None):
    for c in h.get_all("Set-Cookie") or []:
        if name is None or c.startswith(name+"="):return c.split(";",1)[0],c
    raise AssertionError("cookie missing")
def csrf(html):return re.search("name='csrf' value='([A-F0-9]{64})'",html).group(1)
proc=subprocess.Popen(app,env=env,stdout=subprocess.PIPE,stderr=subprocess.PIPE,text=True)
try:
    for i in range(100):
        if proc.poll() is not None: raise AssertionError("server stopped")
        try:
            code,h,body=request("/")
            if code==200:break
        except (OSError,urllib.error.URLError):time.sleep(.1)
    else: raise AssertionError("server did not start")
    check("READ-ONLY BETA" in body and "Sign in" in body,"actual published CLI serves local labeled beta")
    check(h.get("Cache-Control")=="no-store" and h.get("X-Content-Type-Options")=="nosniff" and "frame-ancestors 'none'" in h.get("Content-Security-Policy") and h.get("Server") is None,"response security headers")
    check("<h1>Media Archivist</h1>" in body and "0.3.6-beta.2" in body and "img-src 'self'" in h.get("Content-Security-Policy"),"spaced visible title and self-only image policy")
    provenance=json.loads((Path(__file__).resolve().parent.parent/"ARTWORK-PROVENANCE.json").read_text())
    for image in provenance["assets"]:
        with client.open(origin+"/assets/"+image["name"],timeout=5) as r:
            check(hashlib.sha256(r.read()).hexdigest()==image["sha256"] and r.headers.get("Content-Type") in ("image/png","image/x-icon"),"exact approved original: "+image["name"])
    check(request("/assets/unknown.png")[0]==401 and request("/assets/Archivist.png",{"Host":"example.invalid"})[0]==403,"artwork whitelist and literal Host guard")
    tok=csrf(body);c,raw=cookie(h)
    check("httponly" in raw.lower() and "samesite=strict" in raw.lower(),"CSRF cookie flags")
    check(request("/api/snapshot")[0]==401,"anonymous snapshot forbidden")
    check(request("/",{"Host":"example.invalid"})[0]==403,"wrong Host forbidden")
    check(request("/login",{"Cookie":c,"Origin":"https://example.invalid"},{"csrf":tok,"password":password})[0]==403,"wrong Origin forbidden")
    check(request("/login",{"Cookie":c,"Origin":origin},{"csrf":"bad","password":password})[0]==403,"wrong CSRF forbidden")
    check(request("/login",{"Cookie":c,"Origin":origin},{"csrf":tok,"password":"wrong"})[0]==403,"wrong password forbidden")
    code,h,_=request("/login",{"Cookie":c,"Origin":origin},{"csrf":tok,"password":password})
    check(code==303,"correct login permitted")
    session,raw=cookie(h,"mediaarchivist_linux_session")
    check("httponly" in raw.lower() and "samesite=strict" in raw.lower(),"session cookie flags")
    code,h,html=request("/",{"Cookie":session})
    check(code==200 and "Filter titles" in html and "not the full Windows app" in html,"actual authenticated beta dashboard UI")
    new,raw=cookie(h,"mediaarchivist_linux_csrf")
    check(new!=c,"CSRF rotated on sign in")
    tok=re.search('name="csrf" value="([A-F0-9]{64})"',html).group(1)
    nonce=re.search("script-src 'nonce-([^']+)'",h.get("Content-Security-Policy")).group(1)
    script=re.search(r'<script nonce="([^"]+)">(.*?)</script>',html,re.S)
    check(script and script.group(1)==nonce and "textContent" in script.group(2) and "innerHTML" not in script.group(2),"CSP nonce and text-only rendering")
    p=subprocess.run(["node","--check"],input=script.group(2),text=True,capture_output=True)
    check(p.returncode==0,"actual browser script parses")
    cookies=session+"; "+new
    for i in range(40):
        code,_,raw=request("/api/snapshot",{"Cookie":cookies})
        d=json.loads(raw)
        if d["generation"]>=1:break
        time.sleep(.25)
    check(code==200 and d["generation"]>=1,"background snapshot populated")
    check(d["counts"]=={"library":1,"favourites":1,"upcoming":2,"downloads":2} and not d["failures"],"three local providers mapped")
    check("Synthetic <script>alert(1)</script> movie" in raw and all(v not in raw for v in [password,*keys.values(),"127.0.0.1","fixture-not-rendered","synthetic-id","fixture-id"]),"no credential, endpoint, profile, raw id or overview exposure")
    check(all(x[2] for x in calls) and {x[0] for x in calls}==set(keys),"all mock provider requests used isolated auth")
    if os.environ.get("MEDIA_ARCHIVIST_BROWSER_QA")=="1":
        from playwright.sync_api import sync_playwright
        with sync_playwright() as pw:
            browser=pw.chromium.launch(executable_path="/usr/bin/chromium",headless=True,chromium_sandbox=True,args=["--disable-background-networking"])
            try:
                for width in (320,390,768,1440):
                    context=browser.new_context(viewport={"width":width,"height":900})
                    attempted=[]; errors=[]
                    def route(r):
                        if urllib.parse.urlsplit(r.request.url).netloc!=urllib.parse.urlsplit(origin).netloc:
                            attempted.append(r.request.url);r.abort()
                        else:r.continue_()
                    context.route("**/*",route)
                    context.add_cookies([{"name":session.split("=",1)[0],"value":session.split("=",1)[1],"url":origin}])
                    page=context.new_page()
                    page.on("pageerror",lambda e:errors.append(str(e)))
                    page.goto(origin,wait_until="networkidle")
                    page.locator("#stats .card").first.wait_for()
                    check(page.locator("h1").inner_text()=="Media Archivist" and page.evaluate("document.documentElement.scrollWidth<=innerWidth") and page.locator("header h1").evaluate("(e)=>e.scrollWidth<=e.clientWidth"),"real Chromium spaced title, no horizontal overflow: "+str(width))
                    page.locator("#stateMascot").evaluate("(e)=>e.decode()")
                    page.locator("header img").evaluate("(e)=>e.decode()")
                    check(page.locator("#stateMascot").get_attribute("src")=="/assets/Archivist-Happy.png" and page.locator("header img").get_attribute("src")=="/assets/Archivist.png","real Chromium exact original mascot state: "+str(width))
                    page.locator("#search").fill("NO MATCH FIXTURE")
                    check(page.get_by_text("No matching entries.").count()==5,"actual title filter: "+str(width))
                    check(not attempted and not errors,"zero external page attempts or JS errors: "+str(width))
                    context.close()
            finally:browser.close()
    before=len(calls)
    for path in ["/api/library/state","/api/discover/commit-add","/api/library/refresh","/api/interest"]:
        check(request(path,{"Cookie":cookies,"Origin":origin},{"csrf":tok})[0]==403,"read-only route blocked: "+path)
    check(len(calls)==before and not failures,"mutations made no provider requests")
    check(request("/api/unknown",{"Cookie":cookies})[0]==404,"unknown route fails closed")
    check(request("/api/snapshot",{"Cookie":cookies},method="DELETE")[0]==405,"DELETE refused")
    check(request("/logout",{"Cookie":cookies,"Origin":origin},{"csrf":tok})[0]==303,"sign out")
    check(request("/api/snapshot",{"Cookie":cookies})[0]==401,"session replay denied")
    # Verify fresh process's redirect refusal without waiting for 2 minute timer.
    proc.send_signal(signal.SIGTERM); stdout,stderr=proc.communicate(timeout=10)
    check(proc.returncode==0 and all(v not in stdout+stderr for v in [password,*keys.values()]),"clean shutdown and no secret in logs")
    redirect=True; calls.clear(); proc=subprocess.Popen(app,env=env,stdout=subprocess.PIPE,stderr=subprocess.PIPE,text=True)
    for i in range(100):
        if proc.poll() is not None: raise AssertionError("redirect test stopped")
        try:
            code,h,body=request("/")
            if code==200:break
        except (OSError,urllib.error.URLError):time.sleep(.1)
    tok=csrf(body);c,_=cookie(h)
    code,h,_=request("/login",{"Cookie":c,"Origin":origin},{"csrf":tok,"password":password})
    session,_=cookie(h,"mediaarchivist_linux_session")
    for i in range(40):
        code,_,raw=request("/api/snapshot",{"Cookie":session})
        d=json.loads(raw)
        if d["generation"]>=1:break
        time.sleep(.25)
    check(d["failures"]==[{"provider":"Radarr","problem":"Status"}] and trap==0 and d["counts"]["library"]==1,"redirect denied, unaffected providers retained")
    check(not failures and all(x[2] for x in calls),"second process provider-only read requests")
finally:
    if proc.poll() is None:
        proc.send_signal(signal.SIGTERM)
        try:proc.communicate(timeout=10)
        except subprocess.TimeoutExpired:proc.kill();proc.communicate()
    server.shutdown()
print("PASS",len(checks),"/",len(checks),"checks; actual CLI with synthetic localhost HTTP providers; no live provider access; browser render only when MEDIA_ARCHIVIST_BROWSER_QA=1.")
