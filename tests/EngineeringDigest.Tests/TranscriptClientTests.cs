using System.Net;
using EngineeringDigest.Infrastructure.Transcripts;
using Microsoft.Extensions.Options;
using Xunit;

namespace EngineeringDigest.Tests;

public sealed class TranscriptClientTests
{
    [Fact]
    public async Task Real_mode_preserves_fastapi_error_detail_for_unavailable_transcripts()
    {
        using var httpClient = new HttpClient(new StubHandler(new HttpResponseMessage(HttpStatusCode.NotFound)
        {
            Content = new StringContent("""{"detail":"Transcript not available"}""")
        }))
        {
            BaseAddress = new Uri("http://localhost:8081")
        };
        var client = new TranscriptClient(httpClient, Options.Create(new TranscriptOptions
        {
            Mode = "Real",
            BaseUrl = "http://localhost:8081"
        }));

        var exception = await Assert.ThrowsAsync<TranscriptUnavailableException>(
            () => client.GetTranscriptAsync("2xiHO1tv4Cc", CancellationToken.None));

        Assert.Contains("404", exception.Message);
        Assert.Contains("Transcript not available", exception.Message);
    }

    private sealed class StubHandler(HttpResponseMessage response) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(response);
    }
}
