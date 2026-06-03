# English

## EngineeringDigest.Admin

## Project Purpose

`EngineeringDigest.Admin` is the Blazor Server operations UI for Engineering Digest. It lets internal users inspect videos, manage YouTube channels, review generated articles, approve or reject content, manually publish to Telegram, manage prompts, inspect jobs, logs, settings, and audit records, search knowledge, ask RAG questions, and review engineering-intelligence outputs.

## Business Purpose

The admin UI is the human control point. The system can automate discovery and drafting, but humans decide whether generated Persian content is acceptable and whether it should be published. This protects the platform from hallucinations, low-quality articles, and accidental Telegram publication.

## Technical Responsibilities

- Host a Blazor Server application.
- Register shared Infrastructure services and Wolverine.
- Run migrations and seed data through `DbInitializer`.
- Expose health and readiness endpoints.
- Provide role-based UI actions for readers, reviewers, publishers, and administrators.
- Publish workflow commands through Wolverine from UI actions.
- Provide lightweight knowledge APIs for search, article details, related articles, RAG, and export.
- Manage database-backed operational logs, runtime log level, log retention, YouTube sources, and Google access settings.

## Main Dependencies

- `EngineeringDigest.Infrastructure`
- `WolverineFx`
- `Serilog.AspNetCore`
- `Serilog.Sinks.Console`
- `Microsoft.AspNetCore.Authentication.Google`
- `OpenTelemetry.Extensions.Hosting`
- `OpenTelemetry.Instrumentation.Http`
- `OpenTelemetry.Instrumentation.AspNetCore`
- ASP.NET Core and Blazor Server from the .NET SDK.

## Project Structure

| Path | Responsibility |
| --- | --- |
| `Program.cs` | Configures Blazor, authentication, authorization, Infrastructure, Wolverine, health endpoints, knowledge APIs, and database initialization. |
| `Security/HeaderRoleAuthenticationHandler.cs` | Development-only header-based authentication fallback. |
| `Security/GoogleRoleClaimsTransformation.cs` | Maps allowed Google users to roles from database-backed settings. |
| `Components/Layout/MainLayout.razor` | Vercel-style app shell with responsive sidebar navigation and command/search bar. |
| `Components/Shared/*` | Reusable design system primitives: page headers, stat cards, status badges, data tables, toolbars, state panels, action groups, and toast host. |
| `Components/Pages/Videos.razor` | Lists videos, allows transcript extraction, shows transcript/failure details, and supports administrator soft removal. |
| `Components/Pages/Channels.razor` | YouTube source management with URL/ID normalization, enable/disable, and soft removal. |
| `Components/Pages/Articles.razor` | Shows generated articles, quality scores, versions, preview, approval, rejection, regeneration, manual Telegram publish, and administrator soft removal. |
| `Components/Pages/Logs.razor` | Database-backed operational log search, expandable details, and manual cleanup. |
| `Components/Pages/Settings.razor` | Runtime logging and Google access settings stored in PostgreSQL. |
| `Components/Pages/Prompts.razor` | Prompt template management and activation. |
| `Components/Pages/Jobs.razor` | Processing job visibility and administrator soft removal for completed jobs. |
| `Components/Pages/Audit.razor` | Audit trail visibility. |
| `Components/Pages/Knowledge/*` | Search, article details, RAG ask, learning paths, and analytics. |
| `Components/Pages/EngineeringIntelligence/*` | Dashboard and manual review screens for insights and backlog suggestions. |

## Key Classes

- `Program`: central web host composition.
- `GoogleRoleClaimsTransformation`: maps authenticated Google accounts to Reader, Reviewer, Publisher, or Administrator based on `ApplicationSettings`.
- `HeaderRoleAuthenticationHandler`: development-only fallback that builds a user from `X-User-Name` and `X-User-Roles` headers.
- Razor pages: contain thin UI logic and publish commands or query EF Core read models directly.

## Key Interfaces

The UI consumes these services through DI:

- `IMessageBus`: publishes workflow and review commands.
- `ITelegramPublisher`: creates publication previews.
- `IKnowledgeService` and `IRagService`: support knowledge search and question answering.
- `EngineeringDigestDbContext` and `KnowledgeDbContext`: provide read models for UI pages.

## Processing Flow

```mermaid
flowchart TD
    User[Internal user] --> UI[Blazor page]
    UI --> Read[EF Core read query]
    UI --> Command[Publish Wolverine command]
    Command --> Handler[Infrastructure handler]
    Handler --> DB[(PostgreSQL)]
    Handler --> Telegram[Telegram only after manual publish]
    UI --> Preview[Telegram preview before publish]
```

The UI reads current state from PostgreSQL and uses commands for state-changing operations.

## Example Scenarios

- Reviewer opens `/articles`, previews Markdown and Telegram formatting, then clicks `Approve`.
- Publisher clicks `Publish to Telegram` only after the article status is `Approved`.
- Administrator opens `/prompts`, creates a new version, edits it, and activates it.
- Reader searches `/knowledge` and asks a RAG question against internal knowledge.
- Reviewer opens Engineering Intelligence Review and approves or rejects insights and backlog suggestions.

## Configuration

Important settings:

| Section | Purpose |
| --- | --- |
| `ConnectionStrings:DefaultConnection` | PostgreSQL and Wolverine storage. |
| `Authentication:Google:ClientId`, `Authentication:Google:ClientSecret` | Google OAuth credentials. |
| `Authentication:Google:AdminEmails`, `Authentication:Google:AllowedDomains`, `Authentication:Google:RoleAssignments` | First-run Google access bootstrap. `/settings` stores managed values in PostgreSQL after sign-in. |
| `Security:DefaultRoles` | Development-only default roles for header authentication if no role header is sent. |
| `Transcript:*`, `Llm:*`, `Embedding:*`, `Telegram:*`, `AzureDevOps:*` | Passed to shared Infrastructure services. |
| `ASPNETCORE_URLS` | In Docker, set to `http://+:8080`. |

Headers for local/internal role simulation:

```text
X-User-Name: reviewer@example.com
X-User-Roles: Reviewer,Publisher
```

Header authentication is registered only in Development. Production uses Google cookie authentication and role settings stored in the database.

For first-run Docker login, set `GOOGLE_ADMIN_EMAILS=you@example.com` in `.env` so the first Google user receives Administrator, Reviewer, and Publisher roles. The local Docker Google OAuth redirect URI is `http://localhost:8080/signin-google`.

## Extension Points

- Add a page when there is a clear human workflow.
- Use commands for state changes instead of mutating workflow state directly in Razor pages.
- Keep read queries simple and explicit; if the same query grows, move it behind an application service.
- Add authorization policies before exposing new review, publish, or admin actions.

## Testing

Run tests:

```powershell
dotnet test EngineeringDigest.sln
```

Run locally:

```powershell
docker compose up -d postgres transcript-service
dotnet run --project src/EngineeringDigest.Admin
```

Run with Docker:

```powershell
docker compose up --build admin-ui
```

Open `http://localhost:8080` when using Docker Compose.

## Troubleshooting

- If the UI cannot start, check the PostgreSQL connection string and migrations.
- If buttons do not appear, check roles and authorization policies.
- If `/health` is degraded, inspect PostgreSQL, transcript, and LLM provider configuration.
- If publishing fails, confirm the article is `Approved`, `Telegram:Mode=Real`, bot token is valid, and the bot can post to the chat/channel.
- If knowledge pages are empty, approve articles first or run knowledge rebuild commands from supported UI/actions.

## Relationship To Other Projects

- References `EngineeringDigest.Infrastructure`.
- Uses Application commands and interfaces through Infrastructure registration.
- Reads Domain entities through EF Core DbContexts.
- Complements `EngineeringDigest.Worker`: worker automates background creation, admin controls review and publish.

## Recommended Improvements

- Replace header-based authentication with the organization identity provider for production.
- Add browser smoke tests for the critical article review and publish workflow.
- Add optimistic UI feedback for long-running command publication.
- Add pagination and filters to pages that can grow large.
- Add a "discover now" operation for operators.

---

# فارسی

<div dir="rtl">

## EngineeringDigest.Admin

## هدف پروژه

پنل `EngineeringDigest.Admin` رابط کاربری عملیاتی Blazor Server برای Engineering Digest است. کاربران داخلی می‌توانند ویدئوها را ببینند، articleهای تولیدشده را بازبینی کنند، محتوا را تأیید یا رد کنند، به صورت دستی در Telegram منتشر کنند، promptها را مدیریت کنند، jobها و audit را ببینند، در knowledge جستجو کنند، سؤال RAG بپرسند و خروجی engineering intelligence را بازبینی کنند.

## هدف کسب‌وکاری

این پنل نقطه کنترل انسانی سیستم است. discovery و draft می‌تواند خودکار باشد، اما انسان تصمیم می‌گیرد که مقاله فارسی قابل قبول است یا نه و آیا باید منتشر شود. این طراحی جلوی hallucination، کیفیت پایین و انتشار تصادفی در Telegram را می‌گیرد.

## مسئولیت‌های فنی

- اجرای Blazor Server.
- ثبت Infrastructure مشترک و Wolverine.
- اجرای migration و seed با `DbInitializer`.
- ارائه endpointهای health و readiness.
- ارائه UI با نقش‌های Reader، Reviewer، Publisher و Administrator.
- انتشار commandهای workflow از UI با Wolverine.
- ارائه APIهای سبک knowledge برای search، article، related، RAG و export.

## وابستگی‌های اصلی

- `EngineeringDigest.Infrastructure`
- `WolverineFx`
- `Serilog.AspNetCore`
- `Serilog.Sinks.Console`
- `OpenTelemetry.Extensions.Hosting`
- `OpenTelemetry.Instrumentation.Http`
- `OpenTelemetry.Instrumentation.AspNetCore`
- ASP.NET Core و Blazor Server از .NET SDK.

## ساختار پروژه

| مسیر | مسئولیت |
| --- | --- |
| `Program.cs` | پیکربندی Blazor، authentication، authorization، Infrastructure، Wolverine، health، APIهای knowledge و database initialization. |
| `Security/HeaderRoleAuthenticationHandler.cs` | authentication داخلی مبتنی بر header؛ در نبود header نقش، پیش‌فرض Administrator است. |
| `Components/Layout/MainLayout.razor` | App shell به سبک Vercel با sidebar واکنش‌گرا و command/search bar. |
| `Components/Shared/*` | primitiveهای reusable طراحی: page header، stat card، status badge، data table، toolbar، state panel، action group و toast host. |
| `Components/Pages/Videos.razor` | نمایش ویدئوها، extract transcript، جزئیات transcript/failure و soft remove برای Administrator. |
| `Components/Pages/Articles.razor` | نمایش article، quality، version، preview، approve، reject، regenerate، publish دستی و soft remove برای Administrator. |
| `Components/Pages/Prompts.razor` | مدیریت و فعال‌سازی prompt template. |
| `Components/Pages/Jobs.razor` | مشاهده jobهای پردازشی و soft remove برای jobهای کامل‌شده توسط Administrator. |
| `Components/Pages/Audit.razor` | مشاهده audit trail. |
| `Components/Pages/Knowledge/*` | search، article detail، RAG ask، learning path و analytics. |
| `Components/Pages/EngineeringIntelligence/*` | dashboard و review برای insight و backlog suggestion. |

## کلاس‌های کلیدی

- کلاس `Program`: ترکیب اصلی web host.
- کلاس `HeaderRoleAuthenticationHandler`: کاربر را از headerهای `X-User-Name` و `X-User-Roles` می‌سازد.
- صفحات Razor: منطق UI سبک دارند و command منتشر می‌کنند یا read model را با EF Core می‌خوانند.

## Interfaceهای کلیدی

این پنل سرویس‌های زیر را از DI مصرف می‌کند:

- اینترفیس `IMessageBus`: انتشار commandهای workflow و review.
- اینترفیس `ITelegramPublisher`: ساخت preview انتشار Telegram.
- اینترفیس‌های `IKnowledgeService` و `IRagService`: search و پاسخ RAG.
- contextهای `EngineeringDigestDbContext` و `KnowledgeDbContext`: read model برای صفحه‌ها.

## جریان پردازش

```mermaid
flowchart TD
    User[Internal user] --> UI[Blazor page]
    UI --> Read[EF Core read query]
    UI --> Command[Publish Wolverine command]
    Command --> Handler[Infrastructure handler]
    Handler --> DB[(PostgreSQL)]
    Handler --> Telegram[Telegram only after manual publish]
    UI --> Preview[Telegram preview before publish]
```

این پنل وضعیت فعلی را از PostgreSQL می‌خواند و برای عملیات تغییر وضعیت، command منتشر می‌کند.

## سناریوهای نمونه

- کاربر Reviewer وارد `/articles` می‌شود، markdown و Telegram preview را بررسی می‌کند و approve می‌زند.
- کاربر Publisher فقط بعد از رسیدن به وضعیت approved روی «Publish to Telegram» کلیک می‌کند.
- کاربر Administrator در `/prompts` نسخه جدید prompt می‌سازد و فعال می‌کند.
- کاربر Reader در `/knowledge` جستجو می‌کند و سؤال RAG می‌پرسد.
- کاربر Reviewer در بخش engineering intelligence review، insightها و backlog suggestionها را تأیید یا رد می‌کند.

## Configuration

| بخش | هدف |
| --- | --- |
| `ConnectionStrings:DefaultConnection` | PostgreSQL و Wolverine storage. |
| `Security:DefaultRoles` | نقش‌های پیش‌فرض در نبود header. |
| `Transcript:*`، `Llm:*`، `Embedding:*`، `Telegram:*`، `AzureDevOps:*` | تنظیمات سرویس‌های Infrastructure. |
| `ASPNETCORE_URLS` | در Docker مقدار `http://+:8080`. |

نمونه headerها برای شبیه‌سازی نقش در محیط محلی:

```text
X-User-Name: reviewer@example.com
X-User-Roles: Reviewer,Publisher
```

در نبود header، handler محلی کاربر را Administrator فرض می‌کند. این برای توسعه مناسب است، اما در production باید با identity provider سازمانی جایگزین یا محدود شود.

## نقاط توسعه

- صفحه جدید را فقط برای workflow انسانی مشخص اضافه کنید.
- برای تغییر وضعیت از command استفاده کنید و state را مستقیم در صفحات Razor تغییر ندهید.
- queryهای read را ساده نگه دارید؛ اگر بزرگ شدند، به یک سرویس منتقل کنید.
- قبل از actionهای review، publish یا admin، policy مناسب اضافه کنید.

## تست

```powershell
dotnet test EngineeringDigest.sln
```

اجرای محلی:

```powershell
docker compose up -d postgres transcript-service
dotnet run --project src/EngineeringDigest.Admin
```

اجرای `Docker`:

```powershell
docker compose up --build admin-ui
```

در `Docker Compose` آدرس `http://localhost:8080` را باز کنید.

## عیب‌یابی

- اگر UI بالا نمی‌آید، connection string و وضعیت migration را بررسی کنید.
- اگر دکمه‌ها دیده نمی‌شوند، نقش و policy را بررسی کنید.
- اگر `/health` به حالت degraded رفته، تنظیمات PostgreSQL، transcript و LLM را بررسی کنید.
- اگر publish خطا دارد، مطمئن شوید article در وضعیت approved است، `Telegram:Mode=Real` باشد و bot اجازه ارسال به chat یا channel را داشته باشد.
- اگر بخش knowledge خالی است، ابتدا article تأیید کنید یا commandهای rebuild مربوطه را اجرا کنید.

## ارتباط با پروژه‌های دیگر

- به `EngineeringDigest.Infrastructure` وابسته است.
- commandها و interfaceهای Application را از طریق Infrastructure استفاده می‌کند.
- entityهای Domain را از طریق EF Core می‌خواند.
- مکمل `EngineeringDigest.Worker` است؛ Worker پردازش خودکار را انجام می‌دهد و Admin کنترل review و publish را.

## بهبودهای پیشنهادی

- authentication مبتنی بر header با identity provider سازمانی جایگزین شود.
- تست browser برای review و publish اضافه شود.
- برای commandهای طولانی، بازخورد UI بهتری اضافه شود.
- pagination و filter برای صفحه‌های بزرگ اضافه شود.
- عملیات «discover now» برای اپراتورها اضافه شود.

</div>
