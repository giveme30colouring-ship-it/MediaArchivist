using System;

internal static class TmdbAttributionPolicy
{
    internal const string Homepage = "https://www.themoviedb.org";
    // Existing TMDB-hosted attribution URL. This candidate does not copy or vend the asset.
    internal const string ExistingOnlineLogo = "https://www.themoviedb.org/assets/2/v4/logos/v2/blue_short-8e7b30f73a4020692ccca9c88bafe5dcb6f8a62a4c6bc55cd9ba82bb2cd95f6c.svg";
    internal const string RequiredNotice = "This product uses the TMDB API but is not endorsed or certified by TMDB.";

    // Only the authenticated browser receives an external URL, and only after the owner
    // has configured TMDB. The offline, unauthenticated and synthetic fixture branches
    // are image-source self-only. The UI separately requires an intentional About action.
    internal static string OnlineLogoUrl(bool fixture, bool providerConfigured)
        => fixture || !providerConfigured ? "" : ExistingOnlineLogo;

    internal static string ImagePolicy(string csp, string onlineLogoUrl)
        => onlineLogoUrl == ExistingOnlineLogo
           ? csp.Replace("img-src 'self';", "img-src 'self' " + ExistingOnlineLogo + ";", StringComparison.Ordinal)
           : csp;
}

