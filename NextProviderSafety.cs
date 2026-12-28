using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

internal static class NextProviderSafety
{
    // 001: only the exact, intended primary artwork request may carry Jellyfin auth.
    internal static string? PosterId(string baseUrl, string requestUrl)
    {
        try
        {
            var service=ProviderInterop.ValidateRequestUri(baseUrl.TrimEnd('/'));
            if(service.Query.Length!=0) return null;
            var prefix=service.AbsoluteUri.TrimEnd('/')+"/Items/";
            const string suffix="/Images/Primary?maxWidth=300";
            if(!requestUrl.StartsWith(prefix,StringComparison.Ordinal) ||
               !requestUrl.EndsWith(suffix,StringComparison.Ordinal)) return null;
            var id=requestUrl.Substring(prefix.Length,requestUrl.Length-prefix.Length-suffix.Length);
            if(!Regex.IsMatch(id,@"\A[0-9a-fA-F]{32}\z")) return null;
            var uri=ProviderInterop.ValidateRequestUri(requestUrl);
            return uri.AbsoluteUri==prefix+id+suffix&&uri.GetLeftPart(UriPartial.Authority)==service.GetLeftPart(UriPartial.Authority)?id:null;
        }
        catch(ArgumentException){return null;}
    }

    // 002: bound cache reads before and during read, even if local file changes.
    internal static async Task<byte[]?> CachedImageAsync(string file,int limit,DateTime now)
    {
        try
        {
            var info=new FileInfo(file);
            if(!info.Exists || (info.Attributes&FileAttributes.ReparsePoint)!=0 ||
               info.Length<12 || info.Length>limit || now-info.LastWriteTimeUtc>=TimeSpan.FromDays(7) ||
               info.LastWriteTimeUtc>now.AddMinutes(5)) return null;
            using var input=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read,32768,true);
            if(input.Length>limit) return null;
            var bytes=await BoundedReadAsync(input,limit,CancellationToken.None).ConfigureAwait(false);
            return bytes!=null&&ImageSignature(bytes,null)&&NextDataSafety.SafeImageDimensions(bytes)?bytes:null;
        }catch(IOException){return null;}catch(UnauthorizedAccessException){return null;}
    }

    // 003: apply deadline to response headers AND body; all image readers use it.
    internal static async Task<byte[]?> ReadImageAsync(HttpClient client,HttpRequestMessage request,int limit,CancellationToken cancel=default)
    {
        using var deadline=CancellationTokenSource.CreateLinkedTokenSource(cancel);
        deadline.CancelAfter(client.Timeout==Timeout.InfiniteTimeSpan?TimeSpan.FromSeconds(20):client.Timeout);
        using var response=await client.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,deadline.Token).ConfigureAwait(false);
        var mime=response.Content.Headers.ContentType?.MediaType;
        if(!response.IsSuccessStatusCode || response.Content.Headers.ContentLength>limit ||
           mime is not ("image/png" or "image/jpeg")) return null;
        using var input=await response.Content.ReadAsStreamAsync(deadline.Token).ConfigureAwait(false);
        var bytes=await BoundedReadAsync(input,limit,deadline.Token).ConfigureAwait(false);
        return bytes!=null&&ImageSignature(bytes,mime)&&NextDataSafety.SafeImageDimensions(bytes)?bytes:null;
    }

    internal static async Task<byte[]?> BoundedReadAsync(Stream input,int limit,CancellationToken cancel)
    {
        using var output=new MemoryStream();
        var buffer=new byte[16384];
        for(int n;(n=await input.ReadAsync(buffer.AsMemory(),cancel).ConfigureAwait(false))!=0;)
        {
            if(output.Length+n>limit) return null;
            output.Write(buffer,0,n);
        }
        return output.ToArray();
    }

    // 004: check actual image file signature against declared MIME before storing it.
    internal static bool ImageSignature(byte[] bytes,string? mime)
    {
        if(bytes.Length<12) return false;
        bool png=bytes.AsSpan().StartsWith(new byte[]{137,80,78,71,13,10,26,10});
        bool jpeg=bytes[0]==0xff&&bytes[1]==0xd8&&bytes[2]==0xff&&bytes[^2]==0xff&&bytes[^1]==0xd9;
        return mime switch { "image/png"=>png, "image/jpeg"=>jpeg, null=>png||jpeg,_=>false };
    }

    // 005: Arr duplicate-check inventory uses the same validated, bounded provider transport.
    internal static async Task<JsonElement> ArrInventoryAsync(HttpClient client,string url,string token)
    {
        var rows=await ProviderInterop.RequestJsonAsync(client,url,token,false,maxBytes:64*1024*1024).ConfigureAwait(false);
        if(rows.ValueKind!=JsonValueKind.Array||rows.GetArrayLength()>100000)
            throw new InvalidDataException("Invalid or excessive provider inventory.");
        return rows;
    }

    // 006: explicit totals must be well-formed (including a legitimate zero).
    internal static int ReadTotal(JsonElement payload,string field)
    {
        if(payload.ValueKind!=JsonValueKind.Object||!payload.TryGetProperty(field,out var value))
            throw new InvalidDataException("Provider pagination total missing.");
        int result;
        if(value.ValueKind==JsonValueKind.Number&&value.TryGetInt32(out result)&&result>=0)return result;
        if(value.ValueKind==JsonValueKind.String&&int.TryParse(value.GetString(),NumberStyles.None,CultureInfo.InvariantCulture,out result)&&result>=0)return result;
        throw new InvalidDataException("Provider pagination total invalid.");
    }

    // 007: reject totals changing mid-scan or stating zero alongside records.
    internal sealed class PageSnapshot
    {
        int? expected;
        internal bool Complete(int offset,int returned,int limit,int total)
        {
            if(expected.HasValue&&expected.Value!=total)throw new InvalidDataException("Provider inventory changed during scan.");
            expected=total;
            if(total==0&&returned!=0)throw new InvalidDataException("Provider reported zero records but returned data.");
            return ProviderInterop.PageComplete(offset,returned,limit,total);
        }
    }

    // 009: malformed size metrics never create NaN/Infinity or impossible free storage.
    internal static (double FreeGiB,double TotalGiB)? DiskSpace(string freeRaw,string totalRaw)
    {
        var style=NumberStyles.Float;var inv=CultureInfo.InvariantCulture;
        if(!double.TryParse(freeRaw,style,inv,out var free)||!double.TryParse(totalRaw,style,inv,out var total)||
           !double.IsFinite(free)||!double.IsFinite(total)||free<0||total<=0||free>total)return null;
        return (free/1073741824d,total/1073741824d);
    }

    // 010: optional nested collections may legitimately be null/missing/malformed; no crash.
    internal static IEnumerable<JsonElement> OptionalArray(JsonElement value,string? key=null)
    {
        if(key!=null)
        {
            if(value.ValueKind!=JsonValueKind.Object||!value.TryGetProperty(key,out var nested))yield break;
            value=nested;
        }
        if(value.ValueKind==JsonValueKind.Array)
            foreach(var item in value.EnumerateArray())yield return item;
    }
}

// 008: scoped last-known queue data must not be retained across provider configuration changes.
internal sealed class ProviderQueueCache<T>
{
    private object? config;
    private readonly Dictionary<string,T[]> last=new(StringComparer.Ordinal);
    internal bool ResetScope(object current){if(ReferenceEquals(config,current))return false;config=current;last.Clear();return true;}
    internal void Store(string provider,IEnumerable<T> rows)=>last[provider]=rows.ToArray();
    internal T[] Last(string provider)=>last.TryGetValue(provider,out var rows)?rows.ToArray():Array.Empty<T>();
}


