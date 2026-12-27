public sealed record JellySlice(IReadOnlyList<JellyProfile> Profiles,IReadOnlyList<Media> Media,IReadOnlyList<Media> Favorites);
public sealed record ArrSlice(ArrCalendar Calendar,IReadOnlyList<Media> Queue);
public sealed record ProviderFailure(ProviderKind Provider,ProviderProblem Problem,int? Status);
public sealed record ProviderSnapshot(long Generation,DateTimeOffset ObservedAt,JellySlice Jellyfin,ArrSlice Sonarr,ArrSlice Radarr,IReadOnlyList<ProviderFailure> Failures)
{
 public static ProviderSnapshot Empty {get;}=new(0,DateTimeOffset.MinValue,
   new(Array.Empty<JellyProfile>(),Array.Empty<Media>(),Array.Empty<Media>()),
   new(new(Array.Empty<Media>(),Array.Empty<Media>()),Array.Empty<Media>()),
   new(new(Array.Empty<Media>(),Array.Empty<Media>()),Array.Empty<Media>()),Array.Empty<ProviderFailure>());
}
/// <summary>Fixture-only serialized refresh coordinator with atomic snapshot and per-provider last-known retention.</summary>
public sealed class ProviderSnapshotReader
{
 readonly ProviderReader jellyfin,sonarr,radarr;
 readonly SemaphoreSlim refreshGate=new(1,1);
 ProviderSnapshot current=ProviderSnapshot.Empty;
 public ProviderSnapshot Current=>Volatile.Read(ref current);
 public ProviderSnapshotReader(ProviderReader jellyfin,ProviderReader sonarr,ProviderReader radarr){this.jellyfin=jellyfin;this.sonarr=sonarr;this.radarr=radarr;}
 async Task<ArrSlice> ReadArr(ProviderReader reader,DateOnly day,CancellationToken token)
 {
  var cal=await reader.ReadCalendarAsync(day,token);var q=await reader.ReadQueueAsync(token);
  return new(new(System.Array.AsReadOnly(cal.Upcoming.ToArray()),System.Array.AsReadOnly(cal.Missing.ToArray())),System.Array.AsReadOnly(q.ToArray()));
 }
 async Task<JellySlice> ReadJelly(CancellationToken token)
 {
  var p=await jellyfin.ReadProfilesAsync(token);var m=await jellyfin.ReadJellyMediaAsync(maxPages:2,token:token);var f=await jellyfin.ReadJellyMediaAsync(onlyFavorites:true,token:token);
  return new(System.Array.AsReadOnly(p.ToArray()),System.Array.AsReadOnly(m.ToArray()),System.Array.AsReadOnly(f.ToArray()));
 }
 static async Task<(T Result,ProviderFailure? Failure)> Observe<T>(Func<Task<T>> read,T prior)
 {
  try{return(await read(),null);}
  catch(ProviderReadException e){return(prior,new(e.Provider,e.Problem,e.HttpStatus));}
 }
 public async Task<ProviderSnapshot> RefreshAsync(DateOnly day,CancellationToken token=default)
 {
  await refreshGate.WaitAsync(token);
  try
  {
   var prior=Current;var jt=Observe(()=>ReadJelly(token),prior.Jellyfin);var st=Observe(()=>ReadArr(sonarr,day,token),prior.Sonarr);var rt=Observe(()=>ReadArr(radarr,day,token),prior.Radarr);
   await Task.WhenAll(jt,st,rt);token.ThrowIfCancellationRequested();var j=await jt;var s=await st;var r=await rt;
   var failures=System.Array.AsReadOnly(new[]{j.Failure,s.Failure,r.Failure}.OfType<ProviderFailure>().ToArray());
   var next=new ProviderSnapshot(prior.Generation+1,DateTimeOffset.UtcNow,j.Result,s.Result,r.Result,failures);
   Volatile.Write(ref current,next);return next;
  }
  finally{refreshGate.Release();}
 }
}
