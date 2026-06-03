# English

## EngineeringDigest.Domain

## Project Purpose

`EngineeringDigest.Domain` contains the core business model for Engineering Digest. It defines videos, articles, channels, processing jobs, audit records, knowledge entities, engineering-intelligence entities, and workflow status enums.

## Business Purpose

The domain project protects the most important business rules: generated content must be reviewed before publishing, videos move through an explicit workflow, quality scores are normalized, and approved knowledge can later feed search and engineering intelligence.

## Technical Responsibilities

- Model the article-generation workflow.
- Store audit-friendly state on videos, articles, jobs, and reviewed intelligence records.
- Keep simple business invariants close to the data they protect.
- Provide persistence-ready entities without depending on EF Core packages.
- Represent knowledge, learning paths, weekly digests, insights, suggested backlog items, and notifications.

## Main Dependencies

This project has no explicit package references. It is intentionally dependency-light so it can be referenced by Application, Infrastructure, and Tests without pulling in integration concerns.

## Project Structure

| Folder | Responsibility |
| --- | --- |
| `Entities` | Core content workflow entities such as `Video`, `Article`, `Channel`, `ProcessingJob`, and `AuditTrail`. |
| `Enums` | Workflow and review status values. |
| `Knowledge` | Knowledge-base entities, vector literal helpers, relations, learning paths, and weekly digests. |
| `EngineeringInsights` | Project context, insights, backlog suggestions, notifications, and weekly intelligence reports. |
| `SeedWork` | Shared `AuditableEntity` base type. |

## Key Classes

- `Video`: represents a discovered YouTube video and owns workflow state transitions such as `MarkTranscriptReady`, `MarkClassified`, `MarkFailed`, `MarkPendingReview`, `MarkApproved`, and `MarkPublished`.
- `Article`: represents generated Persian content, review status, Telegram publication data, prompt version, quality scores, and article versions.
- `ProcessingJob`: tracks background job status, failure reason, timing, and soft deletion.
- `PromptTemplate`: stores prompt kind, version, template text, and active state.
- `KnowledgeArticle`: stores approved article content in the knowledge base and includes helper methods for extracting key takeaways and storing embeddings as vector literals.
- `EngineeringInsight`: stores reviewable project insights with severity, confidence, impact, evidence, and recommendation.
- `SuggestedBacklogItem`: stores manually reviewable backlog suggestions and fake or future external work item IDs.

## Key Interfaces

The domain project intentionally defines no service interfaces. Interfaces live in `EngineeringDigest.Application` so domain entities stay focused on state and invariants.

## Processing Flow

```mermaid
stateDiagram-v2
    [*] --> Discovered
    Discovered --> TranscriptReady: Video.MarkTranscriptReady
    TranscriptReady --> Classified: Video.MarkClassified(true)
    TranscriptReady --> NotRelevant: Video.MarkClassified(false)
    Classified --> PendingReview: Video.MarkPendingReview
    PendingReview --> Approved: Video.MarkApproved
    Approved --> Published: Video.MarkPublished
    Discovered --> Failed: Video.MarkFailed
    TranscriptReady --> Failed: Video.MarkFailed
```

The domain does not fetch RSS, call LLMs, or publish Telegram messages. It only records the resulting state changes.

## Example Scenarios

- A transcript is empty: `Video.MarkTranscriptReady` throws because an empty transcript cannot move a video forward.
- A relevance score is outside the allowed range: `Video.MarkClassified` clamps it to `0..1`.
- A reviewer tries to publish a pending article: `Article.MarkPublished` throws unless the article is already approved or published.
- Article quality scoring returns bad values: `Article.ApplyQualityScore` clamps each score to `0..10` and averages the result.
- Knowledge embeddings are generated: `KnowledgeArticle.StoreEmbeddings` converts arrays into PostgreSQL-ready vector literal strings.

## Configuration

The domain project reads no configuration. Configuration belongs to Infrastructure, Worker, and Admin.

## Extension Points

- Add new workflow states through enums only when the transition is clear and tests are added.
- Add domain methods when a state change has rules; avoid setting important state directly from handlers.
- Add new knowledge or insight fields here only when the field is part of the persisted business concept.

## Testing

Domain behavior is tested in `tests/EngineeringDigest.Tests`, especially `WorkflowTests`, `KnowledgeTests`, and `EngineeringIntelligenceTests`.

```powershell
dotnet test EngineeringDigest.sln
```

## Troubleshooting

- If a handler throws during a state transition, inspect the domain method first. The exception usually means required data was missing or a workflow step happened too early.
- If duplicate YouTube videos appear, check Infrastructure configuration: the unique index is configured outside this project.
- If quality or relevance values look unexpected, remember that the domain clamps values before storage.

## Relationship To Other Projects

- `EngineeringDigest.Application` references this project for shared entity-related contracts and command semantics.
- `EngineeringDigest.Infrastructure` maps these entities to PostgreSQL using EF Core.
- `EngineeringDigest.Worker` and `EngineeringDigest.Admin` use the domain through Infrastructure and Application services.
- Tests instantiate domain entities directly to verify business rules.

## Recommended Improvements

- Add richer domain methods for article versioning instead of assembling versions in handlers.
- Add explicit value objects for scores if scoring rules grow.
- Consider domain events only if there is a clear need; Wolverine commands already model most workflow steps.
- Add more tests around failure-state recovery and soft-delete behavior.

---

# فارسی

<div dir="rtl">

## EngineeringDigest.Domain

## هدف پروژه

`EngineeringDigest.Domain` مدل اصلی کسب‌وکار Engineering Digest را نگه می‌دارد. این پروژه شامل `Video`، `Article`، `Channel`، `ProcessingJob`، `AuditTrail`، entityهای knowledge، entityهای engineering intelligence و enumهای وضعیت workflow است.

## هدف کسب‌وکاری

این پروژه از مهم‌ترین قوانین کسب‌وکار محافظت می‌کند: مقاله تولیدشده قبل از انتشار باید بازبینی شود، ویدئو باید از وضعیت‌های مشخص عبور کند، امتیازها باید نرمال شوند، و دانش تأییدشده می‌تواند بعداً وارد search و engineering intelligence شود.

## مسئولیت‌های فنی

- مدل‌سازی workflow تولید مقاله.
- نگهداری وضعیت قابل audit برای video، article، job و insight.
- نزدیک نگه داشتن invariantهای ساده به entityها.
- تعریف entityهای آماده persistence بدون وابستگی به EF Core.
- مدل‌سازی knowledge، learning path، weekly digest، insight، backlog suggestion و notification.

## وابستگی‌های اصلی

این پروژه هیچ package خارجی ندارد. این تصمیم باعث می‌شود Domain مستقل بماند و بدون کشیدن وابستگی‌های integration، توسط Application، Infrastructure و Tests استفاده شود.

## ساختار پروژه

| پوشه | مسئولیت |
| --- | --- |
| `Entities` | Entityهای اصلی workflow مانند `Video`، `Article`، `Channel`، `ProcessingJob` و `AuditTrail`. |
| `Enums` | وضعیت‌های workflow و review. |
| `Knowledge` | Entityهای knowledge base، helperهای vector literal، relation، learning path و weekly digest. |
| `EngineeringInsights` | Project context، insight، backlog suggestion، notification و weekly report. |
| `SeedWork` | کلاس پایه `AuditableEntity`. |

## کلاس‌های کلیدی

- کلاس `Video`: نماینده ویدئوی کشف‌شده از YouTube و مالک تغییر وضعیت‌هایی مثل `MarkTranscriptReady`، `MarkClassified`، `MarkFailed`، `MarkPendingReview`، `MarkApproved` و `MarkPublished`.
- کلاس `Article`: نماینده مقاله فارسی تولیدشده، وضعیت review، داده Telegram، نسخه prompt، امتیاز کیفیت و versionها.
- کلاس `ProcessingJob`: وضعیت اجرای job، خطا، زمان‌بندی و soft delete را نگه می‌دارد.
- کلاس `PromptTemplate`: نوع prompt، نسخه، متن template و فعال بودن را ذخیره می‌کند.
- کلاس `KnowledgeArticle`: محتوای مقاله تأییدشده را در knowledge base نگه می‌دارد و embedding را به vector literal تبدیل می‌کند.
- کلاس `EngineeringInsight`: insight قابل بازبینی با severity، confidence، impact، evidence و recommendation.
- کلاس `SuggestedBacklogItem`: پیشنهاد backlog قابل بازبینی و شناسه fake یا آینده work item خارجی.

## Interfaceهای کلیدی

این پروژه عمداً interface سرویس ندارد. Interfaceها در `EngineeringDigest.Application` قرار دارند تا Domain فقط روی state و invariantها متمرکز بماند.

## جریان پردازش

```mermaid
stateDiagram-v2
    [*] --> Discovered
    Discovered --> TranscriptReady: Video.MarkTranscriptReady
    TranscriptReady --> Classified: Video.MarkClassified(true)
    TranscriptReady --> NotRelevant: Video.MarkClassified(false)
    Classified --> PendingReview: Video.MarkPendingReview
    PendingReview --> Approved: Video.MarkApproved
    Approved --> Published: Video.MarkPublished
    Discovered --> Failed: Video.MarkFailed
    TranscriptReady --> Failed: Video.MarkFailed
```

لایه Domain هیچ RSS، LLM یا Telegram را صدا نمی‌زند؛ فقط نتیجه تغییر وضعیت‌ها را مدل می‌کند.

## سناریوهای نمونه

- Transcript خالی است: `Video.MarkTranscriptReady` خطا می‌دهد.
- امتیاز relevance خارج از محدوده است: `Video.MarkClassified` آن را بین `0..1` محدود می‌کند.
- مقاله pending برای publish فرستاده می‌شود: `Article.MarkPublished` خطا می‌دهد.
- LLM امتیاز کیفیت نامعتبر برمی‌گرداند: `Article.ApplyQualityScore` مقدارها را بین `0..10` محدود می‌کند.
- Embedding ساخته می‌شود: `KnowledgeArticle.StoreEmbeddings` آرایه‌ها را به vector literal قابل ذخیره در PostgreSQL تبدیل می‌کند.

## Configuration

این پروژه configuration نمی‌خواند. Configuration در Infrastructure، Worker و Admin قرار دارد.

## نقاط توسعه

- وضعیت جدید workflow را فقط وقتی اضافه کنید که transition و تستش روشن باشد.
- برای تغییر وضعیت مهم، method دامنه اضافه کنید و از تغییر مستقیم property در handlerها پرهیز کنید.
- فیلدهای جدید knowledge یا insight را فقط وقتی اضافه کنید که بخشی از مفهوم persisted کسب‌وکار باشند.

## تست

رفتار `Domain` در `tests/EngineeringDigest.Tests` تست می‌شود، مخصوصا در `WorkflowTests`، `KnowledgeTests` و `EngineeringIntelligenceTests`.

```powershell
dotnet test EngineeringDigest.sln
```

## عیب‌یابی

- اگر handler هنگام تغییر وضعیت خطا می‌دهد، ابتدا method دامنه را بررسی کنید؛ خطا معمولاً به داده ناقص یا ترتیب غلط مراحل workflow اشاره دارد.
- اگر ویدئوی تکراری ذخیره می‌شود، mapping و unique index در Infrastructure را بررسی کنید.
- اگر امتیازها غیرمنتظره‌اند، به یاد داشته باشید Domain مقدارها را clamp می‌کند.

## ارتباط با پروژه‌های دیگر

- `EngineeringDigest.Application` برای contract و command semantics به این پروژه وابسته است.
- `EngineeringDigest.Infrastructure` این entityها را با EF Core به PostgreSQL نگاشت می‌کند.
- `EngineeringDigest.Worker` و `EngineeringDigest.Admin` از طریق Application و Infrastructure با Domain کار می‌کنند.
- تست‌ها رفتار entityها را مستقیم بررسی می‌کنند.

## بهبودهای پیشنهادی

- versioning مقاله می‌تواند method دامنه اختصاصی داشته باشد.
- اگر قواعد امتیازدهی پیچیده‌تر شد، value object برای score اضافه شود.
- domain event فقط در صورت نیاز واقعی اضافه شود؛ بیشتر workflow فعلی با Wolverine commandها مدل شده است.
- تست‌های بیشتری برای recovery از failure و soft delete اضافه شود.

</div>
