using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

internal static class ProviderInterop
{
    internal const int MaxJsonBytes = 32 * 1024 * 1024;
    internal static Uri ValidateRequestUri(string value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) ||
            uri.Scheme is not ("http" or "https") || string.IsNullOrEmpty(uri.Host) ||
            uri.UserInfo.Length != 0 || uri.Fragment.Length != 0)
            throw new ArgumentException("Invalid provider request URL.");
        return uri;
    }

    internal static string ValidateToken(string value, bool jellyfin)
    {
        var key = value.Trim();
        if (key.Length is < 1 or > 4096 || key.Any(c => c < 33 || c > 126 || (jellyfin && (c == '"' || c == '\\'))))
            throw new ArgumentException("Invalid provider API token.");
        return key;
    }

    internal static HttpRequestMessage CreateRequest(string url, string token, bool jellyfin, HttpMethod method)
    {
        var uri = ValidateRequestUri(url);
        var key = ValidateToken(token, jellyfin);
        var request = new HttpRequestMessage(method, uri);
        if (jellyfin)
            request.Headers.TryAddWithoutValidation("Authorization",
                "MediaBrowser Client=\"MediaArchivist\", Device=\"Windows\", DeviceId=\"NewShitDesktop\", Version=\"0.3.6\", Token=\"" + key + "\"");
        else request.Headers.Add("X-Api-Key", key);
        return request;
    }

    internal static async Task<JsonElement> RequestJsonAsync(HttpClient client, string url, string token,
        bool jellyfin = false, HttpMethod? method = null, int maxBytes = MaxJsonBytes, CancellationToken cancellation = default)
    {
        using var req = CreateRequest(url, token, jellyfin, method ?? HttpMethod.Get);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        deadline.CancelAfter(client.Timeout == Timeout.InfiniteTimeSpan ? TimeSpan.FromSeconds(20) : client.Timeout);
        var ct = deadline.Token;
        using var response = await client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
        if (response.StatusCode == HttpStatusCode.NoContent || response.Content.Headers.ContentLength == 0)
        {
            if (req.Method == HttpMethod.Get) throw new InvalidDataException("Provider returned no data for a read request.");
            return JsonSerializer.SerializeToElement(new {});
        }
        if (response.Content.Headers.ContentLength > maxBytes)
            throw new InvalidDataException("Provider response exceeded the safe size limit.");
        using var input = await response.Content.ReadAsStreamAsync(ct);
        using var output = new MemoryStream();
        var buffer = new byte[32768];
        for (int n; (n = await input.ReadAsync(buffer.AsMemory(), ct)) > 0;)
        {
            if (output.Length + n > maxBytes) throw new InvalidDataException("Provider response exceeded the safe size limit.");
            output.Write(buffer, 0, n);
        }
        if (output.Length == 0)
        {
            if (req.Method == HttpMethod.Get) throw new InvalidDataException("Provider returned no data for a read request.");
            return JsonSerializer.SerializeToElement(new {});
        }
        output.Position = 0;
        using var doc = await JsonDocument.ParseAsync(output, cancellationToken: ct);
        if (req.Method == HttpMethod.Get) ValidateReadShape(req.RequestUri!, jellyfin, doc.RootElement);
        return doc.RootElement.Clone();
    }

    internal static void ValidateReadShape(Uri uri, bool jellyfin, JsonElement payload)
    {
        if (payload.ValueKind is not (JsonValueKind.Object or JsonValueKind.Array))
            throw new InvalidDataException("Provider response was not an object or array.");
        var path = uri.AbsolutePath.TrimEnd('/');
        var comparison = StringComparison.OrdinalIgnoreCase;
        string? property = null;
        bool list = false;
        if (jellyfin)
        {
            if (path.EndsWith("/Users", comparison) || path.EndsWith("/Sessions", comparison)) list = true;
            else if (path.EndsWith("/Items", comparison) || path.EndsWith("/Episodes", comparison) ||
                path.EndsWith("/Items/Resume", comparison) || path.EndsWith("/Similar", comparison)) property = "Items";
        }
        else
        {
            if (path.EndsWith("/api/v3/queue", comparison)) property = "records";
            else if (new[] { "/api/v3/calendar", "/api/v3/diskspace", "/api/v3/movie", "/api/v3/series",
                       "/api/v3/movie/lookup", "/api/v3/series/lookup", "/api/v3/qualityprofile", "/api/v3/rootfolder" }
                       .Any(suffix => path.EndsWith(suffix, comparison))) list = true;
        }
        if (property != null)
        {
            if (payload.ValueKind != JsonValueKind.Object || !payload.TryGetProperty(property, out var rows))
                throw new InvalidDataException("Provider response is missing expected records.");
            ValidateObjects(rows);
        }
        else if (list) ValidateObjects(payload);
    }

    private static void ValidateObjects(JsonElement rows)
    {
        if (rows.ValueKind != JsonValueKind.Array || rows.EnumerateArray().Any(row => row.ValueKind != JsonValueKind.Object))
            throw new InvalidDataException("Provider returned invalid record collection.");
    }

    internal static bool PageComplete(int start, int returned, int limit, int total)
    {
        if (start < 0 || returned < 0 || limit <= 0 || returned > limit || total < 0)
            throw new InvalidDataException("Invalid provider page.");
        int consumed = checked(start + returned);
        if (total > 0)
        {
            if (consumed > total || (returned == 0 && consumed < total))
                throw new InvalidDataException("Provider inventory changed or ended early; retry safely.");
            return consumed == total;
        }
        return returned < limit;
    }

    internal static void AcceptUniqueId(System.Collections.Generic.HashSet<string> seen, string id)
    {
        if (string.IsNullOrWhiteSpace(id) || !seen.Add(id))
            throw new InvalidDataException("Provider returned missing or repeated inventory IDs; retry safely.");
    }

    internal static void EnsurePageLimit(int page, int limit = 5000)
    {
        if (page < 1 || page > limit)
            throw new InvalidDataException("Provider inventory exceeded the safe page limit.");
    }

    internal static (double Progress, double Left, bool Valid) QueueProgress(string sizeValue, string leftValue)
    {
        var style = System.Globalization.NumberStyles.Float;
        var culture = System.Globalization.CultureInfo.InvariantCulture;
        if (!double.TryParse(sizeValue, style, culture, out var size) ||
            !double.TryParse(leftValue, style, culture, out var left) ||
            !double.IsFinite(size) || !double.IsFinite(left) || size <= 0 || left < 0 || left > size)
            return (-1, 0, false);
        return (Math.Clamp((1 - left / size) * 100, 0, 100), left, true);
    }

    internal static string SafeIdentifier(string id)
    {
        if (string.IsNullOrEmpty(id) || id.Length > 128 || !id.All(c =>
            c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '-' or '_'))
            throw new ArgumentException("Invalid provider item/profile identifier.");
        return id;
    }
}
internal sealed class ProviderCalendarCache<T>
{
    object? scope;
    readonly System.Collections.Generic.Dictionary<string, (T[] Calendar, T[] Missing)> entries = new();
    internal bool SetScope(object value)
    {
        if (ReferenceEquals(scope, value)) return false;
        scope = value; entries.Clear(); return true;
    }
    internal void Store(string service, System.Collections.Generic.IEnumerable<T> calendar, System.Collections.Generic.IEnumerable<T> missing)
        => entries[service] = (calendar.ToArray(), missing.ToArray());
    internal (T[] Calendar, T[] Missing) Last(string service)
        => entries.TryGetValue(service, out var rows) ?
            (rows.Calendar.ToArray(), rows.Missing.ToArray()) : (System.Array.Empty<T>(), System.Array.Empty<T>());
}
