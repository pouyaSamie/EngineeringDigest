# English

## EngineeringDigest.Application

## Project Purpose

`EngineeringDigest.Application` defines the application boundary. It contains commands, service interfaces, and small request/response records that describe what the system can do without depending on infrastructure libraries.

## Business Purpose

This project makes the workflow understandable and replaceable. The rest of the solution can say "classify this video", "publish this article", or "generate a weekly report" without knowing whether the implementation uses Groq, OpenAI, Cloudflare, Telegram, PostgreSQL, or a fake local provider.

## Technical Responsibilities

- Define Wolverine command records.
- Define provider abstractions such as `ILlmClient`, `ITranscriptClient`, `ITelegramPublisher`, and `IYouTubeRssClient`.
- Define knowledge contracts for search, RAG, embeddings, analytics, and learning paths.
- Define engineering-intelligence contracts for scoring, notifications, Azure DevOps integration, and insight workflows.
- Keep implementation details out of the application boundary.

## Main Dependencies

This project references only `EngineeringDigest.Domain`. It has no direct dependency on EF Core, Wolverine, HTTP clients, Blazor, Telegram, or LLM SDKs.

## Project Structure

| Folder | Responsibility |
| --- | --- |
| `Messaging` | Command records consumed by Wolverine handlers. |
| `Abstractions` | Integration and application service interfaces. |
| `Articles` | LLM output and scoring records. |
| `Knowledge` | Search, RAG, embedding, analytics, learning path, and knowledge-service contracts. |
| `EngineeringIntelligence` | Project insight, scoring, notification, and Azure DevOps contracts. |
| `Videos` | `DiscoveredVideo` DTO from RSS discovery. |
| `Channels` | Seed channel request contract. |
| `Prompts` | Prompt template result record. |

## Key Classes

- `DiscoverVideos`, `ExtractTranscript`, `ClassifyVideo`, `GenerateArticle`, `ApproveArticle`, and `PublishArticle`: the core content workflow commands.
- `PromoteApprovedArticleToKnowledge`, `RebuildKnowledgeEmbeddings`, `RebuildRelatedKnowledge`, and `GenerateWeeklyKnowledgeDigest`: knowledge platform commands.
- `AnalyzeProjectImpact`, `DetectTechnologyTrends`, `DetectKnowledgeGaps`, `DetectTechnicalDebtSignals`, and `GenerateWeeklyEngineeringIntelligenceReport`: engineering-intelligence commands.
- `VideoClassification`, `GeneratedArticle`, `ArticleQualityScore`, and `ArticleQualityEvaluation`: structured LLM output records.
- `KnowledgeSearchRequest`, `KnowledgeSearchResult`, `RagAnswer`, and `EmbeddingRequest`: knowledge contracts used by Infrastructure and Admin.

## Key Interfaces

- `ILlmClient`: classification, article generation, quality scoring, RAG answers, article evaluation, and weekly digest generation.
- `ITranscriptClient`: returns normalized transcript text for a YouTube video ID.
- `ITelegramPublisher`: publishes approved articles and creates Telegram previews.
- `IYouTubeRssClient`: reads latest videos from a channel RSS feed.
- `IPromptTemplateProvider`: loads and renders active prompt templates.
- `IArticleQualityScorer`: scores generated articles.
- `IKnowledgeService`, `IKnowledgeStore`, `IRagService`, and `IEmbeddingProvider`: knowledge-base operations.
- `IEngineeringIntelligenceService`, `IEngineeringInsightScoringService`, `IEngineeringNotificationService`, and `IAzureDevOpsClient`: engineering-intelligence operations.

## Processing Flow

```mermaid
flowchart LR
    Command[Application command] --> Handler[Infrastructure handler]
    Handler --> Interface[Application interface]
    Interface --> Implementation[Infrastructure implementation]
    Implementation --> Result[Application DTO/result]
    Result --> Domain[Domain state update]
```

The Application project defines the vocabulary. Infrastructure supplies the behavior.

## Example Scenarios

- The worker publishes `DiscoverVideos`; Infrastructure handles the command and stores new `Video` entities.
- The admin UI publishes `ApproveArticle`; the handler updates domain state and emits `PromoteApprovedArticleToKnowledge`.
- A knowledge search page calls `IKnowledgeService.SearchAsync` with a `KnowledgeSearchRequest`.
- A future real Azure DevOps client can replace `FakeAzureDevOpsClient` as long as it implements `IAzureDevOpsClient`.

## Configuration

Application contains no configuration files. Configuration keys are documented here because they affect interface implementations:

- `Llm:*` configures `ILlmClient`.
- `Transcript:*` configures `ITranscriptClient`.
- `Telegram:*` configures `ITelegramPublisher`.
- `Embedding:*` configures `IEmbeddingProvider`.
- `AzureDevOps:*` configures future or fake `IAzureDevOpsClient` behavior.

## Extension Points

- Add a new command record when the system needs a new use case or asynchronous workflow step.
- Add an interface when Infrastructure needs to hide a replaceable external dependency.
- Prefer small immutable records for request and response shapes.
- Keep provider-specific settings out of Application; use typed options in Infrastructure.

## Testing

Application contracts are mostly tested through Infrastructure and domain workflow tests. When adding a command or interface, add tests around the handler or service that consumes it.

```powershell
dotnet test EngineeringDigest.sln
```

## Troubleshooting

- If Wolverine cannot find a handler, check that the command record is public and that Infrastructure handler discovery includes the assembly.
- If a provider replacement is hard, the interface may be leaking implementation details and should be simplified.
- If Application starts referencing infrastructure packages, the Clean Architecture boundary is being broken.

## Relationship To Other Projects

- References `EngineeringDigest.Domain`.
- Referenced by `EngineeringDigest.Infrastructure`.
- Used indirectly by `EngineeringDigest.Admin` and `EngineeringDigest.Worker` through commands and injected services.
- Used by tests to exercise workflow contracts.

## Recommended Improvements

- Add XML documentation for public interfaces if these contracts become shared across teams.
- Split knowledge and engineering-intelligence contracts into separate assemblies only if versioning pressure appears.
- Add command validation records if commands start carrying user-entered complex data.

---

# فارسی

<div dir="rtl">

## EngineeringDigest.Application

## هدف پروژه

پروژه `EngineeringDigest.Application` مرز کاربردی سیستم را تعریف می‌کند. این لایه شامل commandها، interfaceهای سرویس و recordهای کوچک ورودی/خروجی است که قابلیت‌های سیستم را بدون وابستگی به Infrastructure توضیح می‌دهند.

## هدف کسب‌وکاری

این لایه باعث می‌شود workflow قابل فهم و قابل جایگزینی بماند. بقیه solution می‌توانند بگویند «این ویدئو را classify کن» یا «این article را publish کن»، بدون اینکه بدانند پشت صحنه Groq، OpenAI، Cloudflare، Telegram، PostgreSQL یا یک provider محلی fake استفاده می‌شود.

## مسئولیت‌های فنی

- تعریف commandهای Wolverine.
- تعریف abstractionهایی مثل `ILlmClient`، `ITranscriptClient`، `ITelegramPublisher` و `IYouTubeRssClient`.
- تعریف contractهای knowledge برای search، RAG، embedding، analytics و learning path.
- تعریف contractهای engineering intelligence برای scoring، notification، Azure DevOps و insight workflow.
- دور نگه داشتن جزئیات پیاده‌سازی از مرز Application.

## وابستگی‌های اصلی

این لایه فقط به `EngineeringDigest.Domain` وابسته است و وابستگی مستقیم به EF Core، Wolverine، HttpClient، Blazor، Telegram یا SDKهای LLM ندارد.

## ساختار پروژه

| پوشه | مسئولیت |
| --- | --- |
| `Messaging` | Commandهایی که توسط handlerهای Wolverine مصرف می‌شوند. |
| `Abstractions` | Interfaceهای integration و سرویس‌های کاربردی. |
| `Articles` | Recordهای خروجی LLM و امتیازدهی. |
| `Knowledge` | Contractهای search، RAG، embedding، analytics و learning path. |
| `EngineeringIntelligence` | Contractهای insight، scoring، notification و Azure DevOps. |
| `Videos` | DTO مربوط به ویدئوی کشف‌شده از RSS. |
| `Channels` | Contract مربوط به seed کردن channel. |
| `Prompts` | Record نتیجه prompt template. |

## کلاس‌ها و Recordهای کلیدی

- Commandهای اصلی workflow محتوا: `DiscoverVideos`، `ExtractTranscript`، `ClassifyVideo`، `GenerateArticle`، `ApproveArticle` و `PublishArticle`.
- Commandهای knowledge platform: `PromoteApprovedArticleToKnowledge`، `RebuildKnowledgeEmbeddings` و `GenerateWeeklyKnowledgeDigest`.
- Commandهای engineering intelligence: `AnalyzeProjectImpact`، `DetectTechnologyTrends`، `DetectKnowledgeGaps` و `DetectTechnicalDebtSignals`.
- خروجی‌های ساختاریافته LLM: `VideoClassification`، `GeneratedArticle` و `ArticleQualityScore`.
- Contractهای knowledge: `KnowledgeSearchRequest`، `KnowledgeSearchResult`، `RagAnswer` و `EmbeddingRequest`.

## Interfaceهای کلیدی

- اینترفیس `ILlmClient`: classification، article generation، quality scoring، RAG answer و digest را انجام می‌دهد.
- اینترفیس `ITranscriptClient`: transcript نرمال‌شده را برای یک YouTube video ID برمی‌گرداند.
- اینترفیس `ITelegramPublisher`: article تأییدشده را منتشر می‌کند و preview می‌سازد.
- اینترفیس `IYouTubeRssClient`: آخرین ویدئوهای RSS کانال را می‌خواند.
- اینترفیس `IPromptTemplateProvider`: prompt فعال را می‌خواند و render می‌کند.
- اینترفیس `IArticleQualityScorer`: article تولیدشده را امتیازدهی می‌کند.
- اینترفیس‌های `IKnowledgeService`، `IKnowledgeStore`، `IRagService` و `IEmbeddingProvider`: عملیات knowledge base.
- اینترفیس‌های `IEngineeringIntelligenceService`، `IEngineeringInsightScoringService`، `IEngineeringNotificationService` و `IAzureDevOpsClient`: عملیات engineering intelligence.

## جریان پردازش

```mermaid
flowchart LR
    Command[Application command] --> Handler[Infrastructure handler]
    Handler --> Interface[Application interface]
    Interface --> Implementation[Infrastructure implementation]
    Implementation --> Result[Application DTO/result]
    Result --> Domain[Domain state update]
```

لایه Application واژگان و contractها را تعریف می‌کند؛ Infrastructure رفتار واقعی را پیاده‌سازی می‌کند.

## سناریوهای نمونه

- سرویس Worker دستور `DiscoverVideos` را منتشر می‌کند و handler در Infrastructure ویدئوهای جدید را ذخیره می‌کند.
- پنل Admin دستور `ApproveArticle` را منتشر می‌کند و handler وضعیت domain را تغییر می‌دهد و `PromoteApprovedArticleToKnowledge` را منتشر می‌کند.
- صفحه knowledge search از `IKnowledgeService.SearchAsync` با `KnowledgeSearchRequest` استفاده می‌کند.
- یک client واقعی Azure DevOps در آینده می‌تواند جایگزین `FakeAzureDevOpsClient` شود، به شرط پیاده‌سازی `IAzureDevOpsClient`.

## Configuration

لایه Application فایل configuration ندارد، اما این کلیدها پیاده‌سازی interfaceها را کنترل می‌کنند:

- کلید `Llm:*` برای `ILlmClient`.
- کلید `Transcript:*` برای `ITranscriptClient`.
- کلید `Telegram:*` برای `ITelegramPublisher`.
- کلید `Embedding:*` برای `IEmbeddingProvider`.
- کلید `AzureDevOps:*` برای رفتار fake یا آینده `IAzureDevOpsClient`.

## نقاط توسعه

- برای use case یا مرحله جدید workflow، یک command جدید اضافه کنید.
- برای وابستگی خارجی قابل تعویض، یک interface اضافه کنید.
- برای request و response از recordهای کوچک و immutable استفاده کنید.
- تنظیمات providerها را در Application قرار ندهید؛ typed options در Infrastructure باشد.

## تست

Contractهای Application بیشتر از طریق handlerها و سرویس‌های Infrastructure تست می‌شوند. برای هر command یا interface جدید، تست handler یا service مصرف‌کننده را اضافه کنید.

```powershell
dotnet test EngineeringDigest.sln
```

## عیب‌یابی

- اگر Wolverine handler را پیدا نمی‌کند، public بودن command و discovery اسمبلی Infrastructure را بررسی کنید.
- اگر تعویض provider سخت شده، احتمالاً interface جزئیات پیاده‌سازی را نشت داده است.
- اگر Application به packageهای Infrastructure وابسته شد، مرز Clean Architecture شکسته شده است.

## ارتباط با پروژه‌های دیگر

- این لایه به `EngineeringDigest.Domain` وابسته است.
- توسط `EngineeringDigest.Infrastructure` استفاده می‌شود.
- پنل Admin و سرویس Worker از commandها و سرویس‌های این لایه استفاده می‌کنند.
- تست‌ها از contractها برای بررسی workflow استفاده می‌کنند.

## بهبودهای پیشنهادی

- اگر contractها بین تیم‌ها مشترک شدند، XML documentation اضافه شود.
- بخش‌های knowledge و engineering intelligence فقط در صورت فشار versioning به assembly جدا منتقل شوند.
- اگر commandها داده پیچیده کاربر گرفتند، validation مستقل اضافه شود.

</div>
