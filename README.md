# English

## Engineering Digest

Engineering Digest is an internal .NET platform that watches selected technical YouTube channels, extracts transcripts, evaluates whether each video is useful for professional developers, generates practical Persian engineering articles, and publishes only manually approved articles to Telegram.

The system is intentionally workflow-oriented. Discovery and drafting can be automated, but publication is a human decision.

## Project Overview

The platform turns external video content into internal written knowledge. It combines RSS ingestion, transcript extraction, LLM-based classification and article generation, manual review, Telegram publishing, a searchable knowledge base, and an engineering-intelligence layer that can turn approved knowledge into reviewable project insights.

## Business Goal

The goal is to help .NET, ASP.NET Core, Blazor, backend, architecture, and DevOps teams learn from high-signal engineering videos without treating videos as final documentation. The generated Persian article must teach a concept, explain when it matters, identify mistakes, and give practical team recommendations.

## Architecture Overview

The solution follows Clean Architecture boundaries:

- `EngineeringDigest.Domain` contains entities, status enums, and business state transitions.
- `EngineeringDigest.Application` contains commands, service abstractions, and DTO contracts.
- `EngineeringDigest.Infrastructure` implements persistence, messaging handlers, integrations, health checks, observability, knowledge services, and engineering-intelligence services.
- `EngineeringDigest.Worker` runs scheduled background discovery and maintenance.
- `EngineeringDigest.Admin` is the Blazor Server operations UI.
- `transcript-service` is a Python FastAPI service that retrieves and normalizes YouTube transcripts.

```mermaid
flowchart LR
    YouTube[YouTube RSS] --> Worker[EngineeringDigest.Worker]
    Worker --> Wolverine[Wolverine commands]
    Wolverine --> Infra[EngineeringDigest.Infrastructure handlers]
    Infra --> Postgres[(PostgreSQL)]
    Infra --> Transcript[FastAPI transcript service]
    Infra --> LLM[OpenAI-compatible LLM]
    Infra --> Embedding[Embedding provider]
    Admin[Blazor Admin UI] --> Postgres
    Admin --> Wolverine
    Admin --> Telegram[Telegram API]
    Infra --> Knowledge[Knowledge platform]
    Knowledge --> Intelligence[Engineering Intelligence]
```

This diagram shows the implemented runtime shape: the worker and admin UI share the same infrastructure services and PostgreSQL database, while Wolverine persists durable messages in PostgreSQL.

## Solution Structure

| Path | Purpose |
| --- | --- |
| `src/EngineeringDigest.Domain` | Domain entities, workflow statuses, audit base class, knowledge and engineering-intelligence models. |
| `src/EngineeringDigest.Application` | Commands, integration interfaces, request/response records, and service contracts. |
| `src/EngineeringDigest.Infrastructure` | EF Core contexts, migrations, Wolverine handlers, external clients, knowledge services, health checks, and observability. |
| `src/EngineeringDigest.Worker` | Background service that periodically publishes discovery, cleanup, metadata refresh, and intelligence commands. |
| `src/EngineeringDigest.Admin` | Blazor Server UI for videos, articles, channels, logs, settings, prompts, jobs, audit, knowledge, and engineering intelligence. |
| `tests/EngineeringDigest.Tests` | xUnit tests for domain workflow, knowledge behavior, embeddings, engineering intelligence, and optional real integrations. |
| `transcript-service` | FastAPI transcript service using `youtube-transcript-api`. |
| `docs` | Architecture and operational documentation. |

Project-specific READMEs:

- [Domain README](src/EngineeringDigest.Domain/README.md)
- [Application README](src/EngineeringDigest.Application/README.md)
- [Infrastructure README](src/EngineeringDigest.Infrastructure/README.md)
- [Worker README](src/EngineeringDigest.Worker/README.md)
- [Admin README](src/EngineeringDigest.Admin/README.md)
- [Documentation Index](docs/DOCUMENTATION_INDEX.md)

## Development Workflow

1. Add or update domain behavior in `EngineeringDigest.Domain`.
2. Add commands, abstractions, or DTOs in `EngineeringDigest.Application`.
3. Implement behavior in `EngineeringDigest.Infrastructure`.
4. Expose operator workflows in `EngineeringDigest.Admin` or scheduled behavior in `EngineeringDigest.Worker`.
5. Add or update tests in `tests/EngineeringDigest.Tests`.
6. Update documentation and migrations when behavior or persistence changes.

The code favors explicit commands over a generic mediator. Wolverine discovers handlers and gives the application durable messaging, retries, and PostgreSQL-backed inbox/outbox behavior.

## Environment Variables

Copy `.env.example` to `.env` before Docker runs:

```powershell
Copy-Item .env.example .env
```

Important variables:

| Variable | Description |
| --- | --- |
| `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD` | PostgreSQL database credentials used by Docker Compose. |
| `YOUTUBE_MODE` | `Real` reads configured RSS feeds; `Fake` returns a deterministic local item. |
| `TRANSCRIPT_MODE` | `Real` calls the FastAPI service; `Fake` returns a local transcript string. |
| `LLM_MODE` | `Fake` returns deterministic local outputs; `OpenAiCompatible` calls the configured LLM endpoint. |
| `LLM_BASE_URL`, `LLM_API_KEY`, `LLM_MODEL` | OpenAI-compatible chat completions configuration. Models are never hardcoded. |
| `EMBEDDING_MODE` | `Fake`, `OpenAiCompatible`, or `CloudflareWorkersAi`. |
| `EMBEDDING_MODEL` | Embedding model name from configuration. |
| `EMBEDDING_CLOUDFLARE_ACCOUNT_ID`, `EMBEDDING_CLOUDFLARE_API_TOKEN` | Cloudflare Workers AI settings for direct embedding calls. |
| `TELEGRAM_MODE` | `Fake` returns fake IDs; `Real` posts only when a user manually publishes an approved article. |
| `TELEGRAM_BOT_TOKEN`, `TELEGRAM_CHAT_ID` | Telegram bot and target chat/channel for manual publish. |
| `AZURE_DEVOPS_ENABLE_WORK_ITEM_CREATION` | Defaults to `false`; current Azure DevOps adapter is fake/local-safe. |
| `GOOGLE_CLIENT_ID`, `GOOGLE_CLIENT_SECRET` | Google OAuth client credentials passed to the Admin UI by Docker Compose. For direct .NET runs, use `Authentication__Google__ClientId` and `Authentication__Google__ClientSecret`. |
| `GOOGLE_ADMIN_EMAILS`, `GOOGLE_ALLOWED_DOMAINS`, `GOOGLE_ROLE_ASSIGNMENTS` | First-run Google access bootstrap. After sign-in, manage allowed domains, admin emails, and role assignments from `/settings` where values are stored in PostgreSQL. |
| `RUN_REAL_INTEGRATION_TESTS` | Enables optional network tests. Leave `false` unless you intentionally want real provider calls. |

## Docker Compose Setup

Run the full stack:

```powershell
docker compose up --build
```

Services:

- Admin UI: `http://localhost:8080`
- Transcript service health: `http://localhost:8081/health`
- PostgreSQL: `localhost:5432`
- Optional pgAdmin: `docker compose --profile tools up pgadmin`

Docker starts PostgreSQL, the transcript service, worker, and admin UI. The worker and admin containers use `appsettings.Docker.json` plus environment variables from `.env`.

## Local Development Setup

Start dependencies:

```powershell
docker compose up -d postgres transcript-service
```

Run .NET projects locally:

```powershell
dotnet restore EngineeringDigest.sln
dotnet run --project src/EngineeringDigest.Worker
dotnet run --project src/EngineeringDigest.Admin
```

Local .NET processes use `Host=localhost`; Docker containers use `Host=postgres`.

## Admin Operations

The Admin UI includes operational pages for production maintenance:

- `/channels`: add YouTube sources by channel ID, channel URL, handle URL, custom URL, or RSS feed URL; enable, disable, or soft-delete sources.
- `/logs`: inspect database-backed structured logs with level/source/date/correlation filters and expandable details.
- `/settings`: configure runtime log level, log retention days, scheduled cleanup, Google allowed domains, admin emails, and role assignments.

Serilog writes to console and PostgreSQL `OperationalLogs`. Runtime logging settings are stored in `ApplicationSettings`; both the Admin UI and Worker refresh the minimum log level without restart. The Worker publishes `CleanupOperationalLogs` on the configured interval, defaulting to every 24 hours with 7 days of retention.

Google authentication is the primary Admin UI sign-in path. In Development only, the existing header authentication fallback can still use `X-User-Name` and `X-User-Roles` for local testing.

For the first Docker sign-in, set at least `GOOGLE_ADMIN_EMAILS=you@example.com` in `.env`; otherwise Google can authenticate the user but no Admin role is assigned yet. Google OAuth authorized redirect URI should include `http://localhost:8080/signin-google` for the local Docker Admin UI.

## Build Instructions

```powershell
dotnet build EngineeringDigest.sln
```

If package restore is needed:

```powershell
dotnet restore EngineeringDigest.sln
```

## Test Instructions

Run normal tests:

```powershell
dotnet test EngineeringDigest.sln
```

Real provider tests are guarded by `RUN_REAL_INTEGRATION_TESTS=true`. Those tests may call external LLM and Telegram APIs, so keep the flag disabled unless you intentionally want live integration checks.

For full real E2E validation, `.env` must also provide `TRANSCRIPT_MODE=Real`, `TRANSCRIPT_BASE_URL` if the transcript service is not on `http://localhost:8081`, `LLM_MODE=OpenAiCompatible`, `LLM_BASE_URL`, `LLM_API_KEY`, `LLM_MODEL`, `TELEGRAM_MODE=Real`, `TELEGRAM_BOT_TOKEN`, and `TELEGRAM_CHAT_ID`. Start PostgreSQL and the transcript service before running the real .NET tests:

```powershell
docker compose up -d postgres transcript-service
dotnet test EngineeringDigest.sln --filter Real
```

The Playwright E2E tests load `.env` directly and expect the Admin UI plus PostgreSQL container to be running:

```powershell
docker compose up -d postgres transcript-service admin-ui
npm run test:e2e
```

## Article Generation Flow

```mermaid
sequenceDiagram
    participant W as Worker
    participant B as Wolverine Bus
    participant H as VideoWorkflowHandlers
    participant DB as PostgreSQL
    participant T as Transcript Service
    participant L as LLM
    participant UI as Admin UI
    participant TG as Telegram

    W->>B: DiscoverVideos
    B->>H: Handle DiscoverVideos
    H->>DB: Insert new Video
    H->>B: ExtractTranscript(videoId)
    H->>T: POST /transcripts
    H->>DB: Mark TranscriptReady
    H->>B: ClassifyVideo(videoId)
    H->>L: classification prompt
    H->>DB: Mark Classified or NotRelevant
    H->>B: GenerateArticle(videoId)
    H->>L: article prompt
    H->>DB: Save PendingReview article
    UI->>B: ApproveArticle
    UI->>B: PublishArticle
    H->>TG: sendMessage only after approval
```

Publishing is deliberately manual. A generated article stays in `PendingReview` until a reviewer approves it and a publisher manually publishes it.

## Knowledge Platform Flow

```mermaid
flowchart TD
    Approved[Approved Article] --> Promote[PromoteApprovedArticleToKnowledge]
    Promote --> KA[KnowledgeArticle]
    KA --> Embed[RebuildKnowledgeEmbeddings]
    Embed --> Search[Full-text and semantic search]
    Search --> RAG[RAG answers with internal context]
    KA --> Relations[Related articles]
    KA --> Paths[Learning paths]
    KA --> Digest[Weekly knowledge digest]
```

Approved articles are copied into knowledge entities. Embeddings are stored as PostgreSQL-ready vector literals while the repository keeps a future path open for native vector search.

## Engineering Intelligence Flow

```mermaid
flowchart TD
    Knowledge[Knowledge Articles] --> Impact[Project impact analysis]
    Knowledge --> Trends[Technology trend detection]
    Context[ProjectContext] --> Gaps[Knowledge gap detection]
    Knowledge --> Debt[Technical debt signals]
    Impact --> Review[Manual review]
    Trends --> Review
    Gaps --> Review
    Debt --> Review
    Review --> Backlog[Suggested backlog items]
    Backlog --> FakeAdo[Fake Azure DevOps client]
```

Engineering intelligence is review-first. The current Azure DevOps client returns local fake IDs unless a real adapter is added later.

## Deployment Notes

- Docker Compose is the primary deployment shape for the MVP.
- PostgreSQL data is stored in Docker volumes.
- EF Core migrations run through `DbInitializer` at application startup.
- Wolverine resource setup also runs on startup and creates message storage.
- Use `TELEGRAM_MODE=Fake` until a test channel is confirmed.
- Do not commit `.env`; it may contain LLM, Cloudflare, Telegram, and future Azure DevOps secrets.

## Phase Summary

- Phase 1 MVP: complete. Discovery, transcript extraction, classification, generation, review, manual publish, and admin screens exist.
- Phase 2 production readiness: complete. Durable Wolverine messaging, jobs, logging, metrics, health checks, prompt versions, audit trail, and role policies exist.
- Phase 3 knowledge platform: complete. Approved article promotion, search, RAG, related articles, learning paths, digest, and analytics exist.
- Phase 4 engineering intelligence: implemented. Trend, gap, impact, technical-debt, review, notification, and fake Azure DevOps flows exist.

## Future Roadmap

- Add a real Azure DevOps adapter behind `IAzureDevOpsClient`.
- Replace text-stored vector literals with native PostgreSQL vector indexing when operationally justified.
- Implement PDF export through a rendering service.
- Add browser smoke tests for the Blazor UI.
- Add stronger article validation before approval, including source-grounding checks and Persian quality rules.
- Improve transcript retrieval fallback for videos without English transcripts.

---

# فارسی

<div dir="rtl">

# Engineering Digest

پلتفرم Engineering Digest یک سیستم داخلی مبتنی بر .NET است که کانال‌های فنی YouTube را پایش می‌کند، transcript ویدئوها را استخراج می‌کند، مرتبط بودن آن‌ها را ارزیابی می‌کند، مقاله فنی فارسی تولید می‌کند، و فقط مقاله‌های تأییدشده را به صورت دستی در Telegram منتشر می‌کند.

هدف سیستم صرفاً خلاصه‌سازی ویدئو نیست؛ خروجی باید برای توسعه‌دهندگان حرفه‌ای قابل استفاده، آموزشی، دقیق، و قابل تبدیل به تصمیم مهندسی باشد.

## نمای کلی پروژه

این سیستم محتوای ویدئویی بیرونی را به دانش نوشتاری داخلی تبدیل می‌کند. اجزای اصلی شامل دریافت RSS، استخراج transcript، دسته‌بندی با LLM، تولید مقاله، بازبینی انسانی، انتشار دستی در Telegram، پایگاه دانش قابل جستجو، و لایه Engineering Intelligence هستند.

## هدف کسب‌وکاری

هدف این است که تیم‌های .NET، ASP.NET Core، Blazor، backend، architecture و DevOps بتوانند از ویدئوهای فنی باکیفیت یاد بگیرند، بدون اینکه ویدئو به تنهایی منبع نهایی دانش باشد. مقاله تولیدشده باید مسئله را توضیح دهد، کاربرد عملی ارائه دهد، اشتباهات رایج را نشان دهد، و پیشنهادهای تیمی بدهد.

## نمای معماری

راهکار از مرزبندی Clean Architecture استفاده می‌کند:

- لایه `EngineeringDigest.Domain` شامل entityها، enumهای وضعیت و منطق تغییر وضعیت است.
- لایه `EngineeringDigest.Application` شامل commandها، interfaceها و contractها است.
- لایه `EngineeringDigest.Infrastructure` پیاده‌سازی persistence، handlerها، integrationها، health checkها، observability، knowledge و engineering intelligence را نگه می‌دارد.
- سرویس `EngineeringDigest.Worker` کارهای زمان‌بندی‌شده و پس‌زمینه را اجرا می‌کند.
- پنل `EngineeringDigest.Admin` رابط کاربری مدیریتی Blazor Server است.
- سرویس `transcript-service` یک سرویس Python FastAPI برای دریافت و نرمال‌سازی transcript است.

```mermaid
flowchart LR
    YouTube[YouTube RSS] --> Worker[EngineeringDigest.Worker]
    Worker --> Wolverine[Wolverine commands]
    Wolverine --> Infra[EngineeringDigest.Infrastructure handlers]
    Infra --> Postgres[(PostgreSQL)]
    Infra --> Transcript[FastAPI transcript service]
    Infra --> LLM[OpenAI-compatible LLM]
    Infra --> Embedding[Embedding provider]
    Admin[Blazor Admin UI] --> Postgres
    Admin --> Wolverine
    Admin --> Telegram[Telegram API]
    Infra --> Knowledge[Knowledge platform]
    Knowledge --> Intelligence[Engineering Intelligence]
```

Worker و Admin هر دو از زیرساخت مشترک و PostgreSQL استفاده می‌کنند؛ Wolverine پیام‌ها را به صورت durable در PostgreSQL نگه می‌دارد.

## ساختار Solution

| مسیر | نقش |
| --- | --- |
| `src/EngineeringDigest.Domain` | Entityها، وضعیت‌های workflow، کلاس پایه audit، مدل‌های knowledge و engineering intelligence. |
| `src/EngineeringDigest.Application` | Commandها، interfaceهای integration، recordهای ورودی/خروجی و contractهای سرویس. |
| `src/EngineeringDigest.Infrastructure` | EF Core contextها، migrationها، Wolverine handlerها، clientهای خارجی، سرویس‌های knowledge، health check و observability. |
| `src/EngineeringDigest.Worker` | سرویس پس‌زمینه برای discovery، cleanup، refresh و engineering intelligence. |
| `src/EngineeringDigest.Admin` | پنل مدیریتی برای video، article، prompt، job، audit، knowledge و engineering intelligence. |
| `tests/EngineeringDigest.Tests` | تست‌های xUnit برای workflow، knowledge، embedding، engineering intelligence و integrationهای واقعی اختیاری. |
| `transcript-service` | سرویس FastAPI برای transcript با `youtube-transcript-api`. |
| `docs` | مستندات معماری و عملیاتی. |

## توسعه Workflow

1. رفتار دامنه را در `EngineeringDigest.Domain` اضافه یا اصلاح کنید.
2. Command، interface یا DTO را در `EngineeringDigest.Application` تعریف کنید.
3. پیاده‌سازی را در `EngineeringDigest.Infrastructure` قرار دهید.
4. اگر نیاز به دخالت انسانی است، در `EngineeringDigest.Admin` نمایش دهید؛ اگر زمان‌بندی‌شده است، در `EngineeringDigest.Worker` منتشر کنید.
5. تست‌ها را در `tests/EngineeringDigest.Tests` اضافه یا به‌روزرسانی کنید.
6. در صورت تغییر رفتار، persistence یا تنظیمات، مستندات و migrationها را به‌روزرسانی کنید.

## متغیرهای محیطی

ابتدا `.env.example` را به `.env` کپی کنید:

```powershell
Copy-Item .env.example .env
```

| متغیر | توضیح |
| --- | --- |
| `POSTGRES_DB`، `POSTGRES_USER`، `POSTGRES_PASSWORD` | تنظیمات PostgreSQL در Docker Compose. |
| `YOUTUBE_MODE` | مقدار `Real` از RSS واقعی می‌خواند؛ `Fake` یک آیتم محلی برمی‌گرداند. |
| `TRANSCRIPT_MODE` | مقدار `Real` سرویس FastAPI را صدا می‌زند؛ `Fake` متن محلی برمی‌گرداند. |
| `LLM_MODE` | مقدار `Fake` خروجی قطعی محلی می‌دهد؛ `OpenAiCompatible` endpoint واقعی را صدا می‌زند. |
| `LLM_BASE_URL`، `LLM_API_KEY`، `LLM_MODEL` | تنظیمات chat completions سازگار با OpenAI. مدل‌ها در کد hardcode نشده‌اند. |
| `EMBEDDING_MODE` | یکی از `Fake`، `OpenAiCompatible` یا `CloudflareWorkersAi`. |
| `EMBEDDING_MODEL` | نام مدل embedding از configuration. |
| `EMBEDDING_CLOUDFLARE_ACCOUNT_ID`، `EMBEDDING_CLOUDFLARE_API_TOKEN` | تنظیمات Cloudflare Workers AI برای embedding. |
| `TELEGRAM_MODE` | مقدار `Fake` پیام واقعی نمی‌فرستد؛ `Real` فقط بعد از publish دستی پیام می‌فرستد. |
| `TELEGRAM_BOT_TOKEN`، `TELEGRAM_CHAT_ID` | تنظیمات bot و مقصد Telegram. |
| `AZURE_DEVOPS_ENABLE_WORK_ITEM_CREATION` | به صورت پیش‌فرض `false` است؛ adapter فعلی fake است. |
| `RUN_REAL_INTEGRATION_TESTS` | تست‌های واقعی شبکه را فعال می‌کند. برای توسعه معمولی روی `false` بگذارید. |

## اجرای `Docker Compose`

```powershell
docker compose up --build
```

سرویس‌ها:

- پنل مدیریتی: `http://localhost:8080`
- سلامت transcript service: `http://localhost:8081/health`
- PostgreSQL: `localhost:5432`
- pgAdmin اختیاری: `docker compose --profile tools up pgadmin`

## اجرای محلی

```powershell
docker compose up -d postgres transcript-service
dotnet restore EngineeringDigest.sln
dotnet run --project src/EngineeringDigest.Worker
dotnet run --project src/EngineeringDigest.Admin
```

در اجرای محلی از `Host=localhost` و در `Docker` از `Host=postgres` استفاده می‌شود.

## Build و Test

```powershell
dotnet build EngineeringDigest.sln
dotnet test EngineeringDigest.sln
```

اگر `RUN_REAL_INTEGRATION_TESTS=true` باشد، تست‌ها ممکن است LLM و Telegram واقعی را صدا بزنند. برای توسعه معمولی این مقدار باید `false` بماند.

## جریان تولید مقاله

```mermaid
sequenceDiagram
    participant W as Worker
    participant B as Wolverine Bus
    participant H as VideoWorkflowHandlers
    participant DB as PostgreSQL
    participant T as Transcript Service
    participant L as LLM
    participant UI as Admin UI
    participant TG as Telegram

    W->>B: DiscoverVideos
    B->>H: Handle DiscoverVideos
    H->>DB: Insert new Video
    H->>B: ExtractTranscript(videoId)
    H->>T: POST /transcripts
    H->>DB: Mark TranscriptReady
    H->>B: ClassifyVideo(videoId)
    H->>L: classification prompt
    H->>DB: Mark Classified or NotRelevant
    H->>B: GenerateArticle(videoId)
    H->>L: article prompt
    H->>DB: Save PendingReview article
    UI->>B: ApproveArticle
    UI->>B: PublishArticle
    H->>TG: sendMessage only after approval
```

انتشار کاملاً دستی است. مقاله تولیدشده تا زمانی که یک reviewer آن را تأیید نکند و publisher آن را منتشر نکند، در وضعیت `PendingReview` باقی می‌ماند.

## جریان Knowledge Platform

```mermaid
flowchart TD
    Approved[Approved Article] --> Promote[PromoteApprovedArticleToKnowledge]
    Promote --> KA[KnowledgeArticle]
    KA --> Embed[RebuildKnowledgeEmbeddings]
    Embed --> Search[Full-text and semantic search]
    Search --> RAG[RAG answers with internal context]
    KA --> Relations[Related articles]
    KA --> Paths[Learning paths]
    KA --> Digest[Weekly knowledge digest]
```

مقاله تأییدشده وارد پایگاه دانش می‌شود. Embeddingها فعلاً به صورت vector literal در PostgreSQL ذخیره می‌شوند تا بعداً امکان مهاجرت به جستجوی vector بومی PostgreSQL فراهم باشد.

## جریان Engineering Intelligence

```mermaid
flowchart TD
    Knowledge[Knowledge Articles] --> Impact[Project impact analysis]
    Knowledge --> Trends[Technology trend detection]
    Context[ProjectContext] --> Gaps[Knowledge gap detection]
    Knowledge --> Debt[Technical debt signals]
    Impact --> Review[Manual review]
    Trends --> Review
    Gaps --> Review
    Debt --> Review
    Review --> Backlog[Suggested backlog items]
    Backlog --> FakeAdo[Fake Azure DevOps client]
```

Engineering Intelligence بر اساس بازبینی انسانی طراحی شده است. Adapter فعلی Azure DevOps خروجی fake محلی می‌دهد و work item واقعی نمی‌سازد.

## نکات Deployment

- مسیر اصلی MVP، Docker Compose است.
- داده PostgreSQL در Docker volume ذخیره می‌شود.
- برای Migrationهای EF Core در startup از طریق `DbInitializer` اجرا می‌شوند.
- پلتفرم Wolverine در startup جداول پیام را آماده می‌کند.
- تا قبل از اطمینان از کانال تست، `TELEGRAM_MODE=Fake` نگه دارید.
- فایل `.env` را commit نکنید.

## خلاصه فازها

- **فاز ۱:** کامل. Discovery، transcript، classification، article generation، review، publish دستی و UI وجود دارد.
- **فاز ۲:** کامل. Durable messaging، job tracking، logging، metrics، health check، prompt version، audit و authorization وجود دارد.
- **فاز ۳:** کامل. Knowledge base، search، RAG، related articles، learning paths، digest و analytics وجود دارد.
- **فاز ۴:** پیاده‌سازی شده. Trend، gap، impact، technical debt، review، notification و Azure DevOps fake وجود دارد.

## مسیر آینده

- افزودن adapter واقعی Azure DevOps پشت `IAzureDevOpsClient`.
- جایگزینی vector literalهای متنی با index بومی PostgreSQL در زمان مناسب.
- پیاده‌سازی PDF export با یک rendering service.
- افزودن smoke testهای مرورگر برای Blazor UI.
- تقویت اعتبارسنجی مقاله قبل از تأیید، به‌خصوص بررسی منبع و کیفیت فارسی.
- بهبود fallback برای ویدئوهایی که transcript انگلیسی ندارند.

</div>
