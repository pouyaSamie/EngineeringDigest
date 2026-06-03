namespace EngineeringDigest.Application.Abstractions;

public interface IYouTubeChannelSourceNormalizer
{
    Task<NormalizedYouTubeChannelSource> NormalizeAsync(string source, CancellationToken cancellationToken = default);
}

public sealed record NormalizedYouTubeChannelSource(
    string Name,
    string YouTubeChannelId,
    string RssFeedUrl);
