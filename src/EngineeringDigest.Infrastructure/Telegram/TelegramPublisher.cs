using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using EngineeringDigest.Application.Abstractions;
using Microsoft.Extensions.Options;

namespace EngineeringDigest.Infrastructure.Telegram;

public sealed class TelegramPublisher(HttpClient httpClient, IOptions<TelegramOptions> options) : ITelegramPublisher
{
    private const int TelegramMessageLimit = 4096;
    private readonly TelegramOptions _options = options.Value;

    public string CreatePreview(string title, string markdownContent) =>
        string.Join("\n\n---\n\n", SplitForTelegram(title, markdownContent));

    public IReadOnlyList<string> SplitForTelegram(string title, string markdownContent)
    {
        var escapedTitle = EscapePlain(title);
        var convertedContent = ConvertMarkdownToV2(markdownContent);
        var full = $"*{escapedTitle}*\n\n{convertedContent}";
        if (full.Length <= TelegramMessageLimit)
        {
            return [full];
        }

        var chunks = new List<string>();
        var remaining = convertedContent;
        var header = $"*{escapedTitle}*";
        while (remaining.Length > 0)
        {
            var prefix = chunks.Count == 0 ? header + "\n\n" : string.Empty;
            var take = Math.Min(TelegramMessageLimit - prefix.Length, remaining.Length);
            var splitAt = remaining.LastIndexOf("\n\n", take - 1, take, StringComparison.Ordinal);
            if (splitAt < 512)
            {
                splitAt = take;
            }

            chunks.Add(prefix + remaining[..splitAt].Trim());
            remaining = remaining[splitAt..].TrimStart();
        }

        return chunks;
    }

    public async Task<string> PublishAsync(string title, string markdownContent, CancellationToken cancellationToken)
    {
        if (string.Equals(_options.Mode, "Fake", StringComparison.OrdinalIgnoreCase))
        {
            return string.Join(',', SplitForTelegram(title, markdownContent).Select((_, index) => $"FAKE-{index + 1}"));
        }

        if (string.IsNullOrWhiteSpace(_options.BotToken) || string.IsNullOrWhiteSpace(_options.ChatId))
        {
            throw new InvalidOperationException("Telegram BotToken and ChatId must be configured before manual publishing.");
        }

        var messageIds = new List<string>();
        foreach (var message in SplitForTelegram(title, markdownContent))
        {
            var response = await httpClient.PostAsJsonAsync(
                $"https://api.telegram.org/bot{_options.BotToken}/sendMessage",
                new { chat_id = _options.ChatId, text = message, parse_mode = "MarkdownV2", disable_web_page_preview = true },
                cancellationToken);
            response.EnsureSuccessStatusCode();

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            messageIds.Add(doc.RootElement.GetProperty("result").GetProperty("message_id").GetInt32().ToString());
        }

        return string.Join(',', messageIds);
    }

    // Converts standard markdown to Telegram MarkdownV2.
    // Handles: fenced code blocks, inline code, **bold**/__bold__, # headers, - bullet lists.
    // All other special characters are escaped per MarkdownV2 rules.
    internal static string ConvertMarkdownToV2(string markdown)
    {
        if (string.IsNullOrEmpty(markdown)) return string.Empty;

        var result = new StringBuilder(markdown.Length + 64);
        using var reader = new StringReader(markdown);
        string? line;
        var inCodeBlock = false;
        var first = true;

        while ((line = reader.ReadLine()) != null)
        {
            if (!first) result.Append('\n');
            first = false;

            var trimmed = line.TrimStart();

            // Fenced code block toggle — content is not escaped inside
            if (trimmed.StartsWith("```"))
            {
                inCodeBlock = !inCodeBlock;
                result.Append(line);
                continue;
            }

            if (inCodeBlock)
            {
                result.Append(line);
                continue;
            }

            // ATX headers → bold text (Telegram MarkdownV2 has no heading syntax)
            if (trimmed.StartsWith("### "))
                result.Append('*').Append(EscapePlain(trimmed[4..].Trim())).Append('*');
            else if (trimmed.StartsWith("## "))
                result.Append('*').Append(EscapePlain(trimmed[3..].Trim())).Append('*');
            else if (trimmed.StartsWith("# "))
                result.Append('*').Append(EscapePlain(trimmed[2..].Trim())).Append('*');
            // Bullet list items → • (Unicode bullet, no escaping needed)
            else if (trimmed.Length > 2 && (trimmed[0] is '-' or '*' or '+') && trimmed[1] == ' ')
            {
                var indent = line.Length - trimmed.Length;
                result.Append(' ', indent).Append("• ").Append(ConvertInlineToV2(trimmed[2..]));
            }
            // Horizontal rules — render as a plain separator line
            else if (trimmed is "---" or "***" or "___")
                result.Append("—————");
            else
                result.Append(ConvertInlineToV2(line));
        }

        return result.ToString();
    }

    // Processes inline markdown tokens within a single line and converts to MarkdownV2.
    private static string ConvertInlineToV2(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;

        var result = new StringBuilder(text.Length + 16);
        var i = 0;

        while (i < text.Length)
        {
            var c = text[i];

            // Inline code: `code` — content is not escaped
            if (c == '`' && i + 1 < text.Length && text[i + 1] != '`')
            {
                var end = text.IndexOf('`', i + 1);
                if (end > i)
                {
                    result.Append('`').Append(text, i + 1, end - i - 1).Append('`');
                    i = end + 1;
                    continue;
                }
            }

            // Bold: **text** → *text*
            if (c == '*' && i + 1 < text.Length && text[i + 1] == '*')
            {
                var end = text.IndexOf("**", i + 2, StringComparison.Ordinal);
                if (end >= 0)
                {
                    result.Append('*').Append(EscapePlain(text[(i + 2)..end])).Append('*');
                    i = end + 2;
                    continue;
                }
            }

            // Bold: __text__ → *text*
            if (c == '_' && i + 1 < text.Length && text[i + 1] == '_')
            {
                var end = text.IndexOf("__", i + 2, StringComparison.Ordinal);
                if (end >= 0)
                {
                    result.Append('*').Append(EscapePlain(text[(i + 2)..end])).Append('*');
                    i = end + 2;
                    continue;
                }
            }

            // Italic: _text_ → _text_
            if (c == '_')
            {
                var end = text.IndexOf('_', i + 1);
                if (end > i)
                {
                    result.Append('_').Append(EscapePlain(text[(i + 1)..end])).Append('_');
                    i = end + 1;
                    continue;
                }
            }

            // Escape all remaining MarkdownV2 special chars in plain text
            if (IsV2Special(c)) result.Append('\\');
            result.Append(c);
            i++;
        }

        return result.ToString();
    }

    // Escapes all MarkdownV2 special characters in plain text (no markdown conversion).
    internal static string EscapePlain(string value)
    {
        var result = new StringBuilder(value.Length + 8);
        foreach (var c in value)
        {
            if (IsV2Special(c)) result.Append('\\');
            result.Append(c);
        }
        return result.ToString();
    }

    private static bool IsV2Special(char c) =>
        c is '_' or '*' or '[' or ']' or '(' or ')' or '~' or '`' or '>' or '#' or '+' or '-' or '=' or '|' or '{' or '}' or '.' or '!';
}
