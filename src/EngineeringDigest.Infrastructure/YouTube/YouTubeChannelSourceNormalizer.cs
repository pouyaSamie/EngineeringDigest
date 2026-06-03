using System.Net;
using System.Text.RegularExpressions;
using EngineeringDigest.Application.Abstractions;

namespace EngineeringDigest.Infrastructure.YouTube;

public sealed partial class YouTubeChannelSourceNormalizer(HttpClient httpClient) : IYouTubeChannelSourceNormalizer
{
    public async Task<NormalizedYouTubeChannelSource> NormalizeAsync(string source, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(source))
        {
            throw new ArgumentException("YouTube source is required.", nameof(source));
        }

        var trimmed = source.Trim();
        if (TryNormalizeFeedUrl(trimmed, out var feedResult))
        {
            return feedResult;
        }

        if (TryNormalizeRawChannelId(trimmed, out var rawResult))
        {
            return rawResult;
        }

        if (TryNormalizeChannelUrl(trimmed, out var channelResult))
        {
            return channelResult;
        }

        if (Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
            && IsYouTubeHost(uri.Host))
        {
            return await ResolveChannelPageAsync(uri, cancellationToken);
        }

        if (trimmed.StartsWith('@'))
        {
            return await ResolveChannelPageAsync(new Uri($"https://www.youtube.com/{trimmed}"), cancellationToken);
        }

        throw new InvalidOperationException("Enter a YouTube channel URL, handle URL, feed URL, or channel ID.");
    }

    private static bool TryNormalizeRawChannelId(string source, out NormalizedYouTubeChannelSource result)
    {
        var value = source.Trim().TrimEnd('/');
        if (ChannelIdRegex().IsMatch(value))
        {
            result = FromChannelId(value, value);
            return true;
        }

        result = null!;
        return false;
    }

    private static bool TryNormalizeFeedUrl(string source, out NormalizedYouTubeChannelSource result)
    {
        if (!Uri.TryCreate(source, UriKind.Absolute, out var uri)
            || !IsYouTubeHost(uri.Host)
            || !uri.AbsolutePath.Equals("/feeds/videos.xml", StringComparison.OrdinalIgnoreCase))
        {
            result = null!;
            return false;
        }

        var query = ParseQuery(uri.Query);
        if (query.TryGetValue("channel_id", out var channelId) && ChannelIdRegex().IsMatch(channelId))
        {
            result = FromChannelId(channelId, channelId);
            return true;
        }

        if (query.TryGetValue("user", out var userName) && !string.IsNullOrWhiteSpace(userName))
        {
            result = new NormalizedYouTubeChannelSource(userName, userName, $"https://www.youtube.com/feeds/videos.xml?user={Uri.EscapeDataString(userName)}");
            return true;
        }

        result = null!;
        return false;
    }

    private static bool TryNormalizeChannelUrl(string source, out NormalizedYouTubeChannelSource result)
    {
        if (!Uri.TryCreate(source, UriKind.Absolute, out var uri) || !IsYouTubeHost(uri.Host))
        {
            result = null!;
            return false;
        }

        var segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length >= 2 && segments[0].Equals("channel", StringComparison.OrdinalIgnoreCase) && ChannelIdRegex().IsMatch(segments[1]))
        {
            result = FromChannelId(segments[1], segments[1]);
            return true;
        }

        result = null!;
        return false;
    }

    private async Task<NormalizedYouTubeChannelSource> ResolveChannelPageAsync(Uri uri, CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync(uri, cancellationToken);
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync(cancellationToken);
        var channelId = ExtractChannelId(html);
        if (channelId is null)
        {
            throw new InvalidOperationException("Could not resolve a YouTube channel ID from this source.");
        }

        var title = ExtractTitle(html) ?? channelId;
        return FromChannelId(channelId, WebUtility.HtmlDecode(title));
    }

    private static string? ExtractChannelId(string html)
    {
        foreach (var regex in ChannelPageIdRegexes())
        {
            var match = regex.Match(html);
            if (match.Success && ChannelIdRegex().IsMatch(match.Groups[1].Value))
            {
                return match.Groups[1].Value;
            }
        }

        return null;
    }

    private static string? ExtractTitle(string html)
    {
        var match = TitleRegex().Match(html);
        return match.Success ? match.Groups[1].Value.Trim() : null;
    }

    private static NormalizedYouTubeChannelSource FromChannelId(string channelId, string name) =>
        new(name, channelId, $"https://www.youtube.com/feeds/videos.xml?channel_id={Uri.EscapeDataString(channelId)}");

    private static bool IsYouTubeHost(string host) =>
        host.Equals("youtube.com", StringComparison.OrdinalIgnoreCase)
        || host.Equals("www.youtube.com", StringComparison.OrdinalIgnoreCase)
        || host.Equals("m.youtube.com", StringComparison.OrdinalIgnoreCase);

    private static Dictionary<string, string> ParseQuery(string query) =>
        query.TrimStart('?')
            .Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(part => part.Split('=', 2))
            .Where(parts => parts.Length == 2)
            .ToDictionary(parts => WebUtility.UrlDecode(parts[0]), parts => WebUtility.UrlDecode(parts[1]), StringComparer.OrdinalIgnoreCase);

    private static Regex[] ChannelPageIdRegexes() =>
    [
        ChannelIdMetaRegex(),
        ChannelIdJsonRegex(),
        BrowseIdJsonRegex()
    ];

    [GeneratedRegex("^UC[0-9A-Za-z_-]{20,}$", RegexOptions.CultureInvariant)]
    private static partial Regex ChannelIdRegex();

    [GeneratedRegex("<meta[^>]+itemprop=[\"']channelId[\"'][^>]+content=[\"']([^\"']+)[\"']", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ChannelIdMetaRegex();

    [GeneratedRegex("\"channelId\"\\s*:\\s*\"([^\"]+)\"", RegexOptions.CultureInvariant)]
    private static partial Regex ChannelIdJsonRegex();

    [GeneratedRegex("\"browseId\"\\s*:\\s*\"(UC[^\"]+)\"", RegexOptions.CultureInvariant)]
    private static partial Regex BrowseIdJsonRegex();

    [GeneratedRegex("<title>(.*?)</title>", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex TitleRegex();
}
