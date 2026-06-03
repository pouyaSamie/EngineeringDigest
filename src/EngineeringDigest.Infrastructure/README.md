# English

## EngineeringDigest.Infrastructure

## Project Purpose

`EngineeringDigest.Infrastructure` is the implementation layer. It connects the application contracts to PostgreSQL, Wolverine, external HTTP services, LLM providers, transcript retrieval, Telegram publishing, embeddings, knowledge search, and engineering intelligence.

## Business Purpose

This project turns the platform from a model into a working system. It performs the real operational work: discover videos, get transcripts, ask the LLM for classification and articles, score quality, store data durably, preserve audit history, promote approved content into knowledge, and create reviewable engineering insights.

## Technical Responsibilities

- Configure EF Core contexts and migrations for PostgreSQL.
- Configure Wolverine durable messaging with PostgreSQL inbox/outbox storage.
- Implement workflow handlers for video, article, knowledge, and engineering-intelligence commands.
- Implement provider clients for YouTube RSS, transcript service, OpenAI-compatible LLM, embeddings, Telegram, and fake Azure DevOps.
- Seed channels, prompt templates, operational settings, and a default project context.
- Provide health checks, retry policies, metrics, and structured operational hooks.
- Persist operational logs and refresh database-backed runtime log settings.

## Main Dependencies

- `Microsoft.EntityFrameworkCore`
- `Npgsql.EntityFrameworkCore.PostgreSQL`
- `WolverineFx`, `WolverineFx.EntityFrameworkCore`, `WolverineFx.Postgresql`
- `Microsoft.Extensions.Http.Polly`
- `System.ServiceModel.Syndication`
- `Microsoft.Extensions.Diagnostics.HealthChecks`
- `Serilog`

## Project Structure

| Folder | Responsibility |
| --- | --- |
| `Persistence` | EF Core DbContexts, migrations, configuration, and seeding. |
| `Messaging` | Wolverine configuration and command handlers. |
| `Llm` | OpenAI-compatible LLM client and options. |
| `Transcripts` | Transcript client and options. |
| `YouTube` | RSS feed client and options. |
| `Settings` | Database-backed application settings and operational logging defaults. |
| `Operations` | Operational log maintenance, Serilog sink, and runtime level switch refresh. |
| `Telegram` | Manual publish client, preview generation, and options. |
| `Knowledge` | Knowledge service, store, RAG, embeddings, semantic scoring, and related articles. |
| `EngineeringIntelligence` | Insight generation, scoring, notification, and fake Azure DevOps adapter. |
| `Prompts` | Database-backed prompt loading and rendering. |
| `Health` | PostgreSQL, transcript service, and LLM health checks. |
| `Observability` | Metrics meter and counters. |

## Key Classes

- `EngineeringDigestDbContext`: stores channels, videos, articles, jobs, prompt templates, audit trails, application settings, operational logs, and engineering-intelligence records.
- `KnowledgeDbContext`: stores knowledge articles, tags, references, relations, learning paths, digests, and search logs.
- `DbInitializer`: applies migrations and seeds prompt templates, channels, and the default `ProjectContext`.
- `VideoWorkflowHandlers`: implements discovery, transcript extraction, classification, article generation, approval, publishing, cleanup, and knowledge promotion handlers.
- `EngineeringIntelligenceHandlers`: delegates engineering-intelligence commands to `IEngineeringIntelligenceService`.
- `OperationalLogHandlers`: runs `CleanupOperationalLogs` through database-backed retention settings.
- `WolverineConfiguration`: enables PostgreSQL message persistence, EF transactions, durable local queues, outbox, retries, and fault events.
- `DatabaseOperationalLogSink`: persists Serilog events into `OperationalLogs` while never allowing logging failures to break application execution.
- `OperationalLoggingSettingsRefreshService`: refreshes the shared Serilog level switch from `ApplicationSettings`.
- `OpenAiCompatibleLlmClient`: implements JSON-only chat-completion calls and fake mode.
- `OpenAiCompatibleEmbeddingProvider`: supports fake, OpenAI-compatible, and Cloudflare Workers AI embedding modes.
- `TelegramPublisher`: publishes only when called by the approved manual workflow and splits long Markdown messages.
- `KnowledgeService`: promotes approved articles, creates embeddings, searches, rebuilds relations, assigns learning paths, and creates digests.
- `EngineeringIntelligenceService`: detects trends, gaps, technical-debt signals, and project impact; all outputs remain reviewable.

## Key Interfaces

Infrastructure implements interfaces defined in `EngineeringDigest.Application`:

- `IYouTubeRssClient`
- `ITranscriptClient`
- `ILlmClient`
- `ITelegramPublisher`
- `IPromptTemplateProvider`
- `IArticleQualityScorer`
- `IKnowledgeService`
- `IKnowledgeStore`
- `IRagService`
- `IEmbeddingProvider`
- `IEngineeringIntelligenceService`
- `IEngineeringInsightScoringService`
- `IEngineeringNotificationService`
- `IAzureDevOpsClient`
- `IApplicationSettingsService`
- `IOperationalLogMaintenanceService`
- `IYouTubeChannelSourceNormalizer`

## Processing Flow

```mermaid
flowchart TD
    Discover[DiscoverVideos] --> RSS[YouTubeRssClient]
    RSS --> Insert[Insert Video]
    Insert --> Transcript[TranscriptClient]
    Transcript --> Classify[OpenAiCompatibleLlmClient Classify]
    Classify --> Relevant{Relevant?}
    Relevant -- no --> NotRelevant[Mark NotRelevant]
    Relevant -- yes --> Generate[Generate Article]
    Generate --> Score[LlmArticleQualityScorer]
    Score --> Pending[Save PendingReview]
    Pending --> Approve[ApproveArticle]
    Approve --> Knowledge[PromoteApprovedArticleToKnowledge]
    Approve --> Publish[PublishArticle]
    Publish --> Telegram[TelegramPublisher]
```

Handlers are written to be idempotent where the workflow requires it. For example, duplicate videos are ignored by `YouTubeVideoId`, existing transcripts are not re-extracted, and an already-published article is not published twice.

## Example Scenarios

- Real YouTube mode reads RSS XML using `System.ServiceModel.Syndication`; fake mode returns one deterministic item.
- Real transcript mode posts to `/transcripts`; fake mode returns a local string.
- Real LLM mode calls `chat/completions` with `response_format=json_object`; fake mode returns deterministic classification, article, scoring, RAG, and digest outputs.
- Cloudflare embedding mode derives `https://api.cloudflare.com/client/v4/accounts/{account}/ai/v1` and posts to `/embeddings` without dimensions.
- Approving an article emits knowledge promotion; publishing remains a separate manual command.
- Azure DevOps creation uses `FakeAzureDevOpsClient`; real work item creation is intentionally not implemented.

## Configuration

Common keys:

| Section | Used by |
| --- | --- |
| `ConnectionStrings:DefaultConnection` | EF Core contexts and Wolverine PostgreSQL persistence. |
| `Seed:Channels` | `DbInitializer` channel seeding. |
| `YouTube:Mode` | `YouTubeRssClient`. |
| `Transcript:Mode`, `Transcript:BaseUrl` | `TranscriptClient` and health check. |
| `Llm:Mode`, `Llm:BaseUrl`, `Llm:ApiKey`, `Llm:Model` | `OpenAiCompatibleLlmClient` and health check. |
| `Embedding:*` | `OpenAiCompatibleEmbeddingProvider`. |
| `Telegram:*` | `TelegramPublisher`. |
| `AzureDevOps:*` | fake/future Azure DevOps behavior. |
| `ApplicationSettings` table | Runtime log level, log retention, cleanup interval, Google allowed domains, admin emails, and role assignments. |

## Extension Points

- Add new providers by implementing Application interfaces and registering them in `ServiceCollectionExtensions`.
- Add new workflow steps as Application command records plus handler methods.
- Add new persisted fields through Domain changes, EF configurations, migrations, and tests.
- Add real Azure DevOps integration behind `IAzureDevOpsClient` without changing Admin or Application.
- Replace vector-literal storage by updating `IKnowledgeStore` and `KnowledgeService` scoring boundaries.

## Testing

Run all tests:

```powershell
dotnet test EngineeringDigest.sln
```

Relevant tests include:

- `WorkflowTests` for state transitions and manual publish rules.
- `EmbeddingProviderTests` for Cloudflare Workers AI request behavior.
- `KnowledgeTests` for vector literal and knowledge behavior.
- `EngineeringIntelligenceTests` for insight scoring and review behavior.
- `RealIntegrationTests` when `RUN_REAL_INTEGRATION_TESTS=true`.

## Troubleshooting

- If Wolverine tables are missing, restart the app; `UseResourceSetupOnStartup(SetupOnly)` creates resources.
- If database auth fails after changing `.env`, recreate the PostgreSQL volume or use the original credentials.
- If `/health` is degraded for LLM, check `Llm:Model`, `Llm:BaseUrl`, and API key.
- If transcript extraction fails, verify the FastAPI service and whether the video has an available transcript.
- If Telegram sends nothing, confirm the article is approved and `Telegram:Mode=Real`; the system never auto-publishes generated articles.

## Relationship To Other Projects

- Implements contracts from `EngineeringDigest.Application`.
- Persists entities from `EngineeringDigest.Domain`.
- Registered by both `EngineeringDigest.Worker` and `EngineeringDigest.Admin`.
- Tested by `EngineeringDigest.Tests`.

## Recommended Improvements

- Add a real Azure DevOps client and keep the fake client for tests.
- Add native PostgreSQL vector search after operational requirements justify it.
- Add more granular health checks for embeddings and Telegram.
- Add browser-level tests for workflows that currently depend on Blazor UI actions.
- Move long-running AI work to explicit queues if throughput increases.

---

# فارسی

<div dir="rtl">

## EngineeringDigest.Infrastructure

## هدف پروژه

پروژه `EngineeringDigest.Infrastructure` لایه پیاده‌سازی است. این لایه contractهای Application را به PostgreSQL، Wolverine، سرویس‌های HTTP خارجی، LLM، transcript، Telegram، embedding، knowledge search و engineering intelligence وصل می‌کند.

## هدف کسب‌وکاری

این لایه مدل را به سیستم عملیاتی تبدیل می‌کند. کار واقعی در اینجا انجام می‌شود: کشف ویدئو، دریافت transcript، درخواست classification و article از LLM، امتیازدهی کیفیت، ذخیره durable، ثبت audit، انتقال article تأییدشده به knowledge و ساخت insightهای قابل بازبینی.

## مسئولیت‌های فنی

- پیکربندی EF Core contextها و migrationها برای PostgreSQL.
- پیکربندی Wolverine durable messaging با inbox/outbox در PostgreSQL.
- پیاده‌سازی handlerهای workflow برای video، article، knowledge و engineering intelligence.
- پیاده‌سازی clientهای YouTube RSS، transcript، LLM سازگار با OpenAI، embedding، Telegram و Azure DevOps fake.
- seed کردن channel، prompt template و project context پیش‌فرض.
- ارائه health check، retry policy، metrics و hookهای عملیاتی.

## وابستگی‌های اصلی

- `Microsoft.EntityFrameworkCore`
- `Npgsql.EntityFrameworkCore.PostgreSQL`
- `WolverineFx`
- `WolverineFx.EntityFrameworkCore`
- `WolverineFx.Postgresql`
- `Microsoft.Extensions.Http.Polly`
- `System.ServiceModel.Syndication`
- `Microsoft.Extensions.Diagnostics.HealthChecks`

## ساختار پروژه

| پوشه | مسئولیت |
| --- | --- |
| `Persistence` | DbContextها، migrationها، configuration و seed. |
| `Messaging` | تنظیمات Wolverine و handlerهای command. |
| `Llm` | Client و options برای LLM سازگار با OpenAI. |
| `Transcripts` | Client و options مربوط به transcript. |
| `YouTube` | Client مربوط به RSS و options. |
| `Telegram` | Publish دستی، preview و options. |
| `Knowledge` | Knowledge service، store، RAG، embedding و related articles. |
| `EngineeringIntelligence` | تولید insight، scoring، notification و Azure DevOps fake. |
| `Prompts` | خواندن و render کردن prompt از database. |
| `Health` | Health checkهای PostgreSQL، transcript و LLM. |
| `Observability` | Meter و counterهای metrics. |

## کلاس‌های کلیدی

- کلاس `EngineeringDigestDbContext`: داده‌های channel، video، article، job، prompt، audit و engineering intelligence را ذخیره می‌کند.
- کلاس `KnowledgeDbContext`: داده‌های knowledge article، tag، reference، relation، learning path، digest و search log را ذخیره می‌کند.
- کلاس `DbInitializer`: migrationها را اجرا می‌کند و promptها، channelها و project context را seed می‌کند.
- کلاس `VideoWorkflowHandlers`: discovery، transcript، classification، generation، approval، publishing، cleanup و knowledge promotion را پیاده‌سازی می‌کند.
- کلاس `EngineeringIntelligenceHandlers`: commandهای engineering intelligence را به سرویس مربوطه می‌سپارد.
- کلاس `WolverineConfiguration`: message persistence، EF transaction، durable queue، outbox، retry و fault event را فعال می‌کند.
- کلاس `OpenAiCompatibleLlmClient`: chat completion سازگار با OpenAI و fake mode را پیاده‌سازی می‌کند.
- کلاس `OpenAiCompatibleEmbeddingProvider`: حالت‌های fake، OpenAI-compatible و Cloudflare Workers AI را پشتیبانی می‌کند.
- کلاس `TelegramPublisher`: فقط در workflow دستی تأییدشده publish می‌کند و پیام‌های طولانی markdown را تقسیم می‌کند.
- کلاس `KnowledgeService`: article تأییدشده را promote می‌کند، embedding می‌سازد، search و relation و digest را مدیریت می‌کند.
- کلاس `EngineeringIntelligenceService`: trend، gap، technical debt و project impact را تولید می‌کند و خروجی را قابل بازبینی نگه می‌دارد.

## Interfaceهای کلیدی

لایه Infrastructure این interfaceهای تعریف‌شده در Application را پیاده‌سازی می‌کند:

- `IYouTubeRssClient`
- `ITranscriptClient`
- `ILlmClient`
- `ITelegramPublisher`
- `IPromptTemplateProvider`
- `IArticleQualityScorer`
- `IKnowledgeService`
- `IKnowledgeStore`
- `IRagService`
- `IEmbeddingProvider`
- `IEngineeringIntelligenceService`
- `IEngineeringInsightScoringService`
- `IEngineeringNotificationService`
- `IAzureDevOpsClient`

## جریان پردازش

```mermaid
flowchart TD
    Discover[DiscoverVideos] --> RSS[YouTubeRssClient]
    RSS --> Insert[Insert Video]
    Insert --> Transcript[TranscriptClient]
    Transcript --> Classify[OpenAiCompatibleLlmClient Classify]
    Classify --> Relevant{Relevant?}
    Relevant -- no --> NotRelevant[Mark NotRelevant]
    Relevant -- yes --> Generate[Generate Article]
    Generate --> Score[LlmArticleQualityScorer]
    Score --> Pending[Save PendingReview]
    Pending --> Approve[ApproveArticle]
    Approve --> Knowledge[PromoteApprovedArticleToKnowledge]
    Approve --> Publish[PublishArticle]
    Publish --> Telegram[TelegramPublisher]
```

handlerها تا حد لازم idempotent هستند. ویدئوی تکراری با `YouTubeVideoId` نادیده گرفته می‌شود، transcript موجود دوباره استخراج نمی‌شود، و article منتشرشده دوباره publish نمی‌شود.

## سناریوهای نمونه

- در YouTube، حالت `Real` فایل RSS XML را می‌خواند؛ حالت `Fake` یک آیتم قطعی محلی برمی‌گرداند.
- در Transcript، حالت `Real` به `/transcripts` درخواست می‌فرستد؛ حالت `Fake` متن محلی برمی‌گرداند.
- در LLM، حالت `Real` به `chat/completions` با JSON output درخواست می‌دهد؛ حالت `Fake` خروجی قطعی می‌دهد.
- در embedding، حالت `Cloudflare` آدرس `https://api.cloudflare.com/client/v4/accounts/{account}/ai/v1` را می‌سازد و بدون dimensions به `/embeddings` درخواست می‌دهد.
- تأیید article دستور knowledge promotion را منتشر می‌کند؛ publish همچنان یک command جدا و دستی است.
- بخش Azure DevOps فعلاً از `FakeAzureDevOpsClient` استفاده می‌کند.

## Configuration

| بخش | مصرف‌کننده |
| --- | --- |
| `ConnectionStrings:DefaultConnection` | EF Core contextها و Wolverine PostgreSQL. |
| `Seed:Channels` | seed کردن channel در `DbInitializer`. |
| `YouTube:Mode` | کلاس `YouTubeRssClient`. |
| `Transcript:Mode`، `Transcript:BaseUrl` | کلاس `TranscriptClient` و health check. |
| `Llm:Mode`، `Llm:BaseUrl`، `Llm:ApiKey`، `Llm:Model` | کلاس `OpenAiCompatibleLlmClient` و health check. |
| `Embedding:*` | کلاس `OpenAiCompatibleEmbeddingProvider`. |
| `Telegram:*` | کلاس `TelegramPublisher`. |
| `AzureDevOps:*` | رفتار fake یا آینده Azure DevOps. |

## نقاط توسعه

- برای اضافه کردن provider جدید، interface مربوطه را در Application پیاده‌سازی کنید و در `ServiceCollectionExtensions` ثبت کنید.
- هر مرحله جدید workflow به یک command جدید در Application و یک handler جدید در Infrastructure نیاز دارد.
- هر فیلد persisted جدید به تغییر Domain، mapping، migration و تست نیاز دارد.
- Azure DevOps واقعی پشت `IAzureDevOpsClient` اضافه شود.
- ذخیره vector literal می‌تواند پشت `IKnowledgeStore` با جستجوی vector واقعی جایگزین شود.

## تست

```powershell
dotnet test EngineeringDigest.sln
```

تست‌های مهم:

- فایل `WorkflowTests` برای قوانین workflow و publish دستی.
- فایل `EmbeddingProviderTests` برای رفتار Cloudflare Workers AI.
- فایل `KnowledgeTests` برای vector literal و knowledge.
- فایل `EngineeringIntelligenceTests` برای scoring و review.
- فایل `RealIntegrationTests` فقط وقتی `RUN_REAL_INTEGRATION_TESTS=true` باشد.

## عیب‌یابی

- اگر جداول Wolverine وجود ندارند، برنامه را restart کنید؛ resource setup در startup اجرا می‌شود.
- اگر اتصال database بعد از تغییر `.env` خطا می‌دهد، volume PostgreSQL را بازسازی کنید یا credential قبلی را استفاده کنید.
- اگر `/health` برای LLM به حالت degraded رفته، مقادیر `Llm:Model`، `Llm:BaseUrl` و API key را بررسی کنید.
- اگر transcript خطا دارد، سرویس FastAPI و وجود transcript برای ویدئو را بررسی کنید.
- اگر Telegram پیام نمی‌فرستد، مطمئن شوید article در وضعیت approved است و `Telegram:Mode=Real` تنظیم شده؛ سیستم هیچ‌گاه auto publish ندارد.

## ارتباط با پروژه‌های دیگر

- contractهای `EngineeringDigest.Application` را پیاده‌سازی می‌کند.
- entityهای `EngineeringDigest.Domain` را persist می‌کند.
- توسط `EngineeringDigest.Worker` و `EngineeringDigest.Admin` ثبت و استفاده می‌شود.
- توسط `EngineeringDigest.Tests` تست می‌شود.

## بهبودهای پیشنهادی

- یک client واقعی Azure DevOps اضافه شود و client fake برای تست باقی بماند.
- پس از توجیه عملیاتی، PostgreSQL vector search بومی اضافه شود.
- health checkهای دقیق‌تر برای embedding و Telegram اضافه شود.
- برای workflowهای UI، تست browser اضافه شود.
- اگر حجم پردازش AI زیاد شد، queueهای اختصاصی‌تر تعریف شود.

</div>
