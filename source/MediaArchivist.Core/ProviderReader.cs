using System.Globalization;
using System.Net;
using System.Text.Json;
using static CandidateMapping;
public enum ProviderKind { Jellyfin, Sonarr, Radarr }
public enum ProviderProblem { Timeout, Transport, Status, InvalidResponse, RepeatedPage, Limit }
public sealed class ProviderReadException : Exception
{
 public ProviderKind Provider{get;} public ProviderProblem Problem{get;} public int? HttpStatus{get;}
 internal ProviderReadException(ProviderKind k,ProviderProblem p,int? s=null):base(k+" read failed: "+p+(s is int n?" ("+n+")":"")){Provider=k;Problem=p;HttpStatus=s;}
}
public sealed class FixtureProviderConfig
{
 public ProviderKind Kind{get;} internal Uri Root{get;} internal string ApiKey{get;} internal string? ProfileId{get;}
 public FixtureProviderConfig(ProviderKind kind,Uri root,string key,string? profileId=null)
 {
  ArgumentNullException.ThrowIfNull(root);
  if(!Enum.IsDefined(kind)||!root.IsAbsoluteUri||root.Scheme!="http"||root.Host!="127.0.0.1"||root.IsDefaultPort||root.UserInfo.Length!=0||root.Query.Length!=0||root.Fragment.Length!=0||!root.AbsolutePath.EndsWith('/')||root.AbsolutePath.Contains('%')||root.AbsolutePath.Contains("//"))throw new ArgumentException("Fixture requires canonical literal loopback HTTP endpoint");
  if(string.IsNullOrWhiteSpace(key)||key.Length>256||key.Any(c=>c<33||c>126||c is '"' or '\\'))throw new ArgumentException("Invalid credential");
  if(kind==ProviderKind.Jellyfin&&string.IsNullOrWhiteSpace(profileId)||kind!=ProviderKind.Jellyfin&&profileId!=null||profileId is not null&&(profileId.Length>128||profileId.Any(char.IsControl)))throw new ArgumentException("Invalid profile");
  Kind=kind;Root=root;ApiKey=key;ProfileId=profileId;
 }
 public override string ToString()=>Kind+" (credentials omitted)";
}
public sealed record JellyProfile(string Id,string Name);
public sealed record ArrCalendar(IReadOnlyList<Media> Upcoming,IReadOnlyList<Media> Missing);
public sealed class ProviderReader:IDisposable
{
 const int MaxBody=4*1024*1024,MaxPages=500;readonly FixtureProviderConfig cfg;readonly HttpClient http;readonly TimeSpan timeout;
 public ProviderReader(FixtureProviderConfig cfg,TimeSpan? requestTimeout=null)
 {
  this.cfg=cfg;timeout=requestTimeout??TimeSpan.FromSeconds(20);if(timeout<=TimeSpan.Zero||timeout>TimeSpan.FromSeconds(30))throw new ArgumentOutOfRangeException(nameof(requestTimeout));
  http=new HttpClient(new SocketsHttpHandler{AllowAutoRedirect=false,UseProxy=false,UseCookies=false,ConnectTimeout=timeout}){Timeout=Timeout.InfiniteTimeSpan};
 }
 public void Dispose()=>http.Dispose();
 void Ensure(bool jelly){if((cfg.Kind==ProviderKind.Jellyfin)!=jelly)throw new InvalidOperationException("Provider kind mismatch");}
 ProviderReadException Fail(ProviderProblem p,int? s=null)=>new(cfg.Kind,p,s);
 async Task<JsonElement> GetAsync(string relative,CancellationToken cancellation)
 {
  if(relative.StartsWith('/')||relative.Contains('\\')||Uri.TryCreate(relative,UriKind.Absolute,out _))throw new InvalidOperationException("Relative route required");
  var uri=new Uri(cfg.Root,relative);
  if(uri.Scheme!=cfg.Root.Scheme||uri.Host!=cfg.Root.Host||uri.Port!=cfg.Root.Port||!uri.AbsolutePath.StartsWith(cfg.Root.AbsolutePath,StringComparison.Ordinal))throw new InvalidOperationException("Origin boundary");
  using var cts=CancellationTokenSource.CreateLinkedTokenSource(cancellation);cts.CancelAfter(timeout);
  using var req=new HttpRequestMessage(HttpMethod.Get,uri);
  if(cfg.Kind==ProviderKind.Jellyfin)req.Headers.TryAddWithoutValidation("Authorization","MediaBrowser Client=\"MediaArchivist\", Device=\"Linux beta\", DeviceId=\"MediaArchivistLinuxBeta\", Version=\"0.3.6-beta.1\", Token=\""+cfg.ApiKey+"\"");
  else req.Headers.Add("X-Api-Key",cfg.ApiKey);
  try
  {
   using var res=await http.SendAsync(req,HttpCompletionOption.ResponseHeadersRead,cts.Token);
   if(!res.IsSuccessStatusCode)throw Fail(ProviderProblem.Status,(int)res.StatusCode);
   if(res.Content.Headers.ContentLength is long size&&size>MaxBody)throw Fail(ProviderProblem.Limit);
   await using var stream=await res.Content.ReadAsStreamAsync(cts.Token);
   using var data=new MemoryStream();var buf=new byte[16384];int n;
   while((n=await stream.ReadAsync(buf,cts.Token))>0){if(data.Length+n>MaxBody)throw Fail(ProviderProblem.Limit);await data.WriteAsync(buf.AsMemory(0,n),cts.Token);}
   if(data.Length==0)throw Fail(ProviderProblem.InvalidResponse);data.Position=0;
   using var doc=await JsonDocument.ParseAsync(data,cancellationToken:cts.Token);return doc.RootElement.Clone();
  }
  catch(OperationCanceledException)when(!cancellation.IsCancellationRequested){throw Fail(ProviderProblem.Timeout);}
  catch(HttpRequestException){throw Fail(ProviderProblem.Transport);}
  catch(IOException){throw Fail(ProviderProblem.Transport);}
  catch(JsonException){throw Fail(ProviderProblem.InvalidResponse);}
 }
 JsonElement ActualArray(JsonElement root,string? prop=null)
 {
  if(prop!=null){if(root.ValueKind!=JsonValueKind.Object||!root.TryGetProperty(prop,out var v))throw Fail(ProviderProblem.InvalidResponse);root=v;}
  if(root.ValueKind!=JsonValueKind.Array)throw Fail(ProviderProblem.InvalidResponse);return root;
 }
 public async Task<IReadOnlyList<JellyProfile>> ReadProfilesAsync(CancellationToken token=default)
 {Ensure(true);return Array(ActualArray(await GetAsync("Users",token))).Select(x=>new JellyProfile(S(x,"Id"),S(x,"Name"))).Where(x=>x.Id!="").ToArray();}
 public async Task<IReadOnlyList<Media>> ReadJellyMediaAsync(bool onlyFavorites=false,DateTime? changedSince=null,int maxPages=1,CancellationToken token=default)
 {
  Ensure(true);if(maxPages<1||maxPages>MaxPages)throw new ArgumentOutOfRangeException(nameof(maxPages));
  var list=new List<Media>();var ids=new HashSet<string>();int start=0;string url=cfg.Root.AbsoluteUri.TrimEnd('/');
  for(int page=0;page<maxPages;page++)
  {
   var data=await GetAsync("Items?UserId="+Uri.EscapeDataString(cfg.ProfileId!)+"&EnableUserData=true&Recursive=true&IncludeItemTypes="+(onlyFavorites?"Movie,Episode,Series":"Movie,Episode")+"&SortBy=DateCreated&SortOrder=Descending&Fields=DateCreated,ProviderIds,Overview,MediaStreams&Limit=200&StartIndex="+start+(onlyFavorites?"&Filters=IsFavorite":"")+(changedSince.HasValue?"&MinDateLastSaved="+Uri.EscapeDataString(changedSince.Value.ToUniversalTime().ToString("o",CultureInfo.InvariantCulture)):""),token);
   var batch=ActualArray(data,"Items");int.TryParse(S(data,"TotalRecordCount"),out var total);int count=batch.GetArrayLength(),added=0;
   if(count>200)throw Fail(ProviderProblem.InvalidResponse);
   foreach(var e in Array(batch)){var id=S(e,"Id");if(id==""||!ids.Add(id))continue;added++;list.Add(JellyItem(e,url,id));}
   start+=count;if(count>0&&added==0)throw Fail(ProviderProblem.RepeatedPage);if(count<200||(total>0&&start>=total))break;
  }
  return list;
 }
 public async Task<ArrCalendar> ReadCalendarAsync(DateOnly day,CancellationToken token=default)
 {
  Ensure(false);string source=cfg.Kind.ToString(),url=cfg.Root.AbsoluteUri.TrimEnd('/');
  var data=ActualArray(await GetAsync("api/v3/calendar?start="+day.AddDays(-30).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture)+"&end="+day.AddDays(90).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture)+"&includeSeries=true",token));
  var all=new List<Media>();var missing=new List<Media>();
  foreach(var e in Array(data))
  {
   if(e.ValueKind!=JsonValueKind.Object)throw Fail(ProviderProblem.InvalidResponse);
   var release=CalendarMedia(e,source,url);if(release==null)continue;all.Add(release);
   bool monitored=S(e,"monitored").Equals("true",StringComparison.OrdinalIgnoreCase);
   if(cfg.Kind==ProviderKind.Sonarr&&e.TryGetProperty("series",out var series)&&S(series,"monitored").Equals("false",StringComparison.OrdinalIgnoreCase))monitored=false;
   if(DateOnly.FromDateTime(release.Date)>=day&&monitored&&S(e,"hasFile").Equals("false",StringComparison.OrdinalIgnoreCase))missing.Add(release);
  }
  return new(all,missing);
 }
 public async Task<IReadOnlyList<Media>> ReadQueueAsync(CancellationToken token=default)
 {
  Ensure(false);string source=cfg.Kind.ToString(), url=cfg.Root.AbsoluteUri.TrimEnd('/');var rows=new List<Media>();var ids=new HashSet<string>();
  for(int page=1;page<=MaxPages;page++)
  {
   var payload=await GetAsync("api/v3/queue?page="+page+"&pageSize=100&includeUnknownSeriesItems=true&includeUnknownMovieItems=true",token);var batch=ActualArray(payload,"records");int count=batch.GetArrayLength(),added=0;
   if(count>100)throw Fail(ProviderProblem.InvalidResponse);
   foreach(var e in Array(batch))
   {
    var id=S(e,"id");if(id==""||!ids.Add(id))continue;added++;
    double.TryParse(S(e,"size"),NumberStyles.Float,CultureInfo.InvariantCulture,out var size);double.TryParse(S(e,"sizeleft"),NumberStyles.Float,CultureInfo.InvariantCulture,out var left);
    if(!double.IsFinite(size)||!double.IsFinite(left)||size<0||left<0)throw Fail(ProviderProblem.InvalidResponse);
    var state=S(e,"status");var tracked=S(e,"trackedDownloadStatus");var stage=S(e,"trackedDownloadState");var progress=size>0?Math.Clamp((1-left/size)*100,0,100):-1;
    var detail=state+" | "+source+(size>0?" | "+progress.ToString("0",CultureInfo.InvariantCulture)+"%":"")+(S(e,"timeleft")!=""?" | ETA "+S(e,"timeleft"):"")+(stage!=""?" | "+stage:"")+(tracked!=""&&tracked!="ok"?" | "+tracked:"");
    rows.Add(new(source+id,S(e,"title"),detail,DateTime.Now,"",url,"Download",Progress:progress));
   }
   int.TryParse(S(payload,"totalRecords"),out var total);if(count>0&&added==0)throw Fail(ProviderProblem.RepeatedPage);if(count<100||(total>0&&page*100>=total))return rows;
  }
  throw Fail(ProviderProblem.Limit);
 }
}
