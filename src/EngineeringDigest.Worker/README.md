# English

## EngineeringDigest.Worker

## Project Purpose

`EngineeringDigest.Worker` is the background host. It starts the shared infrastructure, initializes the database, configures Wolverine, and periodically publishes commands that keep the content and intelligence workflows moving.

## Business Purpose

The worker lets Engineering Digest operate without a person clicking "discover" every few minutes. It automatically checks configured channels, starts transcript and article workflows for new videos, runs cleanup, refreshes channel metadata, and generates engineering-intelligence signals on a schedule.

## Technical Responsibilities

- Host a .NET Worker Service.
- Register shared Infrastructure services.
- Run EF Core migrations and seed data through `DbInitializer`.
- Configure Serilog, OpenTelemetry, and Wolverine.
- Publish scheduled commands through `IMessageBus`.
- Keep publication manual by generating articles only up to `PendingReview`.

## Main Dependencies

- `EngineeringDigest.Infrastructure`
- `Microsoft.Extensions.Hosting`
- `WolverineFx`
- `Serilog.AspNetCore`
- `Serilog.Sinks.Console`
- `OpenTelemetry.Extensions.Hosting`
- `OpenTelemetry.Instrumentation.Http`

## Project Structure

| File | Responsibility |
| --- | --- |
| `Program.cs` | Builds the host, registers Infrastructure, configures Wolverine, runs `DbInitializer`, and starts the worker. |
| `Worker.cs` | Background loop that publishes scheduled commands. |
| `appsettings.json` | Default local configuration including connection string, provider modes, and seed channels. |
| `appsettings.Development.json` | Local development overrides. |
| `appsettings.Docker.json` | Docker-specific overrides such as `Host=postgres` and transcript service host. |
| `Dockerfile` | Container build for the worker. |

## Key Classes

- `Worker`: a `BackgroundService` that publishes `DiscoverVideos` every loop, hourly cleanup commands, 12-hour channel metadata refresh commands, and daily engineering-intelligence commands.
- `Program`: configures DI, Serilog, OpenTelemetry, Wolverine, resource setup, and database initialization.

## Key Interfaces

- `IMessageBus`: Wolverine bus used to publish commands.
- Infrastructure services registered through `AddEngineeringDigestInfrastructure`.
- `DbInitializer`: applies migrations and seed data before the host starts processing.

## Processing Flow

```mermaid
flowchart TD
    Start[Worker host starts] --> Init[DbInitializer applies migrations and seeds]
    Init --> Loop[Worker.ExecuteAsync loop]
    Loop --> Discover[Publish DiscoverVideos]
    Loop --> Cleanup{One hour elapsed?}
    Cleanup -- yes --> CleanupCmd[Cleanup jobs and failed transient records]
    Loop --> Metadata{12 hours elapsed?}
    Metadata -- yes --> Refresh[RefreshChannelMetadata]
    Loop --> Intel{One day elapsed?}
    Intel -- yes --> Intelligence[Trend, gap, debt, weekly report commands]
    Loop --> Delay[Delay 15 minutes]
    Delay --> Loop
```

The first discovery happens immediately when the worker loop starts. Later iterations wait 15 minutes.

## Example Scenarios

- Add a channel to `Seed:Channels`; on startup `DbInitializer` inserts it if the `YouTubeChannelId` does not already exist.
- Set `YouTube:Mode=Real`; `DiscoverVideos` reads the real RSS feed.
- Set `Transcript:Mode=Real`; transcript extraction uses the FastAPI service.
- Set `Llm:Mode=OpenAiCompatible`; classification and generation call the configured model.
- Keep `Telegram:Mode=Fake` or `Real`; the worker still never auto-publishes articles.

## Configuration

Important settings:

| Section | Purpose |
| --- | --- |
| `ConnectionStrings:DefaultConnection` | PostgreSQL and Wolverine persistence. |
| `Seed:Channels` | Channels inserted by `DbInitializer`. |
| `YouTube:Mode` | Real or fake RSS discovery. |
| `Transcript:*` | Transcript provider mode and base URL. |
| `Llm:*` | LLM provider mode, base URL, API key, and model. |
| `Embedding:*` | Embedding provider mode and model. |
| `Telegram:*` | Used by publish handlers when the admin UI publishes manually. |
| `AzureDevOps:*` | Engineering-intelligence future/fake work item settings. |

Docker Compose overrides many values through environment variables from `.env`.

## Extension Points

- Add a scheduled task by adding a command in Application, a handler in Infrastructure, and publish timing in `Worker`.
- Keep loop work lightweight; heavy work belongs in Wolverine handlers.
- Add jitter or distributed scheduling if multiple worker replicas are introduced.
- Add cancellation tokens to any new asynchronous work.

## Testing

Run tests:

```powershell
dotnet test EngineeringDigest.sln
```

Run the worker locally with dependencies:

```powershell
docker compose up -d postgres transcript-service
dotnet run --project src/EngineeringDigest.Worker
```

Run with Docker:

```powershell
docker compose up --build worker
```

## Troubleshooting

- If no videos appear, check `Seed:Channels`, `YouTube:Mode`, RSS URL, and worker logs.
- If startup fails, check PostgreSQL credentials and whether migrations can run.
- If discovery runs but no article appears, inspect Jobs in Admin and logs for transcript or LLM failures.
- If using Docker, remember that the worker uses `Host=postgres`, not `Host=localhost`.

## Relationship To Other Projects

- References `EngineeringDigest.Infrastructure`.
- Publishes Application commands through Wolverine.
- Persists Domain entities indirectly through Infrastructure handlers.
- Complements `EngineeringDigest.Admin`; the worker automates background processing, while Admin handles manual review and publishing.

## Recommended Improvements

- Move schedules into typed options instead of hardcoded intervals.
- Add leader-election or singleton scheduling before scaling to multiple replicas.
- Add explicit metrics for each scheduled publication.
- Add a manual "discover now" admin command if operators need immediate discovery without restarting.

---

# فارسی

<div dir="rtl">

## EngineeringDigest.Worker

## هدف پروژه

پروژه `EngineeringDigest.Worker` host پس‌زمینه سیستم است. این سرویس زیرساخت مشترک را راه‌اندازی می‌کند، database را initialize می‌کند، Wolverine را پیکربندی می‌کند و commandهای زمان‌بندی‌شده را منتشر می‌کند.

## هدف کسب‌وکاری

این سرویس باعث می‌شود سیستم بدون کلیک دستی برای discovery کار کند. کانال‌های تنظیم‌شده را بررسی می‌کند، workflow transcript و article را برای ویدئوهای جدید شروع می‌کند، cleanup انجام می‌دهد، metadata کانال را refresh می‌کند و سیگنال‌های engineering intelligence را به صورت دوره‌ای تولید می‌کند.

## مسئولیت‌های فنی

- اجرای .NET Worker Service.
- ثبت سرویس‌های مشترک Infrastructure.
- اجرای migration و seed از طریق `DbInitializer`.
- پیکربندی Serilog، OpenTelemetry و Wolverine.
- انتشار commandهای زمان‌بندی‌شده با `IMessageBus`.
- حفظ publish دستی؛ این سرویس فقط article را تا `PendingReview` جلو می‌برد.

## وابستگی‌های اصلی

- `EngineeringDigest.Infrastructure`
- `Microsoft.Extensions.Hosting`
- `WolverineFx`
- `Serilog.AspNetCore`
- `Serilog.Sinks.Console`
- `OpenTelemetry.Extensions.Hosting`
- `OpenTelemetry.Instrumentation.Http`

## ساختار پروژه

| فایل | مسئولیت |
| --- | --- |
| `Program.cs` | ساخت host، ثبت Infrastructure، پیکربندی Wolverine، اجرای `DbInitializer` و شروع worker. |
| `Worker.cs` | loop پس‌زمینه برای انتشار commandهای زمان‌بندی‌شده. |
| `appsettings.json` | تنظیمات محلی پیش‌فرض شامل connection string، provider mode و seed channel. |
| `appsettings.Development.json` | overrideهای توسعه محلی. |
| `appsettings.Docker.json` | overrideهای Docker مثل `Host=postgres` و آدرس transcript service. |
| `Dockerfile` | ساخت container مربوط به worker. |

## کلاس‌های کلیدی

- کلاس `Worker`: یک BackgroundService که commandهای `DiscoverVideos`، cleanup، refresh metadata و engineering intelligence را منتشر می‌کند.
- کلاس `Program`: DI، Serilog، OpenTelemetry، Wolverine، resource setup و database initialization را پیکربندی می‌کند.

## Interfaceهای کلیدی

- اینترفیس `IMessageBus`: bus مربوط به Wolverine برای انتشار commandها.
- سرویس‌های Infrastructure که با `AddEngineeringDigestInfrastructure` ثبت می‌شوند.
- کلاس `DbInitializer`: migration و seed را قبل از شروع پردازش اجرا می‌کند.

## جریان پردازش

```mermaid
flowchart TD
    Start[Worker host starts] --> Init[DbInitializer applies migrations and seeds]
    Init --> Loop[Worker.ExecuteAsync loop]
    Loop --> Discover[Publish DiscoverVideos]
    Loop --> Cleanup{One hour elapsed?}
    Cleanup -- yes --> CleanupCmd[Cleanup jobs and failed transient records]
    Loop --> Metadata{12 hours elapsed?}
    Metadata -- yes --> Refresh[RefreshChannelMetadata]
    Loop --> Intel{One day elapsed?}
    Intel -- yes --> Intelligence[Trend, gap, debt, weekly report commands]
    Loop --> Delay[Delay 15 minutes]
    Delay --> Loop
```

اولین discovery بلافاصله بعد از شروع loop انجام می‌شود و تکرارهای بعدی هر ۱۵ دقیقه اجرا می‌شوند.

## سناریوهای نمونه

- اگر کانالی به `Seed:Channels` اضافه شود، در startup توسط `DbInitializer` ثبت می‌شود.
- با `YouTube:Mode=Real`، RSS واقعی خوانده می‌شود.
- با `Transcript:Mode=Real`، سرویس FastAPI صدا زده می‌شود.
- با `Llm:Mode=OpenAiCompatible`، مدل تنظیم‌شده استفاده می‌شود.
- حتی اگر `Telegram:Mode=Real` باشد، این سرویس هیچ‌گاه auto publish انجام نمی‌دهد.

## Configuration

| بخش | هدف |
| --- | --- |
| `ConnectionStrings:DefaultConnection` | persistence برای PostgreSQL و Wolverine. |
| `Seed:Channels` | channelهایی که seed می‌شوند. |
| `YouTube:Mode` | discovery واقعی یا fake. |
| `Transcript:*` | mode و BaseUrl سرویس transcript. |
| `Llm:*` | mode، BaseUrl، API key و model مربوط به LLM. |
| `Embedding:*` | mode و model مربوط به embedding. |
| `Telegram:*` | هنگام publish دستی توسط Admin استفاده می‌شود. |
| `AzureDevOps:*` | تنظیمات آینده یا fake مربوط به work item. |

بسیاری از این مقادیر توسط Docker Compose از فایل `.env` override می‌شوند.

## نقاط توسعه

- برای task زمان‌بندی‌شده جدید، یک command در Application، یک handler در Infrastructure و زمان‌بندی در Worker اضافه کنید.
- کار سنگین را در loop انجام ندهید؛ کار سنگین باید در handlerهای Wolverine باشد.
- قبل از اجرای چند replica، leader election یا زمان‌بندی singleton اضافه کنید.
- برای کارهای async جدید از cancellation token استفاده کنید.

## تست

```powershell
dotnet test EngineeringDigest.sln
```

اجرای محلی:

```powershell
docker compose up -d postgres transcript-service
dotnet run --project src/EngineeringDigest.Worker
```

اجرای `Docker`:

```powershell
docker compose up --build worker
```

## عیب‌یابی

- اگر ویدئوها ظاهر نمی‌شوند، مقادیر `Seed:Channels`، `YouTube:Mode`، RSS URL و logهای Worker را بررسی کنید.
- اگر startup خطا دارد، credentialهای PostgreSQL و وضعیت migration را بررسی کنید.
- اگر discovery انجام می‌شود ولی article ساخته نمی‌شود، بخش Jobs در Admin و logها را برای خطای transcript یا LLM بررسی کنید.
- در Docker از `Host=postgres` استفاده می‌شود، نه `Host=localhost`.

## ارتباط با پروژه‌های دیگر

- به `EngineeringDigest.Infrastructure` وابسته است.
- commandهای Application را با Wolverine منتشر می‌کند.
- entityهای Domain را به صورت غیرمستقیم از طریق handlerهای Infrastructure persist می‌کند.
- مکمل `EngineeringDigest.Admin` است؛ Worker پردازش پس‌زمینه را انجام می‌دهد و Admin کنترل review و publish دستی را.

## بهبودهای پیشنهادی

- زمان‌بندی‌ها به typed options منتقل شوند.
- قبل از scale به چند replica، singleton scheduling اضافه شود.
- برای هر command زمان‌بندی‌شده یک metric اضافه شود.
- دکمه «discover now» در Admin اضافه شود تا اپراتورها بدون restart بتوانند discovery را فوری اجرا کنند.

</div>
