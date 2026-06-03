namespace EngineeringDigest.Infrastructure.Telegram;

public sealed class TelegramOptions
{
    public string Mode { get; set; } = "Fake";
    public string BotToken { get; set; } = string.Empty;
    public string ChatId { get; set; } = string.Empty;
}
