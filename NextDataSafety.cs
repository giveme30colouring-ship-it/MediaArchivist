using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

internal static class NextDataSafety
{
    // 011 - ISO civil dates stay civil; timestamp offsets convert to the local day/time.
    internal static DateTime ProviderDate(string value)
    {
        if(DateTime.TryParseExact(value,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var date))
            return DateTime.SpecifyKind(date,DateTimeKind.Unspecified);
        if(!Regex.IsMatch(value,@"\A\d{4}-\d{2}-\d{2}T\d{2}:\d{2}"))return DateTime.MinValue;
        return DateTimeOffset.TryParse(value,CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal,out var time)
            ?time.LocalDateTime:DateTime.MinValue;
    }

    // 012 - URL credential parameters may be percent-encoded or in fragments.
    internal static string PublicLink(string value)
    {
        if(!Uri.TryCreate(value,UriKind.Absolute,out var u)||u.Scheme is not ("http" or "https")||
           u.UserInfo!=""||ContainsSecret(u.Query)||ContainsSecret(u.Fragment))return "";
        return u.AbsoluteUri;
    }
    private static bool ContainsSecret(string query)
    {
        var decoded=query;
        for(int i=0;i<3;i++)
        {
            try{var next=Uri.UnescapeDataString(decoded).Replace('+',' ');if(next==decoded)break;decoded=next;}catch{return true;}
        }
        if(decoded.Any(char.IsControl)) return true;
        return Regex.IsMatch(decoded,@"(?:^|[?&#;/\s])(?:api[_-]?key|apikey|token|access[_-]?token|refresh[_-]?token|auth|authorization|password|passwd|secret|credential|session[_-]?id|x-emby-token|x-api-key)\s*=",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant)
               || Regex.IsMatch(decoded,@"(?:api[_-]?key|access[_-]?token|password|credential|authorization|secret)\s*:",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    }

    // 013 - artwork host allow-list does not authorize forwarding provider queries/fragments.
    internal static string PublicPoster(string value)
    {
        if(!Uri.TryCreate(value,UriKind.Absolute,out var u)||u.Scheme!="https"||!u.IsDefaultPort||
           u.UserInfo!=""||u.Query!=""||u.Fragment!=""||
           u.Host.ToLowerInvariant() is not ("image.tmdb.org" or "artworks.thetvdb.com" or "thetvdb.com" or "www.thetvdb.com"))return "";
        return u.AbsoluteUri;
    }

    // 014 - constrained TMDB relative API route and bounded token-bearing request.
    internal static HttpRequestMessage TmdbRequest(string route,string token)
    {
        if(string.IsNullOrWhiteSpace(route)||route.Length>2048||route[0]=='/'||route.Contains('\\')||route.Contains('#')||
           route.Any(char.IsControl))throw new ArgumentException("Invalid TMDB API route.");
        var relativePath=route.Split('?')[0];
        if(relativePath.Split('/').Any(s=>s.Length==0||s=="."||s==".."||s.Contains('%')||s.Contains(':')))
            throw new ArgumentException("Invalid TMDB API path.");
        var uri=new Uri("https://api.themoviedb.org/3/"+route);
        if(uri.Host!="api.themoviedb.org"||!uri.AbsolutePath.StartsWith("/3/",StringComparison.Ordinal)||!uri.IsDefaultPort)
            throw new ArgumentException("Invalid TMDB API destination.");
        var key=ProviderInterop.ValidateToken(token,false);
        var req=new HttpRequestMessage(HttpMethod.Get,uri);
        req.Headers.Authorization=new AuthenticationHeaderValue("Bearer",key);
        return req;
    }
    internal static async Task<JsonElement> TmdbReadAsync(HttpClient client,string route,string key,int maxBytes=16*1024*1024)
    {
        using var req=TmdbRequest(route,key);
        using var deadline=new CancellationTokenSource(client.Timeout==Timeout.InfiniteTimeSpan?TimeSpan.FromSeconds(20):client.Timeout);
        using var response=await client.SendAsync(req,HttpCompletionOption.ResponseHeadersRead,deadline.Token);
        response.EnsureSuccessStatusCode();
        if(response.Content.Headers.ContentLength>maxBytes)throw new InvalidDataException("TMDB response too large.");
        using var body=await response.Content.ReadAsStreamAsync(deadline.Token);
        var bytes=await NextProviderSafety.BoundedReadAsync(body,maxBytes,deadline.Token)??throw new InvalidDataException("TMDB response too large.");
        using var doc=JsonDocument.Parse(bytes);
        if(doc.RootElement.ValueKind!=JsonValueKind.Object)throw new InvalidDataException("Unexpected TMDB response.");
        return doc.RootElement.Clone();
    }

    // 015 - malformed/duplicate internal Arr identities cannot establish a complete inventory.
    internal static void AcceptArrItem(HashSet<int> seen,string id)
    {
        if(!int.TryParse(id,NumberStyles.None,CultureInfo.InvariantCulture,out var parsed)||parsed<=0||!seen.Add(parsed))
            throw new InvalidDataException("Malformed or repeated Arr inventory identity.");
    }

    // 016 - only canonical matching coverage permits negative duplicate confirmation.
    internal static bool CanonicalCoverage(bool tv,string tmdb,string tvdb)
      => int.TryParse(tv?tvdb:tmdb,NumberStyles.None,CultureInfo.InvariantCulture,out var value)&&value>0;
    internal static bool CanConfirmAbsent(bool arrComplete,bool jellyComplete,bool externalIdsVerified,bool tv,int tvdbId)
      => arrComplete&&jellyComplete&&externalIdsVerified&&(!tv||tvdbId>0);

    // 018 - unique sibling temporary file, flush before replacement, keep old on write failure.
    internal static void WriteAtomic(string path,Action<Stream> write)
    {
        var target=Path.GetFullPath(path);var parent=Path.GetDirectoryName(target)??throw new ArgumentException("No parent.");
        var temp=Path.Combine(parent,Path.GetFileName(target)+"."+Guid.NewGuid().ToString("N")+".writing");
        bool committed=false;
        try{using(var fs=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None,32768,FileOptions.WriteThrough)){write(fs);fs.Flush(true);}
            File.Move(temp,target,true);committed=true;
        }
        finally{if(!committed&&File.Exists(temp))try{File.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){}}
    }

    // 019 - a cached index cannot be treated as complete without coherent timestamps/total.
    internal static bool CompleteIndex(DateTime full,DateTime delta,int total,int count,DateTime now)
      => full>DateTime.MinValue&&delta>=full&&delta<=now.AddMinutes(5)&&total>=0&&count==total;
    internal static T? ReadBoundedJson<T>(string path,int limit)
    {
        var f=new FileInfo(path);
        if(!f.Exists||f.Length>limit||(f.Attributes&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException("Invalid local index size or path.");
        using var fs=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);
        var bytes=NextProviderSafety.BoundedReadAsync(fs,limit,CancellationToken.None).GetAwaiter().GetResult()??throw new InvalidDataException("Local index too large.");
        return JsonSerializer.Deserialize<T>(bytes);
    }


    internal static bool BackupName(string name,IEnumerable<string> allowed)=>allowed.Contains(name,StringComparer.Ordinal)||Regex.IsMatch(name,@"\A(?:interest|later)-[0-9A-Fa-f]{64}\.json\z");
    internal static string SafeLocalFile(string dir,string name)
    {
        if(string.IsNullOrWhiteSpace(name)||name!=Path.GetFileName(name)||name.Contains(':')||name.Any(char.IsControl)||name=="."||name=="..")throw new InvalidDataException("Unsafe file name.");
        if((File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException("Unsafe configuration directory.");
        var path=Path.Combine(dir,name);if(File.Exists(path)&&(File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException("Unsafe local file.");
        return path;
    }
    internal static string ApplyBackup(string dir,Dictionary<string,byte[]> files,Action<string,byte[]>? replace=null)
    {
        replace??=(path,bytes)=>WriteAtomic(path,s=>s.Write(bytes));
        var paths=files.Keys.ToDictionary(n=>n,n=>SafeLocalFile(dir,n),StringComparer.OrdinalIgnoreCase);
        var backup=Path.Combine(dir,"restore-backup-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(backup);
        var existed=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(var p in paths)if(File.Exists(p.Value)){File.Copy(p.Value,Path.Combine(backup,p.Key),false);existed.Add(p.Key);}
        var attempted=new List<string>();
        try{foreach(var p in files){attempted.Add(p.Key);replace(paths[p.Key],p.Value);}return backup;}
        catch(Exception original)
        {
            var errors=new List<Exception>();foreach(var n in attempted.AsEnumerable().Reverse())
            {try{if(existed.Contains(n))WriteAtomic(paths[n],s=>{using var input=File.OpenRead(Path.Combine(backup,n));input.CopyTo(s);});else if(File.Exists(paths[n]))File.Delete(paths[n]);}catch(Exception e){errors.Add(e);}}
            if(errors.Count>0)throw new IOException("Restore failed; rollback incomplete. Local backup remains available.",new AggregateException(errors.Prepend(original)));
            throw new IOException("Restore failed; original files restored.",original);
        }
    }
    internal static bool ValidProviderUrl(string value)=>Uri.TryCreate(value,UriKind.Absolute,out var u)&&u.Scheme is ("http" or "https")&&u.UserInfo==""&&u.Query==""&&u.Fragment==""&&!string.IsNullOrWhiteSpace(u.Host);
    internal static void ValidateBackupSchemas(Dictionary<string,byte[]> files,Func<string,string> decrypt)
    {
        foreach(var e in files){using var doc=JsonDocument.Parse(e.Value);var root=doc.RootElement;
            bool set=e.Key.StartsWith("interest-",StringComparison.Ordinal)||e.Key.StartsWith("later-",StringComparison.Ordinal);
            bool clients=e.Key=="torrent-clients.json";
            if(root.ValueKind!=(set||clients?JsonValueKind.Array:JsonValueKind.Object))throw new InvalidDataException("Wrong configuration record shape.");
            if(set&&root.EnumerateArray().Any(x=>x.ValueKind!=JsonValueKind.String||string.IsNullOrWhiteSpace(x.GetString())))throw new InvalidDataException("Wrong saved collection item.");
            if(clients&&root.EnumerateArray().Any(x=>x.ValueKind!=JsonValueKind.Object))throw new InvalidDataException("Wrong torrent client record.");
            if(e.Key=="settings.json")
            {
                foreach(var name in new[]{"Jellyfin","Sonarr","Radarr"})if(root.TryGetProperty(name,out var v)&&(v.ValueKind!=JsonValueKind.String||!ValidProviderUrl(v.GetString()??"")))throw new InvalidDataException("Invalid provider URL.");
                foreach(var name in new[]{"JKey","SKey","RKey","TmdbKey"})CheckSecret(root,name,decrypt);
            }
            if(e.Key=="updates.json")CheckSecret(root,"Token",decrypt);
            if(clients)foreach(var c in root.EnumerateArray())CheckSecret(c,"Password",decrypt);
        }
    }
    static void CheckSecret(JsonElement root,string name,Func<string,string> decrypt)
    {
        if(!root.TryGetProperty(name,out var v))return;
        if(v.ValueKind!=JsonValueKind.String)throw new InvalidDataException("Invalid protected credential.");
        var encrypted=v.GetString()??"";if(encrypted=="")return;
        try{if(string.IsNullOrEmpty(decrypt(encrypted)))throw new InvalidDataException();}
        catch{throw new InvalidDataException("Protected credential is not available to this Windows account.");}
    }
    internal static void CreateBackup(string dir,string destination,IEnumerable<string> names,IEnumerable<string> allowed,int limit=2*1024*1024,int aggregate=16*1024*1024,int countCap=500)
    {
        var selected=names.Distinct(StringComparer.Ordinal).Where(n=>BackupName(n,allowed)).Select(n=>(Name:n,Path:SafeLocalFile(dir,n))).Where(e=>File.Exists(e.Path)).ToArray();
        if(selected.Length>countCap||selected.Any(e=>Path.GetFullPath(e.Path).Equals(Path.GetFullPath(destination),StringComparison.OrdinalIgnoreCase)))throw new InvalidDataException("Unsafe backup destination or entry count.");
        long total=0;
        WriteAtomic(destination,output=>{using var zip=new ZipArchive(output,ZipArchiveMode.Create,true);
            foreach(var e in selected){using var input=File.OpenRead(e.Path);var bytes=NextProviderSafety.BoundedReadAsync(input,limit,CancellationToken.None).GetAwaiter().GetResult()??throw new InvalidDataException("Backup file too large.");
                total+=bytes.Length;if(total>aggregate)throw new InvalidDataException("Backup aggregate too large.");
                using var entry=zip.CreateEntry(e.Name).Open();entry.Write(bytes);}
        });
    }
    internal static bool CanRestore(params bool[] busy)=>!busy.Any(x=>x);
    internal static bool ValidMonitor(DateTime at,string key,double a,double b,DateTime now)=>at>=now.AddDays(-31)&&at<=now.AddMinutes(5)&&!string.IsNullOrWhiteSpace(key)&&key.Length<=256&&double.IsFinite(a)&&double.IsFinite(b)&&a>=0&&b>=0;
    internal static string DownloadTemp(string dir,string name)=>Path.Combine(dir,Path.GetFileName(name)+"."+Guid.NewGuid().ToString("N")+".download");
    internal static async Task CopyExact(Stream input,Stream output,long expected,CancellationToken cancel)
    {
        if(expected<=0)throw new InvalidDataException("Invalid expected download length.");
        byte[] buffer=new byte[65536];long total=0;
        for(int n;(n=await input.ReadAsync(buffer,cancel))>0;){total+=n;if(total>expected)throw new InvalidDataException("Download exceeded expected size.");await output.WriteAsync(buffer.AsMemory(0,n),cancel);}
        if(total!=expected)throw new InvalidDataException("Unexpected file length.");
        await output.FlushAsync(cancel);
    }
    internal static bool ValidWindow(double left,double top,double width,double height)=>double.IsFinite(left)&&double.IsFinite(top)&&double.IsFinite(width)&&double.IsFinite(height)&&width>0&&height>0;

    internal static string PosterScope(string indexScope,string protectedToken)=>Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(indexScope+"|"+protectedToken)));
    internal static IEnumerable<FileInfo> OwnedPosterFiles(string root)
    {
        if(!Directory.Exists(root)||(File.GetAttributes(root)&FileAttributes.ReparsePoint)!=0)yield break;
        foreach(var folder in new DirectoryInfo(root).EnumerateDirectories())
        {
            if((folder.Attributes&FileAttributes.ReparsePoint)!=0||folder.Name!="external"&&!Regex.IsMatch(folder.Name,@"\A[0-9a-fA-F]{64}\z"))continue;
            var len=folder.Name=="external"?64:32;
            foreach(var f in folder.EnumerateFiles("*.img",SearchOption.TopDirectoryOnly))
                if((f.Attributes&FileAttributes.ReparsePoint)==0&&Regex.IsMatch(f.Name,@"\A[0-9a-fA-F]{"+len+@"}\.img\z"))yield return f;
        }
    }
    internal static bool ActiveSession(Dictionary<string,DateTime> sessions,HashSet<string> readers,string? token,DateTime now)
    {
        foreach(var expired in sessions.Where(x=>x.Value<=now).Select(x=>x.Key).ToList()){sessions.Remove(expired);readers.Remove(expired);}
        return token!=null&&token.Length==64&&sessions.ContainsKey(token);
    }
    internal static void MakeSessionRoom(Dictionary<string,DateTime> sessions,HashSet<string> readers,DateTime now,int limit=100)
    {
        ActiveSession(sessions,readers,null,now);
        while(sessions.Count>=limit){var oldest=sessions.OrderBy(x=>x.Value).First().Key;sessions.Remove(oldest);readers.Remove(oldest);}
    }
    internal static bool AllowLogin(Queue<DateTime> attempts,DateTime now,int max=5)
    {
        while(attempts.Count>0&&(attempts.Peek()>now||now-attempts.Peek()>=TimeSpan.FromMinutes(1)))attempts.Dequeue();
        if(attempts.Count>=max)return false;attempts.Enqueue(now);return true;
    }
    internal static async Task<JsonElement> TorrentJson(HttpResponseMessage response,int max=32*1024*1024)
    {
        response.EnsureSuccessStatusCode();
        if(response.Content.Headers.ContentLength>max)throw new InvalidDataException("Client response too large.");
        using var deadline=new CancellationTokenSource(TimeSpan.FromSeconds(15));
        using var input=await response.Content.ReadAsStreamAsync(deadline.Token);
        var bytes=await NextProviderSafety.BoundedReadAsync(input,max,deadline.Token)??throw new InvalidDataException("Client response too large.");
        using var doc=JsonDocument.Parse(bytes);if(doc.RootElement.ValueKind is not (JsonValueKind.Object or JsonValueKind.Array))throw new InvalidDataException("Unexpected client response.");
        return doc.RootElement.Clone();
    }
    internal static bool ValidTorrentClient(string? id,string? type,string? url,HashSet<string> seen)
       => !string.IsNullOrWhiteSpace(id)&&id.Length<=128&&(type is "qBittorrent" or "Transmission" or "Deluge")&&url!=null&&ValidProviderUrl(url)&&seen.Add(id);
    internal static long TotalRate(IEnumerable<long> rates)
    {
        long sum=0;foreach(var n in rates){if(n<=0)continue;if(long.MaxValue-sum<n)return long.MaxValue;sum+=n;}return sum;
    }

    internal static void SaveJson<T>(string path,T value)=>WriteAtomic(path,s=>JsonSerializer.Serialize(s,value));
    internal static Dictionary<string,int> PagePrefs(string path,IEnumerable<int> sizes)
    {
        var d=ReadBoundedJson<Dictionary<string,int>>(path,65536)??new();
        var set=sizes.ToHashSet();return d.Where(e=>!string.IsNullOrWhiteSpace(e.Key)&&e.Key.Length<=128&&set.Contains(e.Value)).Take(100).ToDictionary(x=>x.Key,x=>x.Value);
    }
    internal static int PageCount(int total,int size)=>total<=0?1:size<=0?1:1+(total-1)/size;
    internal static bool ValidRequest(string? scope,DateTime at,int id,DateTime now)=>scope!=null&&Regex.IsMatch(scope,@"\A[0-9a-fA-F]{64}\z")&&id>0&&at>DateTime.MinValue&&at<=now.AddMinutes(5);
    internal static bool ValidInterest(string? value)=>value!=null&&Regex.IsMatch(value,@"\A[MS]:[0-9a-fA-F]{32}\z");
    internal static HashSet<string> ReadSet(string path,Func<string,bool> valid,int max=30000)
    {
        var saved=ReadBoundedJson<HashSet<string>>(path,4*1024*1024)??new();
        if(saved.Count>max)throw new InvalidDataException("Saved collection exceeds limit.");
        return saved.Where(v=>v!=null&&valid(v)).ToHashSet(StringComparer.OrdinalIgnoreCase);
    }
    internal static bool ValidNotice(DateTime at,string? category,string? message,DateTime now)=>at>DateTime.MinValue&&at<=now.AddMinutes(5)&&!string.IsNullOrWhiteSpace(category)&&category.Length<=80&&!string.IsNullOrWhiteSpace(message)&&message.Length<=4096;
    internal static string DiagnosticLine(string message)
    {
        var safe=Regex.Replace(message,@"(?i)\b(authorization)\s*[:=]\s*(?:bearer|basic)\s+[^&\s,;]+","$1=[redacted]");safe=Regex.Replace(safe,@"(?i)\b(api[_-]?key|token|password|authorization|secret|credential|access[_-]?token)\s*[:=]\s*[^&\s,;]+","$1=[redacted]");
        safe=Regex.Replace(safe,@"(?i)\bbearer\s+[^&\s,;]+","Bearer [redacted]");
        safe=new string(safe.Select(c=>char.IsControl(c)?' ':c).ToArray());
        return safe.Length>1000?safe[..1000]:safe;
    }
    internal static string PosterCachePath(string dataRoot,string scope,string fileName)
    {
        if(!Directory.Exists(dataRoot)||(File.GetAttributes(dataRoot)&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException("Unsafe poster data root.");
        if(scope!="external"&&!Regex.IsMatch(scope,@"\A[0-9a-fA-F]{64}\z"))throw new InvalidDataException("Invalid poster scope.");
        var root=Path.Combine(dataRoot,"posters");Directory.CreateDirectory(root);
        if((File.GetAttributes(root)&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException("Unsafe poster root.");
        var dir=Path.Combine(root,scope);Directory.CreateDirectory(dir);
        if((File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException("Unsafe poster scope path.");
        var expected=scope=="external"?64:32;
        if(!Regex.IsMatch(fileName,@"\A[0-9a-fA-F]{"+expected+@"}\.img\z"))throw new InvalidDataException("Invalid poster cache file name.");
        return SafeLocalFile(dir,fileName);
    }
    internal static bool SameScope(object requested,object current)=>ReferenceEquals(requested,current);
    internal static double SafeRating(string? value)=>double.TryParse(value,NumberStyles.Float,CultureInfo.InvariantCulture,out var n)&&double.IsFinite(n)&&n>=0&&n<=10?n:-1;

    internal static bool CalendarResult(HashSet<(int Id,int Type)> seen,int id,int type,string date,DateTime first,DateTime last)
        => id>0&&type is 3 or 4&&DateTime.TryParseExact(date,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var day)&&day>=first&&day<=last&&seen.Add((id,type));
    internal static Version? StableVersion(JsonElement row)
    {
        if(row.ValueKind!=JsonValueKind.Object||!row.TryGetProperty("draft",out var d)||d.ValueKind!=JsonValueKind.False||!row.TryGetProperty("prerelease",out var p)||p.ValueKind!=JsonValueKind.False||!row.TryGetProperty("tag_name",out var t)||t.ValueKind!=JsonValueKind.String)return null;
        string tag=(t.GetString()??"").TrimStart('v','V');if(!Regex.IsMatch(t.GetString()??"",@"\A[vV]?(?:0|[1-9][0-9]*)\.(?:0|[1-9][0-9]*)\.(?:0|[1-9][0-9]*)\z")||!Version.TryParse(tag,out var version))return null;
        return version;
    }
    internal static bool SelectReleaseAsset(JsonElement row,string name,out long id,out long size,out string digest)
    {
        id=size=0;digest="";
        if(row.ValueKind!=JsonValueKind.Object||!row.TryGetProperty("assets",out var assets)||assets.ValueKind!=JsonValueKind.Array)return false;
        var matches=assets.EnumerateArray().Where(a=>a.ValueKind==JsonValueKind.Object&&a.TryGetProperty("name",out var n)&&n.ValueKind==JsonValueKind.String&&n.GetString()==name).ToList();
        if(matches.Count!=1)return false;var a=matches[0];
        if(!a.TryGetProperty("state",out var state)||state.ValueKind!=JsonValueKind.String||state.GetString()!="uploaded")return false;
        if(!a.TryGetProperty("id",out var aid)||aid.ValueKind!=JsonValueKind.Number||!aid.TryGetInt64(out id)||id<=0)return false;
        if(!a.TryGetProperty("size",out var len)||len.ValueKind!=JsonValueKind.Number||!len.TryGetInt64(out size)||size<1||size>200*1024*1024)return false;
        if(!a.TryGetProperty("digest",out var dig)||dig.ValueKind!=JsonValueKind.String||!Regex.IsMatch(dig.GetString()??"",@"\Asha256:[0-9a-fA-F]{64}\z"))return false;
        digest=dig.GetString()![7..];return true;
    }
    internal static bool TrustedReleaseDownload(Uri uri)
       => uri.Scheme=="https"&&uri.IsDefaultPort&&uri.UserInfo==""&&uri.Fragment==""&&(uri.Host is "release-assets.githubusercontent.com" or "objects.githubusercontent.com"||uri.Host=="github.com"&&uri.AbsolutePath.StartsWith("/giveme30colouring-ship-it/MediaArchivist/releases/download/",StringComparison.OrdinalIgnoreCase));
    internal static bool ValidForm(string? type,long? length)
       => length is >=0 and <=4096&&type!=null&&type.Split(';')[0].Trim().Equals("application/x-www-form-urlencoded",StringComparison.OrdinalIgnoreCase);
    internal static bool ValidCsrf(string? cookie,string? field)=>cookie!=null&&field!=null&&Regex.IsMatch(cookie,@"\A[0-9a-fA-F]{64}\z")&&Regex.IsMatch(field,@"\A[0-9a-fA-F]{64}\z")&&System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(cookie),Encoding.UTF8.GetBytes(field));
    internal static bool ValidPasswordHash(string? hash)=>hash!=null&&hash.Length==89&&Regex.IsMatch(hash,@"\A[A-Za-z0-9+/]{43}=:[A-Za-z0-9+/]{43}=\z");

    internal static bool SameEndpoint(string left,string right)
    {
        if(!Uri.TryCreate(left.Trim().TrimEnd('/'),UriKind.Absolute,out var a)||!Uri.TryCreate(right.Trim().TrimEnd('/'),UriKind.Absolute,out var b))return false;
        return a.GetLeftPart(UriPartial.Authority).Equals(b.GetLeftPart(UriPartial.Authority),StringComparison.OrdinalIgnoreCase)&&a.AbsolutePath.Equals(b.AbsolutePath,StringComparison.Ordinal)&&a.Query==b.Query&&a.Fragment==b.Fragment&&a.UserInfo==""&&b.UserInfo=="";
    }
    internal static string[] ProfileIds(IEnumerable<string> ids)
    {
        var result=ids.ToArray();if(result.Length>5000||result.Any(x=>!Regex.IsMatch(x??"",@"\A[0-9a-fA-F]{32}\z"))||result.Distinct(StringComparer.OrdinalIgnoreCase).Count()!=result.Length)throw new InvalidDataException("Invalid profile inventory.");
        return result;
    }
    internal static bool IndexMatchesCount(bool complete,int count,int reported)=>complete&&reported>=0&&count==reported;
    internal static IReadOnlyList<string> ResumeIds(IEnumerable<string> ids)
    {
        return ids.Where(x=>Regex.IsMatch(x??"",@"\A[0-9a-fA-F]{32}\z")).Distinct(StringComparer.OrdinalIgnoreCase).Take(40).ToArray();
    }
    internal static string QueueSample(Dictionary<string,(double Left,DateTime At)> samples,string id,double left,string state,DateTime now,int cap=3000)
    {
        if(!double.IsFinite(left)||left<0||!state.Equals("downloading",StringComparison.OrdinalIgnoreCase)){samples.Remove(id);return "";}
        string rate="";if(samples.TryGetValue(id,out var prev)){double secs=(now-prev.At).TotalSeconds;if(secs>=10&&secs<=1800&&prev.Left>=left&&double.IsFinite(prev.Left))rate=((prev.Left-left)/secs/1048576).ToString("0.0",CultureInfo.InvariantCulture)+" MiB/s avg";}
        if(!samples.ContainsKey(id)&&samples.Count>=cap)samples.Remove(samples.OrderBy(x=>x.Value.At).First().Key);
        samples[id]=(left,now);return rate;
    }
    internal static bool ValidQualityEvent(DateTime detected,string id,string before,string after,DateTime now)
      => detected>DateTime.MinValue&&detected<=now.AddMinutes(5)&&Regex.IsMatch(id??"",@"\A[0-9a-fA-F]{32}\z")&&!string.IsNullOrWhiteSpace(before)&&before.Length<=100&&!string.IsNullOrWhiteSpace(after)&&after.Length<=100;

    internal static bool SafeImageDimensions(byte[] bytes)
    {
        bool size(long width,long height)=>width>0&&height>0&&width<=12000&&height<=12000&&width*height<=40000000;
        if(bytes.Length>=33&&bytes.AsSpan().StartsWith(new byte[]{137,80,78,71,13,10,26,10})&&
          bytes.AsSpan(8,8).SequenceEqual(new byte[]{0,0,0,13,73,72,68,82}))
        {
            uint width=System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(16,4));
            uint height=System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(20,4));
            return size(width,height);
        }
        if(bytes.Length<12||bytes[0]!=255||bytes[1]!=216)return false;
        int i=2;
        while(i<bytes.Length)
        {
            if(bytes[i++]!=255)return false;while(i<bytes.Length&&bytes[i]==255)i++;
            if(i>=bytes.Length)return false;int marker=bytes[i++];
            if(marker is 0xd9 or 0xda)return false;
            if(marker==0x01||marker is >=0xd0 and <=0xd7)continue;
            if(i+2>bytes.Length)return false;int len=(bytes[i]<<8)|bytes[i+1];
            if(len<2||len>bytes.Length-i)return false;
            if(marker is 0xc0 or 0xc1 or 0xc2 or 0xc3 or 0xc5 or 0xc6 or 0xc7 or 0xc9 or 0xca or 0xcb or 0xcd or 0xce or 0xcf)
                return len>=8&&size((bytes[i+5]<<8)|bytes[i+6],(bytes[i+3]<<8)|bytes[i+4]);
            i+=len;
        }
        return false;
    }
    internal static bool ValidDetailJellyfinArt(string baseUrl,string request)
    {
        if(!Uri.TryCreate(baseUrl.TrimEnd('/'),UriKind.Absolute,out var b)||!Uri.TryCreate(request,UriKind.Absolute,out var u)||u.UserInfo!=""||u.Fragment!=""||!u.GetLeftPart(UriPartial.Authority).Equals(b.GetLeftPart(UriPartial.Authority),StringComparison.OrdinalIgnoreCase))return false;
        var prefix=b.AbsoluteUri.TrimEnd('/')+"/Items/";
        if(!u.AbsoluteUri.StartsWith(prefix,StringComparison.Ordinal))return false;
        return Regex.IsMatch(u.AbsoluteUri[prefix.Length..],@"\A[0-9a-fA-F]{32}/Images/(?:Primary\?maxWidth=150|Backdrop/0\?maxWidth=780)\z");
    }
    internal static string ArtToken(byte[] salt,string scope,string url)
      => Convert.ToHexString(System.Security.Cryptography.HMACSHA256.HashData(salt,Encoding.UTF8.GetBytes(scope+"|"+url)));
    internal static bool ProviderDataChanged(params (string Previous,string Next)[] fields)=>fields.Any(x=>!string.Equals(x.Previous,x.Next,StringComparison.Ordinal));
    internal static bool ValidSettingsBounds(int port,int minutes)=>port>=1024&&port<=65535&&minutes>=0&&minutes<=1440;
    internal static bool KnownPage(string? page,IEnumerable<string> allowed)=>page!=null&&page!="Settings"&&page!="Downloading"&&allowed.Contains(page,StringComparer.Ordinal);
    internal static byte[] CompressBounded<T>(T value,int maxRaw=128*1024*1024,int maxCompressed=64*1024*1024)
    {
        using var buffer=new MemoryStream();
        using(var compressed=new CappedOutput(buffer,maxCompressed))
        using(var gzip=new GZipStream(compressed,CompressionLevel.Fastest,true))
        using(var raw=new CappedOutput(gzip,maxRaw))JsonSerializer.Serialize(raw,value);
        return buffer.ToArray();
    }
    private sealed class CappedOutput:Stream
    {
        readonly Stream target;readonly long limit;long count;
        internal CappedOutput(Stream target,long limit){this.target=target;this.limit=limit;}
        public override bool CanWrite=>true;public override bool CanRead=>false;public override bool CanSeek=>false;public override long Length=>count;public override long Position{get=>count;set=>throw new NotSupportedException();}
        public override void Flush()=>target.Flush();
        public override int Read(byte[] buffer,int offset,int count)=>throw new NotSupportedException();
        public override long Seek(long offset,SeekOrigin origin)=>throw new NotSupportedException();
        public override void SetLength(long value)=>throw new NotSupportedException();
        public override void Write(byte[] buffer,int offset,int length){if(length>limit-count)throw new InvalidDataException("Dashboard snapshot exceeds supported size.");target.Write(buffer,offset,length);count+=length;}
        public override void Write(ReadOnlySpan<byte> buffer){if(buffer.Length>limit-count)throw new InvalidDataException("Dashboard snapshot exceeds supported size.");target.Write(buffer);count+=buffer.Length;}
    }
    // 020 - backup entries are bounded during read, including aggregate decompressed bytes.
    internal static Dictionary<string,byte[]> ReadBackup(ZipArchive zip,IEnumerable<string> allowed,int limit=2*1024*1024,int aggregate=16*1024*1024,int countCap=500)
    {
        if(zip.Entries.Count>countCap)throw new InvalidDataException("Backup has too many entries.");
        var expected=new HashSet<string>(allowed,StringComparer.Ordinal);
        var files=new Dictionary<string,byte[]>(StringComparer.OrdinalIgnoreCase);
        long total=0;
        foreach(var entry in zip.Entries)
        {
            var name=entry.FullName;
            if(name.Length==0||name.Contains('/')||name.Contains('\\')||name.Contains(':')||name=="."||name==".."||name.Any(char.IsControl))
                throw new InvalidDataException("Invalid backup entry path.");
            if(!expected.Contains(name)&&!Regex.IsMatch(name,@"\A(?:interest|later)-[0-9A-Fa-f]{64}\.json\z"))
            {
                if(expected.Any(x=>x.Equals(name,StringComparison.OrdinalIgnoreCase)))throw new InvalidDataException("Unexpected backup name case.");
                continue;
            }
            if(entry.Length>limit||total+entry.Length>aggregate||files.ContainsKey(name))
                throw new InvalidDataException("Invalid, duplicate or oversized backup entry.");
            using var input=entry.Open();
            var data=NextProviderSafety.BoundedReadAsync(input,limit,CancellationToken.None).GetAwaiter().GetResult()??throw new InvalidDataException("Oversized backup entry.");
            total+=data.Length;if(total>aggregate)throw new InvalidDataException("Backup aggregate too large.");
            using var doc=JsonDocument.Parse(data);
            if(doc.RootElement.ValueKind is not (JsonValueKind.Object or JsonValueKind.Array))throw new InvalidDataException("Invalid backup JSON root.");
            files.Add(name,data);
        }
        return files;
    }
}

// 017 - provider-ID metadata cache is scoped, time bounded, and evicts oldest records.
internal sealed class ScopedMetadataCache<TKey,TValue> where TKey:notnull
{
    readonly int limit;
    readonly TimeSpan ttl;
    readonly Dictionary<TKey,(DateTime At,TValue Value)> data=new();
    object? scope;
    internal ScopedMetadataCache(int limit,TimeSpan ttl){this.limit=limit;this.ttl=ttl;}
    internal void Clear(){lock(data){scope=null;data.Clear();}}
    void Ensure(object config){if(!ReferenceEquals(scope,config)){scope=config;data.Clear();}}
    internal bool TryGet(object config,TKey key,DateTime now,out TValue value)
    {
        lock(data){Ensure(config);if(data.TryGetValue(key,out var result)&&now>=result.At&&now-result.At<ttl){value=result.Value;return true;}data.Remove(key);value=default!;return false;}
    }
    internal void Store(object config,TKey key,TValue value,DateTime now)
    {
        lock(data){Ensure(config);if(!data.ContainsKey(key)&&data.Count>=limit)data.Remove(data.OrderBy(x=>x.Value.At).First().Key);data[key]=(now,value);}
    }
}










