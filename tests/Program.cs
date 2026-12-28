using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Diagnostics;

var failures=0;var checks=0;
void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL "+label);}else Console.WriteLine("PASS "+label);}
async Task Reject<T>(Func<Task> call,string label) where T:Exception {try{await call();Check(false,label);}catch(T){Check(true,label);}catch(Exception e){Check(false,label+" (unexpected "+e.GetType().Name+")");}}
using var server=new TcpListener(IPAddress.Loopback,0);
server.Start();
var baseUrl="http://127.0.0.1:"+((IPEndPoint)server.LocalEndpoint).Port;
var seen=new List<string>();
using var done=new CancellationTokenSource();
var serverTask=Task.Run(async()=>{
  while(!done.IsCancellationRequested){
    TcpClient conn;try{conn=await server.AcceptTcpClientAsync(done.Token);}catch(OperationCanceledException){break;}
    _=Task.Run(async()=>{using(conn){try{var stream=conn.GetStream();using var reader=new StreamReader(stream,Encoding.ASCII,false,1024,true);var first=await reader.ReadLineAsync();if(first==null)return;
      var request=first;string? line;while(!string.IsNullOrEmpty(line=await reader.ReadLineAsync()))request+="\n"+line;lock(seen)seen.Add(request);var path=first.Split(' ')[1];
      async Task Send(string s)=>await stream.WriteAsync(Encoding.ASCII.GetBytes(s));
      if(path=="/redirect"){await Send("HTTP/1.1 302 Found\r\nLocation: "+baseUrl+"/trap\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");}
      else if(path=="/large-length"){await Send("HTTP/1.1 200 OK\r\nContent-Length: 5000\r\nConnection: close\r\n\r\n");}
      else if(path=="/large-chunk"){await Send("HTTP/1.1 200 OK\r\nTransfer-Encoding: chunked\r\nConnection: close\r\n\r\n400\r\n"+new string('x',1024)+"\r\n0\r\n\r\n");}
      else if(path=="/empty"){await Send("HTTP/1.1 200 OK\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");}
      else if(path=="/no-content"){await Send("HTTP/1.1 204 No Content\r\nConnection: close\r\n\r\n");}
      else if(path=="/scalar"||path=="/malformed"||path=="/Items"||path=="/api/v3/queue"||path=="/api/v3/calendar"||path=="/Users"||path=="/prefix/Items"){var body=path switch{"/scalar"=>"false","/malformed"=>"not-json","/Items"=>"{}","/prefix/Items"=>"{\"Items\":[]}","/api/v3/queue"=>"{\"records\":[null]}","/api/v3/calendar"=>"{}","/Users"=>"[]",_=>"{}"};await Send("HTTP/1.1 200 OK\r\nContent-Length: "+Encoding.ASCII.GetByteCount(body)+"\r\nConnection: close\r\n\r\n"+body);}
      else if(path=="/img-png"||path=="/img-mismatch"||path=="/img-large"||path=="/img-slow"){
          byte[] fixture=new byte[]{137,80,78,71,13,10,26,10,0,0,0,13,73,72,68,82,0,0,0,1,0,0,0,1,8,2,0,0,0,0,0,0,0};
          if(path=="/img-large"){await Send("HTTP/1.1 200 OK\r\nContent-Type: image/png\r\nContent-Length: 5000\r\nConnection: close\r\n\r\n");}
          else{await Send("HTTP/1.1 200 OK\r\nContent-Type: "+(path=="/img-mismatch"?"image/jpeg":"image/png")+"\r\nContent-Length: 33\r\nConnection: close\r\n\r\n");
            if(path=="/img-slow")await Task.Delay(2000);
            await stream.WriteAsync(fixture);}
      }
      else if(path=="/api/v3/movie"){string body="[{\"id\":1,\"tmdbId\":123}]";await Send("HTTP/1.1 200 OK\r\nContent-Length: "+Encoding.ASCII.GetByteCount(body)+"\r\nConnection: close\r\n\r\n"+body);}
      else if(path=="/api/v3/series"){await Send("HTTP/1.1 200 OK\r\nContent-Length: 2\r\nConnection: close\r\n\r\n{}");}
      else if(path=="/slow"){await Send("HTTP/1.1 200 OK\r\nContent-Length: 2\r\nConnection: close\r\n\r\n");await Task.Delay(2000);await Send("{}");}
      else {await Send("HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: 11\r\nConnection: close\r\n\r\n{\"ok\":true}");}
    }catch(IOException){}catch(SocketException){} }});
  }
});
using var http=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false}){Timeout=TimeSpan.FromSeconds(3)};
Check(ProviderInterop.ValidateRequestUri(baseUrl+"/prefix/Items?UserId=test").AbsolutePath=="/prefix/Items","R01 accepts base path and query");
foreach(var bad in new[]{"file:///C:/private.json","ftp://localhost/thefile","http://user:pass@localhost:8080/Items","http://localhost:8080/Items#token","relative/Items"}) await Reject<ArgumentException>(()=>ProviderInterop.RequestJsonAsync(http,bad,"test",true),"R01 rejects unsafe URL "+bad.Split(':')[0]);
await Reject<HttpRequestException>(()=>ProviderInterop.RequestJsonAsync(http,baseUrl+"/redirect","test",true),"R01 rejects redirects");
Check(!seen.Any(s=>s.StartsWith("GET /trap ")), "R01 no credential-bearing redirect to trap");
foreach(var token in new[]{"bad\r\nX-Evil: test","a\"b","a\\b","a b","","é"})await Reject<ArgumentException>(()=>ProviderInterop.RequestJsonAsync(http,baseUrl+"/ok",token,true),"R02 rejects malformed Jellyfin token");
var ok=await ProviderInterop.RequestJsonAsync(http,baseUrl+"/ok","  synthetic123  ",true);
Check(ok.GetProperty("ok").GetBoolean(),"R02 Jellyfin response decoded");
Check(seen.Any(s=>s.Contains("Token=\"synthetic123\"")&&!s.Contains("X-Api-Key:")),"R02 Jellyfin authorization isolated");
await ProviderInterop.RequestJsonAsync(http,baseUrl+"/ok","arr-key",false);
Check(seen.Any(s=>s.Contains("X-Api-Key: arr-key")&&!s.Contains("Authorization:")),"R02 Arr authorization isolated");
await Reject<InvalidDataException>(()=>ProviderInterop.RequestJsonAsync(http,baseUrl+"/large-length","test",maxBytes:256),"R03 rejects oversized declared body");
await Reject<InvalidDataException>(()=>ProviderInterop.RequestJsonAsync(http,baseUrl+"/large-chunk","test",maxBytes:256),"R03 rejects oversized chunked body");
using var shortTimeout=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false}){Timeout=TimeSpan.FromMilliseconds(250)};
var watch=Stopwatch.StartNew();
await Reject<OperationCanceledException>(()=>ProviderInterop.RequestJsonAsync(shortTimeout,baseUrl+"/slow","test"),"R03 cancels stalled body");
Check(watch.Elapsed < TimeSpan.FromMilliseconds(1700),"R03 body deadline applies after headers");
await Reject<InvalidDataException>(()=>ProviderInterop.RequestJsonAsync(http,baseUrl+"/empty","test"),"R04 empty GET rejected");
await Reject<InvalidDataException>(()=>ProviderInterop.RequestJsonAsync(http,baseUrl+"/no-content","test"),"R04 204 GET rejected");
Check((await ProviderInterop.RequestJsonAsync(http,baseUrl+"/no-content","test",true,HttpMethod.Post)).ValueKind==JsonValueKind.Object,"R04 legitimate 204 mutation accepted");
Check((await ProviderInterop.RequestJsonAsync(http,baseUrl+"/empty","test",true,HttpMethod.Delete)).ValueKind==JsonValueKind.Object,"R04 legitimate empty mutation accepted");
await Reject<JsonException>(()=>ProviderInterop.RequestJsonAsync(http,baseUrl+"/malformed","test"),"R04 rejects malformed JSON");
await Reject<InvalidDataException>(()=>ProviderInterop.RequestJsonAsync(http,baseUrl+"/scalar","test"),"R04 rejects scalar JSON read");
await Reject<InvalidDataException>(()=>ProviderInterop.RequestJsonAsync(http,baseUrl+"/Items","test",true),"R05 Jellyfin missing Items fails");
Check((await ProviderInterop.RequestJsonAsync(http,baseUrl+"/prefix/Items","test",true)).GetProperty("Items").GetArrayLength()==0,"R05 Jellyfin empty Items valid with path prefix");
Check((await ProviderInterop.RequestJsonAsync(http,baseUrl+"/Users","test",true)).GetArrayLength()==0,"R05 empty profile list valid");
await Reject<InvalidDataException>(()=>ProviderInterop.RequestJsonAsync(http,baseUrl+"/api/v3/queue","test"),"R05 Arr queue invalid row fails");
await Reject<InvalidDataException>(()=>ProviderInterop.RequestJsonAsync(http,baseUrl+"/api/v3/calendar","test"),"R05 Arr calendar invalid shape fails");
Check(!ProviderInterop.PageComplete(0,30,100,80),"R06 capped short page with remaining records continues");
Check(ProviderInterop.PageComplete(30,50,100,80),"R06 final short page completes");
Check(ProviderInterop.PageComplete(0,0,100,0),"R06 empty unknown inventory completes");
Check(!ProviderInterop.PageComplete(0,100,100,0),"R06 full unknown page continues");
await Reject<InvalidDataException>(()=>Task.FromResult(ProviderInterop.PageComplete(30,0,100,80)),"R06 premature empty page fails");
await Reject<InvalidDataException>(()=>Task.FromResult(ProviderInterop.PageComplete(30,60,100,80)),"R06 inconsistent total fails");

var ids=new HashSet<string>();
ProviderInterop.AcceptUniqueId(ids,"unique");Check(ids.Count==1,"R07 accepts first unique record");
await Reject<InvalidDataException>(()=>Task.Run(()=>ProviderInterop.AcceptUniqueId(ids,"unique")),"R07 repeated ID fails without silent discard");
await Reject<InvalidDataException>(()=>Task.Run(()=>ProviderInterop.AcceptUniqueId(ids," ")),"R07 missing ID fails");
ProviderInterop.EnsurePageLimit(5000);Check(true,"R07 final safe page accepted");
await Reject<InvalidDataException>(()=>Task.Run(()=>ProviderInterop.EnsurePageLimit(5001)),"R07 runaway page sequence bounded");
var originalCulture=System.Globalization.CultureInfo.CurrentCulture;
try{
 System.Globalization.CultureInfo.CurrentCulture=System.Globalization.CultureInfo.GetCultureInfo("de-DE");
 var progress=ProviderInterop.QueueProgress("2000.5","1000.25");Check(progress.Valid&&Math.Abs(progress.Progress-50)<0.001,"R08 invariant fractional progress under de-DE");
 Check(ProviderInterop.QueueProgress("123","0").Progress==100,"R08 completed transfer reports 100 percent");
 foreach(var bad in new[]{("NaN","10"),("100","Infinity"),("0","0"),("100","abc"),("100","-1"),("100","101"),("1,000","500")})
  Check(!ProviderInterop.QueueProgress(bad.Item1,bad.Item2).Valid,"R08 invalid metric is unknown, not false completion");
}finally{System.Globalization.CultureInfo.CurrentCulture=originalCulture;}
var cache=new ProviderCalendarCache<string>();var scopeA=new object();var scopeB=new object();
Check(cache.SetScope(scopeA),"R09 initial calendar scope");
cache.Store("Sonarr",new[]{"episode"},new[]{"missing"});cache.Store("Radarr",new[]{"movie"},Array.Empty<string>());
Check(cache.Last("Sonarr").Calendar.SequenceEqual(new[]{"episode"}),"R09 preserves last known calendar after failure");
Check(cache.Last("Radarr").Calendar.SequenceEqual(new[]{"movie"}),"R09 separate services do not overwrite each other");
var duplicate=cache.Last("Sonarr");duplicate.Calendar[0]="mutated";Check(cache.Last("Sonarr").Calendar[0]=="episode","R09 callers cannot mutate saved calendar");
Check(!cache.SetScope(scopeA)&&cache.Last("Sonarr").Missing.Length==1,"R09 unchanged config retains cache");
Check(cache.SetScope(scopeB)&&cache.Last("Sonarr").Calendar.Length==0&&cache.Last("Radarr").Calendar.Length==0,"R09 profile change clears former calendar");
Check(ProviderInterop.SafeIdentifier("fe1a-TEST_93")=="fe1a-TEST_93","R10 supported Jellyfin ID accepted");
foreach(var bad in new[]{"../Items","abc/def","abc%2Fdef","abc?foo","abc#frag",".."," ","a\\b",new string('a',129)})await Reject<ArgumentException>(()=>Task.Run(()=>ProviderInterop.SafeIdentifier(bad)),"R10 rejects unsafe mutation path identifier");
Check(TmdbAttributionPolicy.OnlineLogoUrl(true,true)=="","Attribution synthetic fixture never offers logo even if configured");
Check(TmdbAttributionPolicy.OnlineLogoUrl(false,false)=="","Attribution unconfigured/offline page does not offer logo");
Check(TmdbAttributionPolicy.OnlineLogoUrl(false,true)==TmdbAttributionPolicy.ExistingOnlineLogo,"Attribution configured provider gets only existing official-host URL");
const string safeCsp="default-src 'none'; img-src 'self';";
Check(TmdbAttributionPolicy.ImagePolicy(safeCsp,"")==safeCsp,"Attribution offline CSP self-only");
Check(TmdbAttributionPolicy.ImagePolicy(safeCsp,"https://untrusted.invalid/logo.svg")==safeCsp,"Attribution refuses other logo CSP origin");
Check(TmdbAttributionPolicy.ImagePolicy(safeCsp,TmdbAttributionPolicy.ExistingOnlineLogo).Contains("img-src 'self' "+TmdbAttributionPolicy.ExistingOnlineLogo+";"),"Attribution configured CSP only exact official asset path");
Check(TmdbAttributionPolicy.RequiredNotice=="This product uses the TMDB API but is not endorsed or certified by TMDB.","Attribution mandatory notice intact");

// Additional improvements 001-010 from immutable attribution baseline.
var posterId=new string('a',32);
string posterUrl=baseUrl+"/media/Items/"+posterId+"/Images/Primary?maxWidth=300";
Check(NextProviderSafety.PosterId(baseUrl+"/media",posterUrl)==posterId,"001 exact Jellyfin poster accepted");
foreach(var bad in new[]{baseUrl+"/media/Items/"+posterId+"/extra/Images/Primary?maxWidth=300",baseUrl+"/media/Items/"+posterId+"/Images/Primary?maxWidth=300&api_key=no","https://invalid.example/media/Items/"+posterId+"/Images/Primary?maxWidth=300",baseUrl+"/media/Items/../Images/Primary?maxWidth=300",posterUrl+"#fragment"})
 Check(NextProviderSafety.PosterId(baseUrl+"/media",bad)==null,"001 rejects unexpected auth-bearing image path");

byte[] syntheticPng=new byte[]{137,80,78,71,13,10,26,10,0,0,0,13,73,72,68,82,0,0,0,1,0,0,0,1,8,2,0,0,0,0,0,0,0};
byte[] syntheticJpeg=new byte[]{255,216,255,0,0,0,0,0,0,0,255,217};
var cacheDir=Path.Combine(AppContext.BaseDirectory,"image-cache-fixture-"+Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(cacheDir);
var cacheFile=Path.Combine(cacheDir,"fixture.img");File.WriteAllBytes(cacheFile,syntheticPng);
Check((await NextProviderSafety.CachedImageAsync(cacheFile,128,DateTime.UtcNow))?.SequenceEqual(syntheticPng)==true,"002 fresh bounded cache accepted");
File.WriteAllBytes(cacheFile,new byte[5000]);Check(await NextProviderSafety.CachedImageAsync(cacheFile,128,DateTime.UtcNow)==null,"002 oversized cache rejected before reading");
File.WriteAllBytes(cacheFile,syntheticPng);File.SetLastWriteTimeUtc(cacheFile,DateTime.UtcNow.AddDays(-8));Check(await NextProviderSafety.CachedImageAsync(cacheFile,128,DateTime.UtcNow)==null,"002 stale cache rejected");
using(var growing=new MemoryStream(new byte[4096]))Check(await NextProviderSafety.BoundedReadAsync(growing,128,CancellationToken.None)==null,"002 stream read bound survives growth");

async Task<byte[]?> ReadImage(string route,HttpClient client,int cap=128){using var req=new HttpRequestMessage(HttpMethod.Get,baseUrl+route);return await NextProviderSafety.ReadImageAsync(client,req,cap);}
Check((await ReadImage("/img-png",http))?.SequenceEqual(syntheticPng)==true,"003 actual image loopback transport accepts allowed response");
Check(await ReadImage("/img-large",http)==null,"003 rejects oversized declared image");
await Reject<OperationCanceledException>(()=>ReadImage("/img-slow",shortTimeout),"003 image body deadline enforced after headers");
Check(await ReadImage("/img-mismatch",http)==null,"004 wrong image MIME rejected");
Check(NextProviderSafety.ImageSignature(syntheticPng,"image/png")&&NextProviderSafety.ImageSignature(syntheticJpeg,"image/jpeg"),"004 PNG/JPEG signatures recognized");
Check(!NextProviderSafety.ImageSignature(syntheticPng,"image/jpeg")&&!NextProviderSafety.ImageSignature(new byte[128],null),"004 invalid or spoofed signature rejected");
File.WriteAllBytes(cacheFile,new byte[128]);Check(await NextProviderSafety.CachedImageAsync(cacheFile,128,DateTime.UtcNow)==null,"004 corrupt cache is not returned");

Check((await NextProviderSafety.ArrInventoryAsync(http,baseUrl+"/api/v3/movie","arr-fixture")).GetArrayLength()==1,"005 actual Arr inventory loopback succeeds");
Check(seen.Any(s=>s.Contains("GET /api/v3/movie ")&&s.Contains("X-Api-Key: arr-fixture")),"005 Arr inventory uses validated API header");
await Reject<InvalidDataException>(()=>NextProviderSafety.ArrInventoryAsync(http,baseUrl+"/api/v3/series","arr-fixture"),"005 malformed inventory rejects before duplicate check");
await Reject<ArgumentException>(()=>NextProviderSafety.ArrInventoryAsync(http,baseUrl+"/api/v3/movie","bad\r\nkey"),"005 Arr inventory rejects injected credential");

JsonElement Json(string s){using var d=JsonDocument.Parse(s);return d.RootElement.Clone();}
Check(NextProviderSafety.ReadTotal(Json("{\"total\":0}"),"total")==0,"006 explicit zero total valid");
Check(NextProviderSafety.ReadTotal(Json("{\"total\":\"12\"}"),"total")==12,"006 numeric string total valid");
foreach(var bad in new[]{"{}","{\"total\":null}","{\"total\":-1}","{\"total\":1.5}","{\"total\":\"2x\"}","{\"total\":true}","{\"total\":2147483648}"})
 await Reject<InvalidDataException>(()=>Task.FromResult(NextProviderSafety.ReadTotal(Json(bad),"total")),"006 invalid/missing provider total refuses partial inventory");
var page=new NextProviderSafety.PageSnapshot();Check(!page.Complete(0,20,50,60)&&page.Complete(20,40,50,60),"007 stable reported pages complete");
var changing=new NextProviderSafety.PageSnapshot();changing.Complete(0,20,50,60);
await Reject<InvalidDataException>(()=>Task.FromResult(changing.Complete(20,20,50,40)),"007 changing inventory total fails safely");
await Reject<InvalidDataException>(()=>Task.FromResult(new NextProviderSafety.PageSnapshot().Complete(0,1,100,0)),"007 reported zero with records rejected");

var queue=new ProviderQueueCache<string>();var c1=new object();var c2=new object();
queue.ResetScope(c1);queue.Store("Sonarr",new[]{"fictional-one"});queue.Store("Radarr",new[]{"fictional-two"});
Check(queue.Last("Sonarr").Single()=="fictional-one"&&queue.Last("Radarr").Single()=="fictional-two","008 last-known queue separated by service");
var changed=queue.Last("Sonarr");changed[0]="wrong";Check(queue.Last("Sonarr").Single()=="fictional-one","008 queue cache immune to caller mutation");
Check(queue.ResetScope(c2)&&queue.Last("Sonarr").Length==0&&queue.Last("Radarr").Length==0,"008 provider configuration change clears old queues");

var culture=CultureInfo.CurrentCulture;try{CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo("de-DE");
Check(NextProviderSafety.DiskSpace("1073741824.0","2147483648.0") is var disk&&disk.HasValue&&disk.Value.FreeGiB==1&&disk.Value.TotalGiB==2,"009 storage numbers parse invariantly");
foreach(var pair in new[]{("NaN","10"),("1","Infinity"),("-1","2"),("3","2"),("0","0"),("1,000","2000")})Check(NextProviderSafety.DiskSpace(pair.Item1,pair.Item2)==null,"009 invalid storage data omitted rather than creating false chart values");
}finally{CultureInfo.CurrentCulture=culture;}

Check(!NextProviderSafety.OptionalArray(default(JsonElement),"Items").Any(),"010 default optional collection doesn't throw");
Check(!NextProviderSafety.OptionalArray(Json("null"),"Items").Any(),"010 null optional collection doesn't throw");
Check(!NextProviderSafety.OptionalArray(Json("{\"Items\":{}}"),"Items").Any(),"010 malformed optional collection gracefully omitted");
Check(NextProviderSafety.OptionalArray(Json("{\"Items\":[1,2]}"),"Items").Count()==2,"010 valid nested collection preserved");

// Additional improvements 011-020.
var civil=NextDataSafety.ProviderDate("2026-12-28");
Check(civil==new DateTime(2026,12,28)&&civil.Kind==DateTimeKind.Unspecified,"011 date-only preserved without timezone drift");
Check(NextDataSafety.ProviderDate("2026-12-28T14:00:00+02:00")==DateTimeOffset.Parse("2026-12-28T14:00:00+02:00",CultureInfo.InvariantCulture).LocalDateTime,"011 explicit timestamp offset respected");
var previousDateCulture=CultureInfo.CurrentCulture;try{CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo("fr-FR");Check(NextDataSafety.ProviderDate("2026-02-03").Day==3&&NextDataSafety.ProviderDate("03/02/2026")==DateTime.MinValue,"011 locale ambiguous date rejected");}finally{CultureInfo.CurrentCulture=previousDateCulture;}

Check(NextDataSafety.PublicLink("https://example.invalid/web/index.html#!/details?id=abc")!="","012 legitimate detail fragment allowed");
Check(NextDataSafety.PublicLink("https://example.invalid/?q=token")!="","012 benign value allowed");
foreach(var bad in new[]{"https://user:pass@example.invalid/","file:///private.txt","https://example.invalid/?%61pi_key=abc","https://example.invalid/#access_token=abc","https://example.invalid/?password=abc","https://example.invalid/?%2561pi_key=abc","https://example.invalid/#x-emby-token=abc","https://example.invalid/?redirect=https://example.invalid/?token=abc"})
 Check(NextDataSafety.PublicLink(bad)=="","012 credential-bearing link blocked");
Check(NextDataSafety.PublicPoster("https://image.tmdb.org/t/p/w185/synthetic.jpg")!="","013 approved HTTPS artwork host/path passes");
foreach(var bad in new[]{"https://image.tmdb.org.evil.invalid/a.jpg","http://image.tmdb.org/a.jpg","https://image.tmdb.org:444/a.jpg","https://image.tmdb.org/a.jpg?token=x","https://image.tmdb.org/a.jpg#fragment","https://user@example.invalid/image.jpg"})Check(NextDataSafety.PublicPoster(bad)=="","013 external artwork unsafe URI rejected");

using(var tokenReq=NextDataSafety.TmdbRequest("search/movie?query=Test%20Movie","test-token"))Check(tokenReq.RequestUri!.Host=="api.themoviedb.org"&&tokenReq.RequestUri.AbsolutePath=="/3/search/movie"&&tokenReq.Headers.Authorization!.Scheme=="Bearer"&&tokenReq.Headers.Authorization.Parameter=="test-token","014 exact TMDB host and bearer credential");
foreach(var bad in new[]{"../outside","/absolute","https://other.invalid/path","movie/../secret","%2Foutside","movie/abc#frag","movie//x"})
 await Reject<ArgumentException>(()=>Task.Run(()=>NextDataSafety.TmdbRequest(bad,"test")),"014 malformed TMDB route rejected");
using(var fake=new HttpClient(new FixtureOnlyHandler("{\"ok\":true}")))Check((await NextDataSafety.TmdbReadAsync(fake,"movie/1","synthetic")).GetProperty("ok").GetBoolean(),"014 fake handler JSON response accepted without network");
using(var fake=new HttpClient(new FixtureOnlyHandler(new string('x',1024))))await Reject<InvalidDataException>(()=>NextDataSafety.TmdbReadAsync(fake,"movie/1","synthetic",128),"014 oversized TMDB body rejected");
using(var fake=new HttpClient(new FixtureOnlyHandler("[]")))await Reject<InvalidDataException>(()=>NextDataSafety.TmdbReadAsync(fake,"movie/1","synthetic"),"014 invalid TMDB root rejected");

var arrSeen=new HashSet<int>();NextDataSafety.AcceptArrItem(arrSeen,"1");Check(arrSeen.SetEquals(new[]{1}),"015 valid Arr identity accepted");
foreach(var bad in new[]{"1","0","-1","none","2147483648"})await Reject<InvalidDataException>(()=>Task.Run(()=>NextDataSafety.AcceptArrItem(arrSeen,bad)),"015 duplicate/invalid Arr internal identity rejects inventory");
Check(NextDataSafety.CanonicalCoverage(false,"123","")&&NextDataSafety.CanonicalCoverage(true,"","456"),"016 canonical matching IDs qualify coverage");
Check(!NextDataSafety.CanonicalCoverage(true,"123","")&&!NextDataSafety.CanonicalCoverage(false,"","456"),"016 missing canonical ID marks incomplete coverage");
Check(NextDataSafety.CanConfirmAbsent(true,true,true,true,123),"016 complete matching data permits negative duplicate result");
Check(!NextDataSafety.CanConfirmAbsent(true,false,true,false,0)&&!NextDataSafety.CanConfirmAbsent(true,true,true,true,0),"016 incomplete coverage cannot authorize negative match");

var scopeA2=new object();var scopeB2=new object();var scoped=new ScopedMetadataCache<string,string>(2,TimeSpan.FromMinutes(5));var t0=DateTime.UtcNow;
scoped.Store(scopeA2,"one","v1",t0);Check(scoped.TryGet(scopeA2,"one",t0.AddMinutes(1),out var cachedValue)&&cachedValue=="v1","017 fresh scoped metadata hit");
Check(!scoped.TryGet(scopeA2,"one",t0.AddMinutes(6),out _),"017 expired cache removed");
scoped.Store(scopeA2,"one","v1",t0);scoped.Store(scopeA2,"two","v2",t0.AddSeconds(1));scoped.Store(scopeA2,"three","v3",t0.AddSeconds(2));
Check(!scoped.TryGet(scopeA2,"one",t0.AddSeconds(3),out _)&&scoped.TryGet(scopeA2,"three",t0.AddSeconds(3),out _),"017 bounded cache evicts oldest");
Check(!scoped.TryGet(scopeB2,"three",t0.AddSeconds(3),out _),"017 changed configuration discards previous metadata");

var state=Path.Combine(cacheDir,"synthetic-state.json");File.WriteAllText(state,"old");
await Reject<IOException>(()=>Task.Run(()=>NextDataSafety.WriteAtomic(state,fs=>{fs.Write(new byte[]{1,2});throw new IOException("synthetic failure");})),"018 write failure throws");
Check(File.ReadAllText(state)=="old","018 failed replacement retains old state");
NextDataSafety.WriteAtomic(state,fs=>fs.Write(Encoding.UTF8.GetBytes("new")));
Check(File.ReadAllText(state)=="new","018 flushed atomic replacement succeeds");
Check(!Directory.EnumerateFiles(cacheDir,"*.writing").Any(),"018 only own temporary files cleaned");
Check(NextDataSafety.CompleteIndex(t0,t0,2,2,t0),"019 coherent full index qualifies");
Check(!NextDataSafety.CompleteIndex(t0,t0,3,2,t0)&&!NextDataSafety.CompleteIndex(t0,t0.AddHours(1),2,2,t0)&&!NextDataSafety.CompleteIndex(t0,t0.AddMinutes(-1),2,2,t0),"019 partial/future/reversed cached index rejected");
File.WriteAllText(state,"{\"ok\":true}");Check(NextDataSafety.ReadBoundedJson<JsonElement>(state,32).GetProperty("ok").GetBoolean(),"019 bounded local JSON read works");
File.WriteAllText(state,new string('x',128));await Reject<InvalidDataException>(()=>Task.FromResult(NextDataSafety.ReadBoundedJson<JsonElement>(state,8)),"019 oversized local index fails before parse");

MemoryStream Backup(params (string Name,string Data)[] entries){var mem=new MemoryStream();using(var zip=new System.IO.Compression.ZipArchive(mem,System.IO.Compression.ZipArchiveMode.Create,true)){foreach(var x in entries){var e=zip.CreateEntry(x.Name);using var w=new StreamWriter(e.Open(),Encoding.ASCII);w.Write(x.Data);}}mem.Position=0;return mem;}
Dictionary<string,byte[]> ParseBackup((string Name,string Data)[] entries,int max=16,int aggregate=24,int maxCount=5){using var mem=Backup(entries);using var zip=new System.IO.Compression.ZipArchive(mem,System.IO.Compression.ZipArchiveMode.Read);return NextDataSafety.ReadBackup(zip,new[]{"settings.json","display.json"},max,aggregate,maxCount);}
Check(ParseBackup(new[]{("settings.json","{}"),("display.json","[]")}).Count==2,"020 valid synthetic backup accepted");
await Reject<InvalidDataException>(()=>Task.Run(()=>ParseBackup(new[]{("../settings.json","{}")})),"020 path traversal archive entry rejected");
await Reject<InvalidDataException>(()=>Task.Run(()=>ParseBackup(new[]{("settings.json","{}"),("Settings.json","{}")})),"020 duplicate/case-variant backup entry rejected");
await Reject<InvalidDataException>(()=>Task.Run(()=>ParseBackup(new[]{("settings.json","{\"x\":\"long string here\"}")})),"020 oversized entry rejected");
await Reject<InvalidDataException>(()=>Task.Run(()=>ParseBackup(new[]{("settings.json","{\"a\":\"123456\"}"),("display.json","{\"b\":\"123456\"}")},16,20)),"020 aggregate decompressed cap enforced");
await Reject<InvalidDataException>(()=>Task.Run(()=>ParseBackup(new[]{("settings.json","{}"),("display.json","{}")},16,24,1)),"020 excessive entry count rejected");
await Reject<InvalidDataException>(()=>Task.Run(()=>ParseBackup(new[]{("settings.json","false")})),"020 invalid backup JSON root rejected");

var restoreDir=Path.Combine(cacheDir,"restore-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(restoreDir);
byte[] B(string x)=>Encoding.UTF8.GetBytes(x);
var restoreFile=Path.Combine(restoreDir,"settings.json");File.WriteAllText(restoreFile,"original");
var restoreData=new Dictionary<string,byte[]>{{"settings.json",B("{}")},{"display.json",B("{}")}};
int replaceCount=0;
await Reject<IOException>(()=>Task.Run(()=>NextDataSafety.ApplyBackup(restoreDir,restoreData,(path,bytes)=>{File.WriteAllBytes(path,bytes);if(++replaceCount==2)throw new IOException("fixture failed");})),"021 interrupted multi-file restore reports failure");
Check(File.ReadAllText(restoreFile)=="original"&&!File.Exists(Path.Combine(restoreDir,"display.json")),"021 rollback preserves former config and removes operation-created file");
var backup1=NextDataSafety.ApplyBackup(restoreDir,restoreData);
var backup2=NextDataSafety.ApplyBackup(restoreDir,restoreData);
Check(File.ReadAllText(Path.Combine(backup1,"settings.json"))=="original"&&backup1!=backup2&&Directory.Exists(backup1)&&Directory.Exists(backup2),"021 successful restore keeps separate rollback copies");
await Reject<InvalidDataException>(()=>Task.Run(()=>NextDataSafety.SafeLocalFile(restoreDir,"../escape.json")),"022 path traversal rejected");
await Reject<InvalidDataException>(()=>Task.Run(()=>NextDataSafety.SafeLocalFile(restoreDir,"settings.json:stream")),"022 alternate stream path rejected");
Check(NextDataSafety.ValidProviderUrl("http://localhost:8096/jellyfin")&&!NextDataSafety.ValidProviderUrl("http://user:password@localhost")&&!NextDataSafety.ValidProviderUrl("https://localhost/?token=x")&&!NextDataSafety.ValidProviderUrl("file:///etc/test"),"022 provider URL safe validation");
NextDataSafety.ValidateBackupSchemas(new(){{"settings.json",B("{\"JKey\":\"fixture\"}")}},v=>v=="fixture"?"fake-key":throw new Exception());
Check(true,"023 simulated same-account credential accepted");
await Reject<InvalidDataException>(()=>Task.Run(()=>NextDataSafety.ValidateBackupSchemas(new(){{"settings.json",B("{\"JKey\":\"bad\"}")}},v=>throw new Exception("synthetic"))),"023 incompatible credential fails preflight");
await Reject<InvalidDataException>(()=>Task.Run(()=>NextDataSafety.ValidateBackupSchemas(new(){{"updates.json",B("{\"Token\":false}")}},v=>v)),"023 wrong credential value shape rejected");
await Reject<InvalidDataException>(()=>Task.Run(()=>NextDataSafety.ValidateBackupSchemas(new(){{"torrent-clients.json",B("[1]")}},v=>v)),"024 invalid client record rejected");
await Reject<InvalidDataException>(()=>Task.Run(()=>NextDataSafety.ValidateBackupSchemas(new(){{"interest-"+new string('a',64)+".json",B("[false]")}},v=>v)),"024 invalid interest value rejected");
await Reject<InvalidDataException>(()=>Task.Run(()=>NextDataSafety.ValidateBackupSchemas(new(){{"window.json",B("[]")}},v=>v)),"024 wrong object record root rejected");
var backupZip=Path.Combine(restoreDir,"backup-fixture.zip");
NextDataSafety.CreateBackup(restoreDir,backupZip,restoreData.Keys,new[]{"settings.json","display.json"});
using(var z=System.IO.Compression.ZipFile.OpenRead(backupZip))Check(z.Entries.Count==2,"025 atomic backup creates expected entries");
var backupBytes=File.ReadAllBytes(backupZip);
await Reject<InvalidDataException>(()=>Task.Run(()=>NextDataSafety.CreateBackup(restoreDir,backupZip,restoreData.Keys,new[]{"settings.json","display.json"},1)),"025 oversized backup rejected");
Check(File.ReadAllBytes(backupZip).SequenceEqual(backupBytes),"025 failed creation retains previous archive");
Check(NextDataSafety.ValidMonitor(t0,"health:fixture",1,2,t0)&&!NextDataSafety.ValidMonitor(t0.AddDays(1),"health:fixture",1,2,t0)&&!NextDataSafety.ValidMonitor(t0,"health:fixture",double.NaN,2,t0)&&!NextDataSafety.ValidMonitor(t0,"",1,2,t0),"027 invalid/future history samples rejected");
using(var input=new MemoryStream(B("abc")))using(var output=new MemoryStream()){await NextDataSafety.CopyExact(input,output,3,CancellationToken.None);Check(output.ToArray().SequenceEqual(B("abc")),"028 exact update transfer succeeds");}
await Reject<InvalidDataException>(()=>NextDataSafety.CopyExact(new MemoryStream(B("abcd")),new MemoryStream(),3,CancellationToken.None),"028 excessive transfer rejected");
await Reject<InvalidDataException>(()=>NextDataSafety.CopyExact(new MemoryStream(B("ab")),new MemoryStream(),3,CancellationToken.None),"028 truncated transfer rejected");
using(var canceled=new CancellationTokenSource()){canceled.Cancel();await Reject<OperationCanceledException>(()=>NextDataSafety.CopyExact(new MemoryStream(B("abc")),new MemoryStream(),3,canceled.Token),"028 cancelled transfer fails");}
var temp1=NextDataSafety.DownloadTemp(restoreDir,"fixture.exe");var temp2=NextDataSafety.DownloadTemp(restoreDir,"fixture.exe");
Check(temp1!=temp2&&Path.GetDirectoryName(temp1)==restoreDir&&Path.GetFileName(temp1).EndsWith(".download"),"029 isolated unique download names");
Check(NextDataSafety.ValidWindow(-100,20,900,700)&&!NextDataSafety.ValidWindow(0,0,double.NaN,700)&&!NextDataSafety.ValidWindow(0,0,0,700),"030 invalid window geometry is rejected");
Check(NextDataSafety.CanRestore(false,false,false,false,false)&&Enumerable.Range(0,5).All(n=>!NextDataSafety.CanRestore(Enumerable.Range(0,5).Select(i=>i==n).ToArray())),"026 restore refuses each enumerated active work flag");

Check(NextDataSafety.PublicLink("https://localhost/?token=secret")=="","031 desktop link policy rejects credential parameter");
Check(NextDataSafety.PublicLink("https://localhost/details?id=123")!="","031 desktop link preserves ordinary ID");
Check(NextDataSafety.PosterScope("fake","token1")!=NextDataSafety.PosterScope("fake","token2")&&NextDataSafety.PosterScope("fake","token1")==NextDataSafety.PosterScope("fake","token1"),"032 poster cache key separates changed credentials");
var trimRoot=Path.Combine(cacheDir,"trim-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(trimRoot);
var scopeFolder=Path.Combine(trimRoot,new string('a',64));Directory.CreateDirectory(scopeFolder);
var externalFolder=Path.Combine(trimRoot,"external");Directory.CreateDirectory(externalFolder);
var unrelatedFolder=Path.Combine(trimRoot,"actual-unrelated");Directory.CreateDirectory(unrelatedFolder);
var nestedFolder=Path.Combine(scopeFolder,"nested");Directory.CreateDirectory(nestedFolder);
File.WriteAllText(Path.Combine(scopeFolder,new string('b',32)+".img"),"synthetic");
File.WriteAllText(Path.Combine(externalFolder,new string('c',64)+".img"),"synthetic");
File.WriteAllText(Path.Combine(scopeFolder,"personal.img"),"synthetic");
File.WriteAllText(Path.Combine(unrelatedFolder,new string('d',64)+".img"),"synthetic");
File.WriteAllText(Path.Combine(nestedFolder,new string('e',32)+".img"),"synthetic");
Check(NextDataSafety.OwnedPosterFiles(trimRoot).Count()==2,"033 only exact owned cache names/scopes enumerated; nested/unrelated excluded");
var readerToken=new string('a',64);var oldToken=new string('b',64);var otherToken=new string('c',64);
var fakeSessions=new Dictionary<string,DateTime>{{readerToken,t0.AddMinutes(2)},{oldToken,t0.AddSeconds(-1)}};
var fakeReaders=new HashSet<string>{readerToken,oldToken};
Check(NextDataSafety.ActiveSession(fakeSessions,fakeReaders,readerToken,t0)&&!fakeSessions.ContainsKey(oldToken)&&!fakeReaders.Contains(oldToken),"034 expired read-only session purged and valid retained");
Check(!NextDataSafety.ActiveSession(fakeSessions,fakeReaders,"bad",t0),"034 malformed cookie cannot authenticate");
fakeSessions[otherToken]=t0.AddMinutes(5);NextDataSafety.MakeSessionRoom(fakeSessions,fakeReaders,t0,2);
Check(fakeSessions.Count==1&&fakeSessions.ContainsKey(otherToken)&&!fakeReaders.Contains(readerToken),"035 session pressure evicts only oldest matching role");
var loginAttempts=new Queue<DateTime>();
Check(Enumerable.Range(0,5).All(i=>NextDataSafety.AllowLogin(loginAttempts,t0))&&!NextDataSafety.AllowLogin(loginAttempts,t0),"036 burst limit denies sixth attempt");
Check(NextDataSafety.AllowLogin(loginAttempts,t0.AddMinutes(1)),"036 exact cooldown boundary allowed");
Check(NextDataSafety.AllowLogin(loginAttempts,t0.AddMinutes(-1))&&loginAttempts.Count==1,"036 clock rollback cannot retain future attempts");
var detail=new ScopedMetadataCache<string,string>(100,TimeSpan.FromMinutes(15));
detail.Store(scopeA2,"one","fixture",t0);
Check(!detail.TryGet(scopeA2,"one",t0.AddMinutes(-1),out _)&&!detail.TryGet(scopeB2,"one",t0,out _),"037 detail cache rejects future timestamp or changed settings scope");
using(var response=new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent("[{\"name\":\"fixture\"}]")})Check((await NextDataSafety.TorrentJson(response,128)).GetArrayLength()==1,"038 valid fake torrent response");
using(var response=new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent("true")})await Reject<InvalidDataException>(()=>NextDataSafety.TorrentJson(response,128),"038 scalar response rejected");
using(var response=new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(new string('x',128))})await Reject<InvalidDataException>(()=>NextDataSafety.TorrentJson(response,16),"038 oversize response rejected");
var clientsSeen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
Check(NextDataSafety.ValidTorrentClient("a","qBittorrent","http://localhost:9090",clientsSeen),"039 valid synthetic client settings");
Check(!NextDataSafety.ValidTorrentClient("A","qBittorrent","http://localhost:9090",clientsSeen)&&!NextDataSafety.ValidTorrentClient("b","Unknown","http://localhost:9090",clientsSeen)&&!NextDataSafety.ValidTorrentClient("c","Deluge","http://localhost:9090?token=x",clientsSeen),"039 duplicate/unknown/credential-bearing client rejected");
Check(NextDataSafety.TotalRate(new[]{-1L,10L,20L})==30&&NextDataSafety.TotalRate(new[]{long.MaxValue,1L})==long.MaxValue,"040 rate aggregation clamps negatives and prevents wraparound");

var prefPath=Path.Combine(cacheDir,"pref-"+Guid.NewGuid().ToString("N")+".json");
NextDataSafety.SaveJson(prefPath,new Dictionary<string,int>{{"Movies",36}});
Check(NextDataSafety.ReadBoundedJson<Dictionary<string,int>>(prefPath,65536)!["Movies"]==36,"041 typed atomic preferences round-trip");
var originalPref=File.ReadAllBytes(prefPath);
await Reject<ArgumentException>(()=>Task.Run(()=>NextDataSafety.SaveJson(prefPath,new Dictionary<string,double>{{"invalid",double.NaN}})),"041 failed preference serialization rejected");
Check(File.ReadAllBytes(prefPath).SequenceEqual(originalPref),"041 failed preference save preserves prior state");
File.WriteAllText(prefPath,"{\"Movies\":36,\"invalid\":999,\"\":12}");
var prefs=NextDataSafety.PagePrefs(prefPath,new[]{12,36});
Check(prefs.Count==1&&prefs["Movies"]==36,"042 invalid page preference keys/size discarded");
File.WriteAllText(prefPath,new string('x',70000));
await Reject<InvalidDataException>(()=>Task.Run(()=>NextDataSafety.PagePrefs(prefPath,new[]{12,36})),"042 oversized preferences rejected");
Check(NextDataSafety.PageCount(int.MaxValue,100)==21474837&&NextDataSafety.PageCount(0,12)==1&&NextDataSafety.PageCount(12,0)==1,"043 page count handles max integer, zero and invalid size");
Check(NextDataSafety.ValidRequest(new string('a',64),t0,5,t0)&&!NextDataSafety.ValidRequest("bad",t0,5,t0)&&!NextDataSafety.ValidRequest(new string('a',64),t0,0,t0)&&!NextDataSafety.ValidRequest(new string('a',64),t0.AddDays(1),5,t0),"044 request queue record validates scope, ID and time");
var interestPath=Path.Combine(cacheDir,"interest-fixture-"+Guid.NewGuid().ToString("N")+".json");
NextDataSafety.SaveJson(interestPath,new[]{"M:"+new string('a',32),"S:"+new string('b',32),"unsafe"});
var interests=NextDataSafety.ReadSet(interestPath,NextDataSafety.ValidInterest);
Check(interests.Count==2&&!interests.Contains("unsafe"),"045 malformed interest IDs excluded");
await Reject<InvalidDataException>(()=>Task.Run(()=>NextDataSafety.ReadSet(interestPath,NextDataSafety.ValidInterest,1)),"045 oversized interest collection rejected");
Check(NextDataSafety.ValidNotice(t0,"Library","fixture",t0)&&!NextDataSafety.ValidNotice(t0.AddDays(1),"Library","fixture",t0)&&!NextDataSafety.ValidNotice(t0,"",new string('a',5000),t0),"046 invalid or future notice rejected");
var sanitized=NextDataSafety.DiagnosticLine("Authorization: Bearer fixture-api-token\npassword=fake-credential");
Check(!sanitized.Contains("fixture-api-token")&&!sanitized.Contains("fake-credential")&&!sanitized.Contains('\n'),"047 diagnostic strips auth/credential values and line injection");
Check(NextDataSafety.DiagnosticLine(new string('x',2000)).Length==1000,"047 diagnostic line bounded");
var cacheRoot=Path.Combine(cacheDir,"poster-root-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(cacheRoot);
var cachePath48=NextDataSafety.PosterCachePath(cacheRoot,new string('a',64),new string('b',32)+".img");
Check(cachePath48.StartsWith(cacheRoot,StringComparison.OrdinalIgnoreCase),"048 verified poster cache path under synthetic root");
await Reject<InvalidDataException>(()=>Task.Run(()=>NextDataSafety.PosterCachePath(cacheRoot,"../outside","data.img")),"048 rejects invalid poster scope");
await Reject<InvalidDataException>(()=>Task.Run(()=>NextDataSafety.PosterCachePath(cacheRoot,"external","../data.img")),"048 rejects invalid poster cache name");
Check(NextDataSafety.SameScope(scopeA2,scopeA2)&&!NextDataSafety.SameScope(scopeA2,scopeB2),"049 queued media mutation checks captured profile identity");
Check(NextDataSafety.SafeRating("8.5")==8.5&&NextDataSafety.SafeRating("NaN")==-1&&NextDataSafety.SafeRating("11")==-1&&NextDataSafety.SafeRating("-5")==-1,"050 discovery rating finite valid range or unknown");

var monthSeen=new HashSet<(int Id,int Type)>();var monthStart=new DateTime(2026,12,1);var monthEnd=monthStart.AddMonths(1).AddDays(-1);
using(var client=new HttpClient(new FixtureOnlyHandler("{\"results\":[],\"total_pages\":1}")){Timeout=TimeSpan.FromSeconds(1)})Check((await NextDataSafety.TmdbReadAsync(client,"discover/movie?include_adult=false","fixture",4096)).GetProperty("results").GetArrayLength()==0,"061 calendar bounded TMDB read uses synthetic handler");
Check(NextDataSafety.CalendarResult(monthSeen,12,3,"2026-12-10",monthStart,monthEnd)&&!NextDataSafety.CalendarResult(monthSeen,12,3,"2026-12-10",monthStart,monthEnd)&&NextDataSafety.CalendarResult(monthSeen,12,4,"2026-12-10",monthStart,monthEnd)&&!NextDataSafety.CalendarResult(monthSeen,13,4,"2027-01-01",monthStart,monthEnd),"062 calendar deduplicates by release type and validates actual month");
Check(NextDataSafety.StableVersion(Json("{\"draft\":false,\"prerelease\":false,\"tag_name\":\"v1.2.3\"}"))?.ToString()=="1.2.3"&&NextDataSafety.StableVersion(Json("{\"draft\":true,\"prerelease\":false,\"tag_name\":\"v1.2.3\"}"))==null&&NextDataSafety.StableVersion(Json("{\"draft\":false,\"prerelease\":false,\"tag_name\":\"v01.2.3\"}"))==null,"063 stable version metadata canonical and non-draft");
var sha=new string('a',64);var assetJson="{\"name\":\"fixture.exe\",\"state\":\"uploaded\",\"id\":12,\"size\":100,\"digest\":\"sha256:"+sha+"\"}";
Check(NextDataSafety.SelectReleaseAsset(Json("{\"assets\":["+assetJson+"]}"),"fixture.exe",out var assetId,out var assetSize,out var assetDigest)&&assetId==12&&assetSize==100&&assetDigest==sha,"064 unique complete release asset accepted");
Check(!NextDataSafety.SelectReleaseAsset(Json("{\"assets\":["+assetJson+","+assetJson+"]}"),"fixture.exe",out _,out _,out _)&&!NextDataSafety.SelectReleaseAsset(Json("{\"assets\":["+assetJson.Replace("uploaded","new")+"]}"),"fixture.exe",out _,out _,out _)&&!NextDataSafety.SelectReleaseAsset(Json("{\"assets\":["+assetJson.Replace("\"size\":100","\"size\":\"100\"")+"]}"),"fixture.exe",out _,out _,out _),"064 duplicate/incomplete/mistyped asset rejected");
Check(NextDataSafety.TrustedReleaseDownload(new Uri("https://github.com/giveme30colouring-ship-it/MediaArchivist/releases/download/v1/fixture.exe"))&&NextDataSafety.TrustedReleaseDownload(new Uri("https://release-assets.githubusercontent.com/fixture?q=synthetic"))&&!NextDataSafety.TrustedReleaseDownload(new Uri("https://github.com/another/repo/releases/download/v1/fixture.exe"))&&!NextDataSafety.TrustedReleaseDownload(new Uri("https://objects.githubusercontent.com/fixture#fragment")),"065 verified repo path and approved CDN only");
Check(NextDataSafety.SameScope(scopeA2,scopeA2)&&!NextDataSafety.SameScope(scopeA2,scopeB2),"067 changed update preferences cannot reuse prior scope");
Check(NextDataSafety.ValidForm("application/x-www-form-urlencoded; charset=UTF-8",4096)&&!NextDataSafety.ValidForm("multipart/form-data",24)&&!NextDataSafety.ValidForm("application/x-www-form-urlencoded",4097)&&!NextDataSafety.ValidForm("application/x-www-form-urlencoded",null),"068 form media type and exact size bounded");
Check(NextDataSafety.ValidCsrf(new string('a',64),new string('a',64))&&!NextDataSafety.ValidCsrf(new string('g',64),new string('g',64))&&!NextDataSafety.ValidCsrf(new string('a',64),new string('b',64)),"068 CSRF must be exact equal hex token");
var settingsFixture=Path.Combine(cacheDir,"settings-size-"+Guid.NewGuid().ToString("N")+".json");File.WriteAllText(settingsFixture,"{\"valid\":true}");
Check(NextDataSafety.ReadBoundedJson<JsonElement>(settingsFixture,32).GetProperty("valid").GetBoolean(),"069 bounded settings loader accepts normal object");
File.WriteAllText(settingsFixture,new string('x',100));await Reject<InvalidDataException>(()=>Task.FromResult(NextDataSafety.ReadBoundedJson<JsonElement>(settingsFixture,32)),"069 oversized settings rejected");
var passwordHash=Convert.ToBase64String(new byte[32])+":"+Convert.ToBase64String(new byte[32]);
Check(NextDataSafety.ValidPasswordHash(passwordHash)&&!NextDataSafety.ValidPasswordHash(new string('a',100000))&&!NextDataSafety.ValidPasswordHash(passwordHash.Replace('=','-')),"070 malformed stored hash cannot reach PBKDF decoding");

Check(NextDataSafety.SameEndpoint("http://LOCALHOST:8096/Jellyfin/","http://localhost:8096/Jellyfin")&&!NextDataSafety.SameEndpoint("http://localhost:8096/Jellyfin","http://localhost:8096/jellyfin")&&!NextDataSafety.SameEndpoint("http://localhost:8096","http://localhost:8097"),"071 exact Jellyfin endpoint/path scope");
Check(NextDataSafety.ProfileIds(new[]{new string('a',32)}).Length==1,"072 valid profile inventory");
await Reject<InvalidDataException>(()=>Task.Run(()=>NextDataSafety.ProfileIds(new[]{new string('a',32),new string('A',32)})),"072 duplicate profile ID rejected");
await Reject<InvalidDataException>(()=>Task.Run(()=>NextDataSafety.ProfileIds(new[]{"unsafe/"})),"072 invalid profile identity rejected");
var resumeIds=NextDataSafety.ResumeIds(new[]{new string('a',32),new string('A',32),new string('b',32),"bad"});
Check(resumeIds.Count==2&&resumeIds[0]==new string('a',32)&&resumeIds[1]==new string('b',32),"075 resume preserves provider order and ignores duplicates/invalid");
var speedSamples=new Dictionary<string,(double Left,DateTime At)>();
Check(NextDataSafety.QueueSample(speedSamples,"fixture",10485760,"downloading",t0,2)==""&&NextDataSafety.QueueSample(speedSamples,"fixture",0,"downloading",t0.AddSeconds(10),2)=="1.0 MiB/s avg","076 two active accurate samples estimate speed");
Check(NextDataSafety.QueueSample(speedSamples,"fixture",0,"paused",t0.AddSeconds(15),2)==""&&!speedSamples.ContainsKey("fixture"),"076 paused queue state clears old baseline");
NextDataSafety.QueueSample(speedSamples,"a",1,"downloading",t0,2);NextDataSafety.QueueSample(speedSamples,"b",1,"downloading",t0.AddSeconds(1),2);NextDataSafety.QueueSample(speedSamples,"c",1,"downloading",t0.AddSeconds(2),2);
Check(speedSamples.Count==2&&!speedSamples.ContainsKey("a"),"076 sample map has strict capacity bound");
Check(NextDataSafety.IndexMatchesCount(true,12,12)&&!NextDataSafety.IndexMatchesCount(true,12,11)&&!NextDataSafety.IndexMatchesCount(false,12,12),"077 changed complete inventory count invalidates index completeness");
Check(NextDataSafety.ValidQualityEvent(t0,new string('a',32),"720p","1080p",t0)&&!NextDataSafety.ValidQualityEvent(t0.AddDays(1),new string('a',32),"720p","1080p",t0)&&!NextDataSafety.ValidQualityEvent(t0,"bad","720p","1080p",t0),"078 invalid quality history row rejected");

Check(NextDataSafety.SafeImageDimensions(syntheticPng),"091 valid synthetic PNG IHDR dimension accepted");
var oversizedRaster=(byte[])syntheticPng.Clone();oversizedRaster[16]=0x7f;
Check(!NextDataSafety.SafeImageDimensions(oversizedRaster)&&!NextDataSafety.SafeImageDimensions(new byte[]{137,80,78,71,13,10,26,10,0,0,0,0}),"091 gigantic or truncated PNG header rejected");
var jpegHeader=new byte[]{255,216,255,192,0,11,8,0,10,0,10,1,1,17,0,255,217};
Check(NextDataSafety.SafeImageDimensions(jpegHeader)&&!NextDataSafety.SafeImageDimensions(syntheticJpeg),"091 JPEG requires valid bounded SOF dimensions");
var fakeBase="http://localhost:8096/jellyfin";var artId=new string('a',32);
Check(NextDataSafety.ValidDetailJellyfinArt(fakeBase,fakeBase+"/Items/"+artId+"/Images/Backdrop/0?maxWidth=780")&&NextDataSafety.ValidDetailJellyfinArt(fakeBase,fakeBase+"/Items/"+artId+"/Images/Primary?maxWidth=150"),"092 valid exact detail art path");
Check(!NextDataSafety.ValidDetailJellyfinArt(fakeBase,"http://localhost:8097/jellyfin/Items/"+artId+"/Images/Primary?maxWidth=150")&&!NextDataSafety.ValidDetailJellyfinArt(fakeBase,fakeBase+"/Items/"+artId+"/Images/Primary?maxWidth=150&token=x"),"092 wrong origin or extra auth-bearing query rejected");
var saltA=new byte[32];var saltB=new byte[32];saltB[0]=1;
Check(NextDataSafety.ArtToken(saltA,"scope","url")==NextDataSafety.ArtToken(saltA,"scope","url")&&NextDataSafety.ArtToken(saltA,"scope","url")!=NextDataSafety.ArtToken(saltB,"scope","url"),"093 art ticket stable only within its per-process secret scope");
Check(!NextDataSafety.ProviderDataChanged(("same","same"),("same","same"))&&NextDataSafety.ProviderDataChanged(("same","same"),("old","new")),"095 provider changes detected without involving appearance prefs");
var compressed=NextDataSafety.CompressBounded(new{fixture="yes"},100,100);
using(var zip=new System.IO.Compression.GZipStream(new MemoryStream(compressed),System.IO.Compression.CompressionMode.Decompress))Check(JsonSerializer.Deserialize<JsonElement>(zip).GetProperty("fixture").GetString()=="yes","096 compressed bounded snapshot round-trip");
await Reject<InvalidDataException>(()=>Task.Run(()=>NextDataSafety.CompressBounded(new{fixture=new string('a',1000)},20,1000)),"096 raw serialized snapshot limit enforced");
await Reject<InvalidDataException>(()=>Task.Run(()=>NextDataSafety.CompressBounded(new{fixture="yes"},100,10)),"096 compressed output limit enforced");
Check(!NextDataSafety.CanRestore(false,false,false,false,false,false,false,false,false,true),"098 active queued media write blocks configuration restore");
Check(NextDataSafety.ValidSettingsBounds(8097,5)&&NextDataSafety.ValidSettingsBounds(8097,0)&&!NextDataSafety.ValidSettingsBounds(0,5)&&!NextDataSafety.ValidSettingsBounds(8097,-1)&&!NextDataSafety.ValidSettingsBounds(8097,1441),"099 bounds for restored settings enforce valid listener/refresh");
Check(NextDataSafety.KnownPage("Movies",new[]{"Movies","Settings"})&&!NextDataSafety.KnownPage("Settings",new[]{"Movies","Settings"})&&!NextDataSafety.KnownPage("Phantom",new[]{"Movies","Settings"}),"100 only known safe restored window/navigation routes accepted");
done.Cancel();server.Stop();await serverTask;
Console.WriteLine($"Summary: {checks-failures}/{checks} checks passed");Environment.ExitCode=failures==0?0:1;




sealed class FixtureOnlyHandler:HttpMessageHandler
{
    readonly string payload;
    public FixtureOnlyHandler(string payload){this.payload=payload;}
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken cancellationToken)
        => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(payload,Encoding.UTF8,"application/json")});
}










