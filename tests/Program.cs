using System.Text.Json;

const string installed = "0.3.5";
const string hash = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";
const string repository = PublicReleasePolicy.Repository;

static void Check(bool condition, string name)
{
    if (!condition) throw new Exception("FAIL: " + name);
    Console.WriteLine("PASS: " + name);
}

object Asset(string version, string? digest = "sha256:" + hash, long size = 12345,
    string? url = null, string state = "uploaded", string? name = null) => new
{
    name = name ?? "MediaArchivist-Setup-v" + version + ".exe",
    digest, size, state,
    browser_download_url = url ?? repository + "/releases/download/v" + version + "/MediaArchivist-Setup-v" + version + ".exe"
};

object Release(string version, bool draft = false, params object[] assets) => new
{
    tag_name = "v" + version,
    draft,
    prerelease = true,
    assets = assets.Length == 0 ? new[] { Asset(version) } : assets
};

PublicReleaseResult Select(params object[] releases)
{
    using var document = JsonDocument.Parse(JsonSerializer.Serialize(releases));
    return PublicReleasePolicy.Select(document.RootElement, installed);
}

var result = Select(Release("0.3.10"), Release("0.3.6"), Release("1.0.0", true), Release("0.3.5"));
Check(result.Release?.Version == "0.3.10" && result.Release.Digest == hash, "Numeric release ordering; published beta included, newer draft ignored");
Check(result.Release?.DownloadUri.AbsoluteUri == repository + "/releases/download/v0.3.10/MediaArchivist-Setup-v0.3.10.exe", "Canonical public installer URL");
Check(Select(Release("0.3.5"), Release("0.3.4"), Release("0.3.5.0")).Release == null, "No downgrade or redundant revision-zero update");
Check(Select(Release("0.3.2"), Release("0.3.4", true)).Release == null, "Older and draft-only updates ignored");
Check(Select(Release("0.3.6-preview"), Release("999999999999.0.0")).Release == null, "Malformed tags ignored");
Check(Select(Release("0.3.6", false, Asset("0.3.6", digest: null))).Release == null, "Missing installer digest");
Check(Select(Release("0.3.6", false, Asset("0.3.6", digest: "sha256:xyz"))).Release == null, "Malformed installer digest");
Check(Select(Release("0.3.6", false, Asset("0.3.6", size: 0))).Release == null, "Empty installer rejected");
Check(Select(Release("0.3.6", false, Asset("0.3.6", size: PublicReleasePolicy.MaximumInstallerBytes + 1))).Release == null, "Oversized installer rejected");
Check(Select(Release("0.3.6", false, Asset("0.3.6", url: "https://example.invalid/test.exe"))).Release == null, "Unexpected download URL rejected");
Check(Select(Release("0.3.6", false, Asset("0.3.6", state: "new"))).Release == null, "Incomplete upload rejected");
Check(Select(Release("0.3.6", false, Asset("0.3.6", name: "Other.exe"))).Release == null, "Wrong asset name rejected");
Check(Select(Release("0.3.6", false, Asset("0.3.6"), Asset("0.3.6"))).Release == null, "Ambiguous installer metadata rejected");
Check(Select(Release("0.3.7", false, Asset("0.3.7", digest: null)), Release("0.3.6")).Release == null, "Unverifiable newest release does not silently offer an older one");
Check(Select().Release == null, "Empty release list");
using (var invalid = JsonDocument.Parse("{}"))
{
    bool rejected = false;
    try { PublicReleasePolicy.Select(invalid.RootElement, installed); }
    catch (FormatException) { rejected = true; }
    Check(rejected, "Malformed response rejected");
}
using (var request = PublicReleasePolicy.Request(new Uri(PublicReleasePolicy.ReleaseApi), "application/vnd.github+json", installed))
{
    Check(request.Method == HttpMethod.Get && request.Headers.Authorization == null && request.Headers.UserAgent.Count > 0, "Public metadata check has no authorization header");
}
using (var request = PublicReleasePolicy.Request(result.Release!.DownloadUri, "application/octet-stream", installed))
    Check(request.Headers.Authorization == null, "Public download has no authorization header");

Check(PublicReleasePolicy.TrustedDownloadRedirect(new Uri("https://release-assets.githubusercontent.com/fixture")), "GitHub HTTPS CDN allowed");
Check(!PublicReleasePolicy.TrustedDownloadRedirect(new Uri("http://release-assets.githubusercontent.com/fixture")), "HTTP redirect rejected");
Check(!PublicReleasePolicy.TrustedDownloadRedirect(new Uri("https://release-assets.githubusercontent.com.example.invalid/fixture")), "Unexpected CDN host rejected");
Check(!PublicReleasePolicy.TrustedDownloadRedirect(new Uri("https://release-assets.githubusercontent.com:444/fixture")), "Nonstandard port rejected");
Check(!PublicReleasePolicy.TrustedDownloadRedirect(new Uri("/relative", UriKind.Relative)), "Relative redirect rejected");
var legacy = JsonSerializer.Deserialize<PublicUpdatePreferences>("""{"Token":"fixture-encrypted-value","AutoCheck":true}""")!;
Check(!legacy.AutomaticChecksEnabled, "Legacy preferences do not silently enable public checks");
Check(!new PublicUpdatePreferences().AutomaticChecksEnabled, "Fresh install does not automatically check");
var enabled = PublicUpdatePreferences.ForPublicChecks(true);
Check(enabled.AutomaticChecksEnabled && enabled.Token == "", "Explicit public opt-in removes legacy token value");
Check(JsonSerializer.Deserialize<PublicUpdatePreferences>(JsonSerializer.Serialize(enabled))!.AutomaticChecksEnabled,
    "Public opt-in survives preference round trip");
Check(!PublicUpdatePreferences.ForPublicChecks(false).AutomaticChecksEnabled, "Public opt-out");
Console.WriteLine("All public updater policy checks passed (synthetic data; no network requests).");
