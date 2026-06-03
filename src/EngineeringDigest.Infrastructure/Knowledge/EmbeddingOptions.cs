namespace EngineeringDigest.Infrastructure.Knowledge;

public sealed class EmbeddingOptions
{
    public string Mode { get; set; } = "Fake";
    public string BaseUrl { get; set; } = "https://api.openai.com/v1";
    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int Dimensions { get; set; } = 1536;
    public string CloudflareAccountId { get; set; } = string.Empty;
    public string CloudflareApiToken { get; set; } = string.Empty;
}
