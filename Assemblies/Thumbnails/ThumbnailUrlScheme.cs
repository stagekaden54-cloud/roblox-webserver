namespace Thumbnails;

/// <summary>
/// Local HTTP hosting cannot load https://cdn.freblx.com because nothing listens on 443.
/// Keep CDN thumbnail URLs on the same scheme as the page request.
/// </summary>
public static class ThumbnailUrlScheme
{
    public static string Align(string? url, string? requestScheme)
    {
        if (string.IsNullOrWhiteSpace(url))
            return url ?? string.Empty;

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            return url;

        if (!uri.Host.Equals("cdn.freblx.com", StringComparison.OrdinalIgnoreCase))
            return url;

        var scheme = string.IsNullOrWhiteSpace(requestScheme) ? uri.Scheme : requestScheme;
        if (uri.Scheme.Equals(scheme, StringComparison.OrdinalIgnoreCase))
            return url;

        var builder = new UriBuilder(uri)
        {
            Scheme = scheme,
            Port = -1
        };
        return builder.Uri.ToString();
    }
}
