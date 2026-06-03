using System.Net.Http.Json;
using System.Text.Json;
using EngineeringDigest.Application.Abstractions;
using Microsoft.Extensions.Options;

namespace EngineeringDigest.Infrastructure.Transcripts;

public sealed class TranscriptUnavailableException(string message) : Exception(message);

public sealed class TranscriptClient(HttpClient httpClient, IOptions<TranscriptOptions> options) : ITranscriptClient
{
    private readonly TranscriptOptions _options = options.Value;

    public async Task<string> GetTranscriptAsync(string youtubeVideoId, CancellationToken cancellationToken)
    {
        if (string.Equals(_options.Mode, "Fake", StringComparison.OrdinalIgnoreCase))
        {
            return $"Fake local transcript for {youtubeVideoId}. This transcript is intended for safe local development of the Engineering Digest workflow.";
        }

        var response = await httpClient.PostAsJsonAsync("/transcripts", new TranscriptRequest(youtubeVideoId), cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var detail = await ReadErrorDetailAsync(response, cancellationToken);
            var message = $"Transcript service returned {(int)response.StatusCode} {response.ReasonPhrase}: {detail}";
            if ((int)response.StatusCode is >= 400 and < 500)
            {
                throw new TranscriptUnavailableException(message);
            }

            throw new HttpRequestException(message, null, response.StatusCode);
        }

        var payload = await response.Content.ReadFromJsonAsync<TranscriptResponse>(cancellationToken);
        return payload?.Text ?? string.Empty;
    }

    private static async Task<string> ReadErrorDetailAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(content))
        {
            return "No response body.";
        }

        try
        {
            using var document = JsonDocument.Parse(content);
            if (document.RootElement.TryGetProperty("detail", out var detail))
            {
                return detail.ValueKind == JsonValueKind.String ? detail.GetString() ?? content : detail.ToString();
            }
        }
        catch (JsonException)
        {
            // Fall through to the raw response body.
        }

        return content.Length > 500 ? content[..500] : content;
    }

    private sealed record TranscriptRequest(string YouTubeVideoId);
    private sealed record TranscriptResponse(string YouTubeVideoId, string Text);
}
