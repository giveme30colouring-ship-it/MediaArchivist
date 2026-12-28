using System.Collections.Concurrent;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http.Features;
using System.Text.Encodings.Web;
using System.Globalization;

if(!OperatingSystem.IsLinux() || args.Length!=1 || args[0]!="--serve-local")
{
    Console.Error.WriteLine("Media Archivist Linux read-only beta: run with --serve-local on Linux. See README.");
    return 2;
}
static string Required(string name) => Environment.GetEnvironmentVariable("MEDIAARCHIVIST_"+name)
    ?? throw new InvalidOperationException("Missing MEDIAARCHIVIST_"+name);
static string Token()=>Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
static bool Equal(string? a,string? b)=>a is not null&&b is not null&&CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(a),Encoding.ASCII.GetBytes(b));
static string Short(string? s,int n=256)=>string.IsNullOrEmpty(s)?"":s[..Math.Min(n,s.Length)];
int port; string hash; FixtureProviderConfig jc,sc,rc;
try
{
    port=int.Parse(Required("PORT"),CultureInfo.InvariantCulture);
    if(port is <1024 or >65535) throw new InvalidOperationException();
    var password=Required("PASSWORD");
    if(password.Length is <16 or >256||password.Any(char.IsControl))throw new InvalidOperationException();
    hash=WebAuth.HashWebPassword(password); // No password or provider tokens are logged or stored on disk.
    FixtureProviderConfig Config(ProviderKind k) {
        var prefix=k.ToString().ToUpperInvariant();
        return new(k,new Uri(Required(prefix+"_URL")),Required(prefix+"_KEY"),k==ProviderKind.Jellyfin?Required("JELLYFIN_PROFILE"):null);
    }
    jc=Config(ProviderKind.Jellyfin);sc=Config(ProviderKind.Sonarr);rc=Config(ProviderKind.Radarr);
}
catch(Exception) { Console.Error.WriteLine("Invalid or missing local beta configuration. Use literal http://127.0.0.1:PORT/ provider addresses, explicit keys/profile, dashboard port and unique password. Read README.");return 2; }
using var j=new ProviderReader(jc,TimeSpan.FromSeconds(8));
using var s=new ProviderReader(sc,TimeSpan.FromSeconds(8));
using var r=new ProviderReader(rc,TimeSpan.FromSeconds(8));
var snapshots=new ProviderSnapshotReader(j,s,r);
using var stop=new CancellationTokenSource();
string refreshWarning="";
async Task RefreshLoop()
{
    while(!stop.IsCancellationRequested)
    {
        try {
            using var limit=CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
            limit.CancelAfter(TimeSpan.FromSeconds(30));
            await snapshots.RefreshAsync(DateOnly.FromDateTime(DateTime.Now),limit.Token);
            Volatile.Write(ref refreshWarning,"");
        } catch(OperationCanceledException) { if(!stop.IsCancellationRequested)Volatile.Write(ref refreshWarning,"Refresh timed out; last-known snapshot retained."); } catch(Exception) { Volatile.Write(ref refreshWarning,"Refresh did not complete; last-known snapshot retained.");Console.Error.WriteLine("Refresh did not complete; last-known snapshot retained."); }
        try{await Task.Delay(TimeSpan.FromMinutes(2),stop.Token);}catch(OperationCanceledException){break;}
    }
}
var b=WebApplication.CreateSlimBuilder(Array.Empty<string>());b.Logging.ClearProviders();
b.WebHost.ConfigureKestrel(o=>{
    o.Listen(IPAddress.Loopback,port);o.AddServerHeader=false;
    o.Limits.MaxRequestBodySize=4096;o.Limits.MaxRequestHeadersTotalSize=8192;
    o.Limits.MaxRequestHeaderCount=32;o.Limits.RequestHeadersTimeout=TimeSpan.FromSeconds(10);
});
b.Services.Configure<FormOptions>(o=>{o.ValueCountLimit=2;o.ValueLengthLimit=300;o.KeyLengthLimit=32;});
await using var app=b.Build();
string origin="http://127.0.0.1:"+port.ToString(CultureInfo.InvariantCulture);
const string sessionName="mediaarchivist_linux_session", csrfName="mediaarchivist_linux_csrf";
var artworkNames=new[]{"Archivist.png","Archivist-Busy.png","Archivist-Happy.png","Archivist-Relaxed.png","Archivist-Searching.png","Archivist-Warning.png","MediaArchivist.ico"};
var artwork=artworkNames.ToDictionary(n=>"/assets/"+n,n=>Path.Combine(AppContext.BaseDirectory,"assets",n),StringComparer.Ordinal);
if(artwork.Values.Any(p=>!File.Exists(p))){Console.Error.WriteLine("Bundled artwork missing; extract the complete beta package.");return 2;}
var csrfTokens=new ConcurrentDictionary<string,DateTimeOffset>(StringComparer.Ordinal);
var sessions=new ConcurrentDictionary<string,DateTimeOffset>(StringComparer.Ordinal);
object authLock=new(),tokenLock=new();int attempts=0; DateTimeOffset resets=DateTimeOffset.MinValue;
CookieOptions Cookie(TimeSpan age)=>new(){HttpOnly=true,SameSite=SameSiteMode.Strict,Path="/",MaxAge=age,Secure=false};
async Task Reply(HttpContext c,int status,string body,string type="text/plain; charset=utf-8") {c.Response.StatusCode=status;c.Response.ContentType=type;await c.Response.WriteAsync(body);}
string Csrf(HttpContext c) {
    lock(tokenLock){
      if(c.Request.Cookies.TryGetValue(csrfName,out var existing)&&csrfTokens.TryGetValue(existing,out var expiry)&&expiry>DateTimeOffset.UtcNow)return existing;
      foreach(var x in csrfTokens)if(x.Value<=DateTimeOffset.UtcNow)csrfTokens.TryRemove(x.Key,out _);
      if(csrfTokens.Count>=64) return "";
      var token=Token();csrfTokens[token]=DateTimeOffset.UtcNow.AddHours(8);
      c.Response.Cookies.Append(csrfName,token,Cookie(TimeSpan.FromHours(8)));return token;
    }
}
string Page(string body,string nonce)=>"""
<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Media Archivist Linux · Read-only beta</title><link rel="icon" type="image/x-icon" href="/assets/MediaArchivist.ico"><style>
*{box-sizing:border-box}body{margin:0;color:#eeeaf5;background:#15121e;font:16px system-ui;line-height:1.5}header,main{max-width:1100px;margin:auto;padding:20px}header{border-bottom:1px solid #544667;display:flex;gap:12px;align-items:center}header img{flex:none;object-fit:contain}header div{min-width:0}h1{color:#c6afff;font-size:clamp(19px,3.1vw,34px);margin:0;white-space:nowrap}.state{display:flex;align-items:center;gap:12px}.state img{flex:none;object-fit:contain}small{color:#d2c3eb}form{margin:0}input,button{font:inherit;color:inherit;border:1px solid #75618e;border-radius:8px;padding:10px;background:#332843}button{cursor:pointer}label{display:block;margin:10px 0}.card{border:1px solid #493a61;background:#211a30;border-radius:10px;padding:16px;margin:10px 0}.grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(180px,1fr));gap:10px}.title{font-weight:650}.row{border-top:1px solid #493a61;padding:10px 0;overflow-wrap:anywhere}#status{color:#ffdb90}h2{margin-top:0}#search{width:100%}p{overflow-wrap:anywhere}
</style></head><body><header><img src="/assets/Archivist.png" alt="Media Archivist mascot" width="58" height="58"><div><h1>Media Archivist</h1><small>LINUX · READ-ONLY BETA · 0.3.6-beta.2 · LOCALHOST ONLY</small></div></header><main>
"""+body+"</main></body></html>";
string Login(string token)=>Page("<section class='card'><h2>Sign in</h2><p>Use the dashboard password set when you started this local beta.</p><form method='post' action='/login'><input type='hidden' name='csrf' value='"+token+"'><label>Password<br><input name='password' type='password' minlength='16' maxlength='256' required autocomplete='current-password'></label><button>Sign in</button></form></section>","");
string Dashboard(string token,string nonce)=>Page("""
<section class="card"><p>This early Linux edition reads Jellyfin, Sonarr and Radarr on the same computer. It never modifies media, downloads or settings. It is not the full Windows app.</p><div class="state"><img id="stateMascot" src="/assets/Archivist-Searching.png" width="44" height="44" alt=""><p id="status" role="status">Loading local snapshot…</p></div><form action="/logout" method="post"><input type="hidden" name="csrf" value="
"""+token+"""
"><button>Sign out</button></form></section><div id="stats" class="grid"></div><section class="card"><label for="search">Filter titles</label><input id="search" type="search" placeholder="Search local dashboard titles"></section><div id="data"></div>
<script nonce="
"""+nonce+"""
">
"use strict";
const $=id=>document.getElementById(id);
let current=null;
function el(tag,text,cls){const n=document.createElement(tag);n.textContent=text; if(cls)n.className=cls;return n;}
function mascot(state){
 const allowed={busy:"Busy",happy:"Happy",relaxed:"Relaxed",searching:"Searching",warning:"Warning"};
 $("stateMascot").src="/assets/Archivist-"+allowed[state]+".png";
}
function draw(){
  if(!current)return;
  mascot(current.failures.length||current.refreshWarning?"warning":current.generation===0?"searching":current.counts.library?"happy":"relaxed");
  const q=$("search").value.toLowerCase();
  $("status").textContent="Snapshot "+current.generation+" • "+(current.generation===0?"Still connecting":new Date(current.observedAt).toLocaleString())+(current.failures.length?" • Last-known data: "+current.failures.map(x=>x.provider+" "+x.problem).join(", "):"")+(current.refreshWarning?" • "+current.refreshWarning:"");
  $("stats").replaceChildren();
  for (const [k,v] of Object.entries(current.counts)) {$("stats").append(el("div",k+" · "+v,"card"));}
  $("data").replaceChildren();
  for(const [name,items] of Object.entries(current.sections)){
    const section=el("section","","card");section.append(el("h2",name));
    const filtered=items.filter(x=>(x.name+" "+x.detail).toLowerCase().includes(q));
    if(!filtered.length)section.append(el("p","No matching entries."));
    for(const x of filtered){const row=el("div","","row");row.append(el("div",x.name,"title"),el("small",[x.kind,x.quality,x.date,x.detail].filter(Boolean).join(" · ")));section.append(row);}
    $("data").append(section);
  }
}
async function refresh(){
 mascot("busy");
 try{const r=await fetch("/api/snapshot",{cache:"no-store"});if(r.status===401){location.reload();return;} if(!r.ok)throw Error();current=await r.json();draw();}
 catch{mascot("warning");$("status").textContent="Could not reach local dashboard. Check the terminal.";}
}
$("search").addEventListener("input",draw);refresh();setInterval(refresh,30000);
</script>
""",nonce);
app.Run(async c=>{
    var req=c.Request;var headers=c.Response.Headers;string nonce=Token();string path=req.Path.Value??"";
    headers.CacheControl="no-store";headers.XContentTypeOptions="nosniff";headers.XFrameOptions="DENY";
    headers["Referrer-Policy"]="no-referrer";
    headers["Permissions-Policy"]="camera=(), microphone=(), geolocation=(), payment=()";
    headers.ContentSecurityPolicy="default-src 'none'; style-src 'unsafe-inline'; script-src 'nonce-"+nonce+"'; connect-src 'self'; img-src 'self'; form-action 'self'; frame-ancestors 'none'; base-uri 'none'";
    if(!Equals(c.Connection.RemoteIpAddress,IPAddress.Loopback)||req.Host.Value!=new Uri(origin).Authority){await Reply(c,403,"Literal localhost only");return;}
    if(HttpMethods.IsGet(req.Method)&&artwork.TryGetValue(path,out var artPath)){
        c.Response.ContentType=path.EndsWith(".ico",StringComparison.Ordinal)?"image/x-icon":"image/png";
        await c.Response.SendFileAsync(artPath);return;
    }
    bool authorized=req.Cookies.TryGetValue(sessionName,out var sid)&&sessions.TryGetValue(sid,out var until)&&until>DateTimeOffset.UtcNow;
    if(HttpMethods.IsPost(req.Method)){
        if(path!="/login"&&!authorized){await Reply(c,401,"Authentication required");return;}
        if(path!="/login"&&path!="/logout"){await Reply(c,403,"Read-only beta");return;}
        if(!string.Equals(req.Headers.Origin,origin,StringComparison.Ordinal)||!req.HasFormContentType||!req.Cookies.TryGetValue(csrfName,out var token)||!csrfTokens.TryGetValue(token,out var expiry)||expiry<=DateTimeOffset.UtcNow){await Reply(c,403,"Origin or CSRF rejected");return;}
        IFormCollection form;
        try{form=await req.ReadFormAsync();}catch(Exception e) when(e is InvalidDataException or BadHttpRequestException){await Reply(c,400,"Invalid request");return;}
        if(form["csrf"].Count!=1||!Equal(form["csrf"],token)){await Reply(c,403,"CSRF rejected");return;}
        if(path=="/login"){
            string? newsid=null;int status;
            lock(authLock){
               if(DateTimeOffset.UtcNow>=resets){attempts=0;resets=DateTimeOffset.UtcNow.AddMinutes(2);}
               if(attempts>=5){status=429;}
               else if(form["password"].Count!=1||!WebAuth.VerifyWebPassword(form["password"].ToString(),hash)){attempts++;status=403;}
               else{sessions.Clear();newsid=Token();sessions[newsid]=DateTimeOffset.UtcNow.AddMinutes(30);attempts=0;status=303;}
            }
            if(newsid is null){await Reply(c,status,"Sign-in rejected; reload after two minutes if locked.");return;}
            // Rotate CSRF after sign-in; a stale unauthenticated form won't be reused.
            csrfTokens.TryRemove(token,out _);c.Response.Cookies.Delete(csrfName,Cookie(TimeSpan.Zero));
            c.Response.Cookies.Append(sessionName,newsid,Cookie(TimeSpan.FromMinutes(30)));headers.Location="/";await Reply(c,303,"");return;
        }
        sessions.TryRemove(sid!,out _);csrfTokens.TryRemove(token,out _);c.Response.Cookies.Delete(sessionName,Cookie(TimeSpan.Zero));c.Response.Cookies.Delete(csrfName,Cookie(TimeSpan.Zero));headers.Location="/";await Reply(c,303,"");return;
    }
    if(!HttpMethods.IsGet(req.Method)){await Reply(c,405,"Method not allowed");return;}
    if(path=="/"){
        var token=Csrf(c);if(token==""){await Reply(c,429,"Too many sessions; restart this local beta if needed.");return;}
        await Reply(c,200,authorized?Dashboard(token,nonce):Login(token),"text/html; charset=utf-8");return;}
    if(!authorized){await Reply(c,401,"Authentication required");return;}
    if(path=="/api/snapshot"){
        var x=snapshots.Current;
        object[] Rows(IEnumerable<Media> input)=>input.Take(400).Select(m=>(object)new{name=Short(m.Name),detail=Short(m.Detail,500),kind=Short(m.Kind,32),quality=Short(m.Quality,80),date=m.Date==default?"":m.Date.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture)}).ToArray();
        // No raw provider root, credentials, URLs, profiles, image links, metadata overview, or provider identifiers.
        await c.Response.WriteAsJsonAsync(new {generation=x.Generation,observedAt=x.ObservedAt,refreshWarning=Volatile.Read(ref refreshWarning),failures=x.Failures.Select(f=>new{provider=f.Provider.ToString(),problem=f.Problem.ToString()}),counts=new {library=x.Jellyfin.Media.Count,favourites=x.Jellyfin.Favorites.Count,upcoming=x.Sonarr.Calendar.Upcoming.Count+x.Radarr.Calendar.Upcoming.Count,downloads=x.Sonarr.Queue.Count+x.Radarr.Queue.Count},sections=new Dictionary<string,object[]>{{"Library (first 400)",Rows(x.Jellyfin.Media)},{"Favourites (first 200)",Rows(x.Jellyfin.Favorites)},{"Upcoming (first 400)",Rows(x.Sonarr.Calendar.Upcoming.Concat(x.Radarr.Calendar.Upcoming))},{"Missing (first 400)",Rows(x.Sonarr.Calendar.Missing.Concat(x.Radarr.Calendar.Missing))},{"Queue (first 400)",Rows(x.Sonarr.Queue.Concat(x.Radarr.Queue))}}});return;
    }
    await Reply(c,404,"Not implemented in read-only beta");
});
await app.StartAsync();
try {
    var addresses=app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses;
    if(addresses.Count!=1||addresses.Single()!=origin){Console.Error.WriteLine("Unexpected bind refused");return 2;}
    Console.WriteLine("Media Archivist Linux read-only beta: "+origin+"/ (localhost only; no remote access).");
    var refresh=RefreshLoop();
    try{await app.WaitForShutdownAsync();}finally{stop.Cancel();await refresh;}
}finally{await app.StopAsync();}
return 0;
