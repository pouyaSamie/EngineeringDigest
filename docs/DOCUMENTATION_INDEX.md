# Documentation Index

This index lists the main Engineering Digest documentation files and how each project fits into the solution.

## English

| Project | Purpose | README location | Related projects |
| --- | --- | --- | --- |
| Root solution | Explains the whole platform, architecture, setup, environment variables, Docker, local development, phases, and roadmap. | [README.md](../README.md) | All projects |
| `EngineeringDigest.Domain` | Contains business entities, workflow states, audit fields, knowledge entities, and engineering-intelligence entities. | [src/EngineeringDigest.Domain/README.md](../src/EngineeringDigest.Domain/README.md) | Application, Infrastructure, Tests |
| `EngineeringDigest.Application` | Defines commands, service abstractions, and DTO contracts without infrastructure dependencies. | [src/EngineeringDigest.Application/README.md](../src/EngineeringDigest.Application/README.md) | Domain, Infrastructure, Worker, Admin |
| `EngineeringDigest.Infrastructure` | Implements EF Core persistence, Wolverine handlers, provider clients, knowledge services, engineering intelligence, health checks, and observability. | [src/EngineeringDigest.Infrastructure/README.md](../src/EngineeringDigest.Infrastructure/README.md) | Domain, Application, Worker, Admin, Tests |
| `EngineeringDigest.Worker` | Runs scheduled background discovery, cleanup, channel refresh, and engineering-intelligence command publication. | [src/EngineeringDigest.Worker/README.md](../src/EngineeringDigest.Worker/README.md) | Infrastructure, Application, Domain |
| `EngineeringDigest.Admin` | Provides the Blazor Server UI for review, manual publish, prompt management, jobs, audit, knowledge, and engineering intelligence. | [src/EngineeringDigest.Admin/README.md](../src/EngineeringDigest.Admin/README.md) | Infrastructure, Application, Domain |
| `EngineeringDigest.Tests` | Contains xUnit tests for workflow, knowledge, embeddings, engineering intelligence, and optional real integrations. | Not currently required by the `/src` README task. | Domain, Application, Infrastructure |
| `transcript-service` | Python FastAPI service that retrieves and normalizes YouTube transcripts. | Covered by root README and existing source files. | Infrastructure transcript client, Docker Compose |

## Reading Order For New Developers

1. Start with the root [README.md](../README.md) to understand the complete system.
2. Read [Domain README](../src/EngineeringDigest.Domain/README.md) to understand workflow state and business rules.
3. Read [Application README](../src/EngineeringDigest.Application/README.md) to understand commands and interfaces.
4. Read [Infrastructure README](../src/EngineeringDigest.Infrastructure/README.md) to understand real behavior and integrations.
5. Read [Worker README](../src/EngineeringDigest.Worker/README.md) if you are changing scheduling or discovery.
6. Read [Admin README](../src/EngineeringDigest.Admin/README.md) if you are changing review, publish, or operator workflows.

## Architecture Map

```mermaid
flowchart TD
    Root[Root README] --> Domain[Domain README]
    Root --> Application[Application README]
    Root --> Infrastructure[Infrastructure README]
    Root --> Worker[Worker README]
    Root --> Admin[Admin README]
    Domain --> Application
    Application --> Infrastructure
    Infrastructure --> Worker
    Infrastructure --> Admin
    Infrastructure --> Tests[Tests]
    Infrastructure --> Transcript[Transcript Service]
```

The documentation mirrors the code dependency direction: Domain is the center, Application defines use cases and contracts, Infrastructure implements behavior, and Worker/Admin host the workflows.

---

# فارسی

<div dir="rtl">

# فهرست مستندات

این فایل مستندات اصلی `Engineering Digest` را فهرست می‌کند و نشان می‌دهد هر پروژه چه نقشی در `Solution` دارد.

## جدول مستندات

| پروژه | هدف | محل `README` | پروژه‌های مرتبط |
| --- | --- | --- | --- |
| مورد `Root` `solution` | توضیح کل پلتفرم، معماری، راه‌اندازی، `Environment Variable` ها، `Docker`، توسعه محلی، فازها و `Roadmap`. | [README.md](../README.md) | همه پروژه‌ها |
| مورد `EngineeringDigest.Domain` | نگهداری `Entity` های کسب‌وکار، وضعیت‌های `Workflow`، `Audit`، `Entity` های `Knowledge` و `Engineering Intelligence`. | [src/EngineeringDigest.Domain/README.md](../src/EngineeringDigest.Domain/README.md) | `Application`، `Infrastructure`، `Tests` |
| مورد `EngineeringDigest.Application` | تعریف `Command` ها، `Interface` های سرویس و `DTO` ها بدون وابستگی به `Infrastructure`. | [src/EngineeringDigest.Application/README.md](../src/EngineeringDigest.Application/README.md) | `Domain`، `Infrastructure`، `Worker`، `Admin` |
| مورد `EngineeringDigest.Infrastructure` | پیاده‌سازی `EF Core`، `Handler` های `Wolverine`، `Client` های `Provider`، `Knowledge`، `Engineering Intelligence`، `Health Check` و `Observability`. | [src/EngineeringDigest.Infrastructure/README.md](../src/EngineeringDigest.Infrastructure/README.md) | `Domain`، `Application`، `Worker`، `Admin`، `Tests` |
| مورد `EngineeringDigest.Worker` | اجرای `Discovery`، `Cleanup`، `Refresh` کانال و انتشار `Command` های `Engineering Intelligence` در پس‌زمینه. | [src/EngineeringDigest.Worker/README.md](../src/EngineeringDigest.Worker/README.md) | `Infrastructure`، `Application`، `Domain` |
| مورد `EngineeringDigest.Admin` | `UI` مبتنی بر `Blazor Server` برای `Review`، `Publish` دستی، `Prompt`، `Job`، `Audit`، `Knowledge` و `Engineering Intelligence`. | [src/EngineeringDigest.Admin/README.md](../src/EngineeringDigest.Admin/README.md) | `Infrastructure`، `Application`، `Domain` |
| مورد `EngineeringDigest.Tests` | تست‌های `xUnit` برای `Workflow`، `Knowledge`، `Embedding`، `Engineering Intelligence` و `Integration` واقعی اختیاری. | برای نیاز فعلی که فقط `/src` را پوشش می‌دهد `README` جدا لازم نیست. | `Domain`، `Application`، `Infrastructure` |
| مورد `transcript-service` | سرویس `Python` `FastAPI` برای دریافت و نرمال‌سازی `Transcript` ویدئوهای `YouTube`. | در `README` ریشه و `Source` `Code` پوشش داده شده است. | `Transcript` `Client` در `Infrastructure` و `Docker Compose` |

## ترتیب پیشنهادی مطالعه برای توسعه‌دهنده جدید

1. از [README.md](../README.md) ریشه شروع کنید تا تصویر کل سیستم را ببینید.
2. مورد [Domain README](../src/EngineeringDigest.Domain/README.md) را بخوانید تا وضعیت‌ها و قوانین کسب‌وکار را بفهمید.
3. مورد [Application README](../src/EngineeringDigest.Application/README.md) را بخوانید تا `Command` ها و `Interface` ها را بشناسید.
4. مورد [Infrastructure README](../src/EngineeringDigest.Infrastructure/README.md) را بخوانید تا رفتار واقعی و `Integration` ها روشن شود.
5. اگر زمان‌بندی یا `Discovery` را تغییر می‌دهید، [Worker README](../src/EngineeringDigest.Worker/README.md) را بخوانید.
6. اگر `Review`، `Publish` یا `Workflow` های اپراتوری را تغییر می‌دهید، [Admin README](../src/EngineeringDigest.Admin/README.md) را بخوانید.

## نقشه معماری مستندات

```mermaid
flowchart TD
    Root[Root README] --> Domain[Domain README]
    Root --> Application[Application README]
    Root --> Infrastructure[Infrastructure README]
    Root --> Worker[Worker README]
    Root --> Admin[Admin README]
    Domain --> Application
    Application --> Infrastructure
    Infrastructure --> Worker
    Infrastructure --> Admin
    Infrastructure --> Tests[Tests]
    Infrastructure --> Transcript[Transcript Service]
```

این نقشه جهت وابستگی کد را هم نشان می‌دهد: `Domain` مرکز مدل است، `Application` `Use Case` و `Contract` را تعریف می‌کند، `Infrastructure` رفتار واقعی را پیاده‌سازی می‌کند و `Worker/Admin` میزبان `Workflow` ها هستند.

</div>
