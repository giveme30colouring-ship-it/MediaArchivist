using System;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;

internal sealed record PublicUpdatePreferences(string Token = "", bool AutoCheck = false, bool PublicChecksConfigured = false)
{
    // Old settings could say AutoCheck=true even without a token. Never opt in
    // to public checks on behalf of an existing user.
    public bool AutomaticChecksEnabled => PublicChecksConfigured && AutoCheck;
    public static PublicUpdatePreferences ForPublicChecks(bool enabled) => new("", enabled, true);
}

internal sealed record PublicRelease(string Version, string Name, long Size, string Digest, Uri DownloadUri);
internal sealed record PublicReleaseResult(string Message, PublicRelease? Release = null);

internal static class PublicReleasePolicy
{
    public const string Repository = "https://github.com/giveme30colouring-ship-it/MediaArchivist";
    public const string ReleaseApi = "https://api.github.com/repos/giveme30colouring-ship-it/MediaArchivist/releases?per_page=30";
    public const long MaximumInstallerBytes = 200L * 1024 * 1024;

    public static HttpRequestMessage Request(Uri uri, string accept, string installedVersion)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, uri);
        request.Headers.UserAgent.ParseAdd("MediaArchivist/" + installedVersion);
        request.Headers.Accept.ParseAdd(accept);
        // Public repository: never attach the old private repository token.
        return request;
    }

    private static bool Property(JsonElement value, string name, out JsonElement property)
    {
        property = default;
        return value.ValueKind == JsonValueKind.Object && value.TryGetProperty(name, out property);
    }

    private static string StringValue(JsonElement value, string name) =>
        Property(value, name, out var p) && p.ValueKind == JsonValueKind.String ? p.GetString() ?? "" : "";

    private static bool TryVersion(string value, out Version version)
    {
        version = new Version(0, 0, 0, 0);
        if (!Regex.IsMatch(value, @"\A(?:0|[1-9][0-9]*)(?:\.(?:0|[1-9][0-9]*)){2,3}\z") ||
            !Version.TryParse(value, out var parsed)) return false;
        version = new Version(parsed.Major, parsed.Minor, parsed.Build, Math.Max(0, parsed.Revision));
        return true;
    }

    public static PublicReleaseResult Select(JsonElement root, string installedVersion)
    {
        if (root.ValueKind != JsonValueKind.Array || !TryVersion(installedVersion, out var current))
            throw new FormatException("Unexpected release metadata.");

        JsonElement newest = default;
        Version? newestVersion = null;
        string tag = "", versionText = "";
        foreach (var release in root.EnumerateArray())
        {
            // Public beta includes published numeric prereleases, never drafts.
            if (!Property(release, "draft", out var draft) || draft.ValueKind != JsonValueKind.False) continue;
            var candidateTag = StringValue(release, "tag_name");
            var candidateText = candidateTag.StartsWith("v", StringComparison.Ordinal) ? candidateTag.Substring(1) : candidateTag;
            if (!TryVersion(candidateText, out var candidate) || (newestVersion != null && candidate <= newestVersion)) continue;
            newest = release;
            newestVersion = candidate;
            tag = candidateTag;
            versionText = candidateText;
        }

        if (newestVersion == null) return new("No published versioned releases found.");
        if (newestVersion <= current) return new("You're on the latest published release.");

        var name = "MediaArchivist-Setup-v" + versionText + ".exe";
        var unavailable = new PublicReleaseResult("Version " + versionText + " is available, but no verifiable installer was found. Use the GitHub release page.");
        if (!Property(newest, "assets", out var assets) || assets.ValueKind != JsonValueKind.Array) return unavailable;
        var matching = assets.EnumerateArray().Where(a => StringValue(a, "name") == name).ToArray();
        if (matching.Length != 1) return unavailable;
        var asset = matching[0];
        var digest = StringValue(asset, "digest");
        var downloadUrl = Repository + "/releases/download/" + tag + "/" + name;
        if (StringValue(asset, "state") != "uploaded" ||
            !Property(asset, "size", out var sizeElement) || sizeElement.ValueKind != JsonValueKind.Number ||
            !sizeElement.TryGetInt64(out var size) || size <= 0 || size > MaximumInstallerBytes ||
            !Regex.IsMatch(digest, @"\Asha256:[0-9a-fA-F]{64}\z") ||
            !string.Equals(StringValue(asset, "browser_download_url"), downloadUrl, StringComparison.Ordinal))
            return unavailable;

        return new("Version " + versionText + " is available. Review and install when ready.",
            new PublicRelease(versionText, name, size, digest.Substring(7), new Uri(downloadUrl)));
    }

    public static bool TrustedDownloadRedirect(Uri uri) =>
        uri.IsAbsoluteUri && uri.Scheme == Uri.UriSchemeHttps && uri.IsDefaultPort && uri.UserInfo == "" &&
        (uri.Host == "release-assets.githubusercontent.com" || uri.Host == "objects.githubusercontent.com");
}
