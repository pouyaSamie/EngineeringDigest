using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net;
using System.Text.Json;
using EngineeringDigest.Application.Abstractions;
using EngineeringDigest.Application.Articles;
using Microsoft.Extensions.Options;

namespace EngineeringDigest.Infrastructure.Llm;

public sealed class OpenAiCompatibleLlmClient(HttpClient httpClient, IOptions<LlmOptions> options) : ILlmClient
{
    private readonly LlmOptions _options = options.Value;

    public async Task<VideoClassification> ClassifyAsync(string prompt, CancellationToken cancellationToken)
    {
        if (IsFakeMode())
        {
            return new VideoClassification(true, 0.82m, "Fake local LLM mode classified the video as relevant.");
        }

        var content = await CompleteAsync(prompt, cancellationToken);
        using var doc = JsonDocument.Parse(content);
        var root = doc.RootElement;
        return new VideoClassification(
            root.GetProperty("isRelevant").GetBoolean(),
            root.GetProperty("score").GetDecimal(),
            root.GetProperty("reason").GetString() ?? string.Empty);
    }

    public async Task<GeneratedArticle> GenerateArticleAsync(string prompt, CancellationToken cancellationToken)
    {
        if (IsFakeMode())
        {
            return new GeneratedArticle(
                "راهنمای عملی مهندسی نرم‌افزار",
                """
                ## Introduction
                این مقاله در حالت Fake LLM تولید شده است و برای اجرای محلی بدون فراخوانی سرویس خارجی استفاده می‌شود.

                ## Problem Statement
                تیم‌های مهندسی باید قبل از اعمال تغییر، مسئله، هزینه و اثر آن را روشن کنند.

                ## Technical Explanation
                برای ارزیابی موضوع، شواهد فنی را با معماری فعلی، داده‌های عملیاتی و محدودیت‌های تیم مقایسه کنید.

                ## Enterprise Usage
                در پروژه‌های .NET و ASP.NET Core، تصمیم‌ها را به Spike کوچک، معیار پذیرش و مستندات قابل پیگیری تبدیل کنید.

                ## Common Mistakes
                از تبدیل مستقیم هر ایده به کار اجرایی بدون Review و Validation خودداری کنید.

                ## Team Recommendations
                ابتدا یک تصمیم معماری کوتاه ثبت کنید، سپس در صورت تایید، Backlog item بسازید.

                ## Conclusion
                حالت Fake برای توسعه محلی امن است و جایگزین ارزیابی نهایی با مدل واقعی نیست.
                """,
                "مقاله محلی Fake برای تست گردش کار بدون فراخوانی LLM خارجی.");
        }

        var content = await CompleteAsync(prompt, cancellationToken);
        using var doc = JsonDocument.Parse(content);
        var root = doc.RootElement;
        return new GeneratedArticle(
            root.GetProperty("title").GetString() ?? string.Empty,
            root.GetProperty("contentMarkdown").GetString() ?? string.Empty,
            root.GetProperty("summary").GetString());
    }

    public async Task<ArticleQualityScore> ScoreArticleAsync(string prompt, CancellationToken cancellationToken)
    {
        if (IsFakeMode())
        {
            return new ArticleQualityScore(8m, 8m, 8m, 8m, "Fake local LLM quality score.");
        }

        var content = await CompleteAsync(prompt, cancellationToken);
        using var doc = JsonDocument.Parse(content);
        var root = doc.RootElement;
        return new ArticleQualityScore(
            root.GetProperty("technicalDepth").GetDecimal(),
            root.GetProperty("relevance").GetDecimal(),
            root.GetProperty("readability").GetDecimal(),
            root.GetProperty("practicalValue").GetDecimal(),
            root.GetProperty("reason").GetString() ?? string.Empty);
    }

    public async Task<string> AnswerFromContextAsync(string question, string contextMarkdown, CancellationToken cancellationToken)
    {
        if (IsFakeMode())
        {
            return "این پاسخ در حالت Fake LLM تولید شده است. برای پاسخ نهایی، سرویس LLM واقعی یا local OpenAI-compatible را فعال کنید و منابع نمایش‌داده‌شده را بررسی کنید.";
        }

        var prompt = $"""
        Answer the user's question in Persian using only the provided internal knowledge context.
        Keep technical terms in English. Cite source titles inline when useful.

        Question:
        {question}

        Context:
        {contextMarkdown}

        Return JSON with:
        - answerMarkdown: string
        """;

        var content = await CompleteAsync(prompt, cancellationToken);
        using var doc = JsonDocument.Parse(content);
        return doc.RootElement.GetProperty("answerMarkdown").GetString() ?? string.Empty;
    }

    public async Task<ArticleQualityEvaluation> EvaluateArticleQualityAsync(string title, string contentMarkdown, CancellationToken cancellationToken)
    {
        if (IsFakeMode())
        {
            return new ArticleQualityEvaluation(0.8m, 0.8m, 0.8m, 0.8m, "Fake local LLM knowledge quality evaluation.");
        }

        var prompt = $"""
        Evaluate this Persian engineering article for professional software developers.
        Scores must be decimals from 0 to 1.

        Title:
        {title}

        Content:
        {contentMarkdown}

        Return JSON with:
        - technicalDepth: number
        - clarity: number
        - relevance: number
        - practicalValue: number
        - notes: string
        """;

        var content = await CompleteAsync(prompt, cancellationToken);
        using var doc = JsonDocument.Parse(content);
        var root = doc.RootElement;
        return new ArticleQualityEvaluation(
            root.GetProperty("technicalDepth").GetDecimal(),
            root.GetProperty("clarity").GetDecimal(),
            root.GetProperty("relevance").GetDecimal(),
            root.GetProperty("practicalValue").GetDecimal(),
            root.GetProperty("notes").GetString() ?? string.Empty);
    }

    public async Task<string> GenerateDigestAsync(string inputMarkdown, CancellationToken cancellationToken)
    {
        if (IsFakeMode())
        {
            return "## گزارش هفتگی\nاین گزارش در حالت Fake LLM تولید شده است و برای تست محلی گردش کار استفاده می‌شود.";
        }

        var prompt = $"""
        Generate a concise weekly Persian engineering digest from these approved internal articles.
        Keep technical terms in English and avoid hype.

        Inputs:
        {inputMarkdown}

        Return JSON with:
        - contentMarkdown: string
        """;

        var content = await CompleteAsync(prompt, cancellationToken);
        using var doc = JsonDocument.Parse(content);
        return doc.RootElement.GetProperty("contentMarkdown").GetString() ?? string.Empty;
    }

    private bool IsFakeMode() => string.Equals(_options.Mode, "Fake", StringComparison.OrdinalIgnoreCase);

    private async Task<string> CompleteAsync(string userPrompt, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_options.Model))
        {
            throw new InvalidOperationException("Llm:Model must be configured. Models are never hardcoded.");
        }

        if (!string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);
        }

        var payload = new
        {
            model = _options.Model,
            temperature = 0.2,
            response_format = new { type = "json_object" },
            messages = new[]
            {
                new { role = "system", content = "You are a careful engineering editor. Output valid JSON only." },
                new { role = "user", content = userPrompt }
            }
        };

        using var response = await SendWithRateLimitRetryAsync(payload, cancellationToken);
        response.EnsureSuccessStatusCode();

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        return doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString() ?? "{}";
    }

    private async Task<HttpResponseMessage> SendWithRateLimitRetryAsync(object payload, CancellationToken cancellationToken)
    {
        const int maxAttempts = 4;
        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            var response = await httpClient.PostAsJsonAsync("chat/completions", payload, cancellationToken);
            if (response.StatusCode != HttpStatusCode.TooManyRequests || attempt == maxAttempts)
            {
                return response;
            }

            var delay = response.Headers.RetryAfter?.Delta
                ?? (response.Headers.RetryAfter?.Date is { } retryAt
                    ? retryAt - DateTimeOffset.UtcNow
                    : TimeSpan.FromSeconds(Math.Pow(2, attempt)));
            response.Dispose();

            await Task.Delay(delay < TimeSpan.Zero ? TimeSpan.Zero : delay, cancellationToken);
        }

        throw new InvalidOperationException("Unreachable LLM retry state.");
    }
}
