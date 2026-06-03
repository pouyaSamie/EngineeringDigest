using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using EngineeringDigest.Application.Knowledge;
using Microsoft.Extensions.Options;

namespace EngineeringDigest.Infrastructure.Knowledge;

public sealed class OpenAiCompatibleEmbeddingProvider(HttpClient httpClient, IOptions<EmbeddingOptions> options) : IEmbeddingProvider
{
    private readonly EmbeddingOptions _options = options.Value;

    public async Task<float[]> GenerateEmbeddingAsync(EmbeddingRequest request, CancellationToken cancellationToken)
    {
        if (string.Equals(_options.Mode, "Fake", StringComparison.OrdinalIgnoreCase))
        {
            return GenerateFakeEmbedding(request.Text, Math.Clamp(_options.Dimensions, 1, 1536));
        }

        if (string.IsNullOrWhiteSpace(_options.Model))
        {
            throw new InvalidOperationException("Embedding:Model must be configured. Embedding models are never hardcoded.");
        }

        var isCloudflareWorkersAi = string.Equals(_options.Mode, "CloudflareWorkersAi", StringComparison.OrdinalIgnoreCase);
        var apiKey = isCloudflareWorkersAi
            ? _options.CloudflareApiToken
            : _options.ApiKey;
        if (isCloudflareWorkersAi && string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException("Embedding:CloudflareApiToken must be configured when Embedding:Mode is CloudflareWorkersAi.");
        }

        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        }

        var payload = new Dictionary<string, object?>
        {
            ["model"] = _options.Model,
            ["input"] = request.Text
        };
        if (!isCloudflareWorkersAi && _options.Dimensions > 0)
        {
            payload["dimensions"] = _options.Dimensions;
        }

        var response = await httpClient.PostAsJsonAsync("embeddings", payload, cancellationToken);
        response.EnsureSuccessStatusCode();

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        return doc.RootElement.GetProperty("data")[0].GetProperty("embedding")
            .EnumerateArray()
            .Select(x => x.GetSingle())
            .ToArray();
    }

    private static float[] GenerateFakeEmbedding(string text, int dimensions)
    {
        var values = new float[dimensions];
        var hash = text.Aggregate(17, (current, c) => unchecked(current * 31 + c));
        for (var i = 0; i < values.Length; i++)
        {
            values[i] = ((hash + i * 97) % 1000) / 1000f;
        }

        return values;
    }
}
