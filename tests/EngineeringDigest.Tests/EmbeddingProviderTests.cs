using System.Net;
using System.Text;
using System.Text.Json;
using EngineeringDigest.Application.Knowledge;
using EngineeringDigest.Infrastructure.Knowledge;
using Microsoft.Extensions.Options;
using Xunit;

namespace EngineeringDigest.Tests;

public sealed class EmbeddingProviderTests
{
    [Fact]
    public async Task Cloudflare_workers_ai_mode_uses_cloudflare_token_and_omits_dimensions_when_zero()
    {
        using var handler = new RecordingHandler();
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.cloudflare.com/client/v4/accounts/account-id/ai/v1/")
        };
        var provider = new OpenAiCompatibleEmbeddingProvider(
            httpClient,
            Options.Create(new EmbeddingOptions
            {
                Mode = "CloudflareWorkersAi",
                Model = "@cf/google/embeddinggemma-300m",
                Dimensions = 0,
                CloudflareApiToken = "test-token"
            }));

        var embedding = await provider.GenerateEmbeddingAsync(new EmbeddingRequest("سلام ASP.NET Core", "Test"), CancellationToken.None);

        Assert.Equal([0.1f, 0.2f, 0.3f], embedding);
        Assert.Equal(HttpMethod.Post, handler.Request!.Method);
        Assert.Equal("https://api.cloudflare.com/client/v4/accounts/account-id/ai/v1/embeddings", handler.Request.RequestUri!.ToString());
        Assert.Equal("Bearer", handler.Request.Headers.Authorization!.Scheme);
        Assert.Equal("test-token", handler.Request.Headers.Authorization.Parameter);

        using var payload = JsonDocument.Parse(handler.Body!);
        Assert.Equal("@cf/google/embeddinggemma-300m", payload.RootElement.GetProperty("model").GetString());
        Assert.Equal("سلام ASP.NET Core", payload.RootElement.GetProperty("input").GetString());
        Assert.False(payload.RootElement.TryGetProperty("dimensions", out _));
    }

    [Fact]
    public async Task Cloudflare_workers_ai_mode_requires_cloudflare_token()
    {
        using var httpClient = new HttpClient(new RecordingHandler())
        {
            BaseAddress = new Uri("https://api.cloudflare.com/client/v4/accounts/account-id/ai/v1/")
        };
        var provider = new OpenAiCompatibleEmbeddingProvider(
            httpClient,
            Options.Create(new EmbeddingOptions
            {
                Mode = "CloudflareWorkersAi",
                Model = "@cf/google/embeddinggemma-300m"
            }));

        var error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => provider.GenerateEmbeddingAsync(new EmbeddingRequest("test", "Test"), CancellationToken.None));

        Assert.Contains("CloudflareApiToken", error.Message, StringComparison.Ordinal);
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }
        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            Body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """
                    {"data":[{"embedding":[0.1,0.2,0.3]}]}
                    """,
                    Encoding.UTF8,
                    "application/json")
            };
        }
    }
}
