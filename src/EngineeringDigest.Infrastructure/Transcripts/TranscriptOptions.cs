namespace EngineeringDigest.Infrastructure.Transcripts;

public sealed class TranscriptOptions
{
    public string Mode { get; set; } = "Fake";
    public string BaseUrl { get; set; } = "http://localhost:8081";
}
