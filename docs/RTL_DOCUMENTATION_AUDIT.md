# RTL Documentation Audit

## Summary

This audit reviewed the Persian documentation sections in the Markdown files that contain Persian text. The update focused only on RTL readability and mixed Persian/English rendering. Technical meaning was not changed.

## Files Updated

| File | Update |
| --- | --- |
| `README.md` | Normalized the Persian root documentation, tables, notes, and captions for mixed RTL/LTR rendering. |
| `docs/DOCUMENTATION_INDEX.md` | Normalized Persian descriptions, relationship tables, and reading-order notes. |
| `src/EngineeringDigest.Domain/README.md` | Normalized Persian domain documentation and workflow explanations. |
| `src/EngineeringDigest.Application/README.md` | Normalized Persian contract, command, and interface descriptions. |
| `src/EngineeringDigest.Infrastructure/README.md` | Normalized Persian implementation, provider, handler, and troubleshooting descriptions. |
| `src/EngineeringDigest.Worker/README.md` | Normalized Persian scheduling, configuration, and worker-flow descriptions. |
| `src/EngineeringDigest.Admin/README.md` | Normalized Persian UI, authorization, and manual publishing descriptions. |

## Common Issues Fixed

- Detached Persian suffixes from English technical terms.
- Converted patterns with English technical terms joined directly to Persian suffixes into RTL-safe forms such as `` `Contract` ها ``, `` `Handler` ها ``, and `` `Entity` ها ``.
- Wrapped English technical terms in Markdown code spans inside Persian prose.
- Protected existing code spans, Markdown links, and fenced Mermaid diagrams during automated cleanup.
- Fixed malformed code spans created around multi-word terms such as `Cloudflare Workers AI`, `Azure DevOps`, `EF Core`, `Health Check`, and `Vector Literal`.
- Kept Persian sections inside `&lt;div dir="rtl"&gt;...&lt;/div&gt;` containers.
- Preserved the original architecture and implementation meaning.

## Validation

- Persian documentation files scanned: 7.
- Remaining attached English/Persian suffix patterns in Persian prose: 0.
- Remaining unwrapped English tokens in Persian prose, excluding code spans, links, and fenced diagrams: 0.
- RTL containers remain present in all bilingual documentation files.

## Remaining Limitations

- Mermaid diagram labels remain inside fenced code blocks. They are intentionally not wrapped in Markdown code spans because that can break Mermaid syntax.
- Markdown link labels were preserved to avoid breaking links; the surrounding Persian descriptions were normalized.
- Some technical phrases are intentionally left as code spans instead of translated because the project consistently uses those names in source code and configuration.

---

# فارسی

<div dir="rtl">

# گزارش بازبینی مستندات `RTL`

## خلاصه

در این بازبینی، بخش‌های فارسی فایل‌های `Markdown` که متن فارسی دارند بررسی شدند. هدف فقط بهبود خوانایی `RTL` و جلوگیری از مشکل‌های نمایش متن فارسی در کنار اصطلاحات انگلیسی بود. معنی فنی مستندات تغییر نکرد.

## فایل‌های به‌روزرسانی‌شده

| فایل | تغییر |
| --- | --- |
| مورد `README.md` | متن فارسی ریشه، جدول‌ها، توضیح‌ها و کپشن‌ها برای نمایش بهتر `RTL` اصلاح شدند. |
| مورد `docs/DOCUMENTATION_INDEX.md` | توضیح‌های فارسی، جدول ارتباط پروژه‌ها و ترتیب مطالعه اصلاح شدند. |
| مورد `src/EngineeringDigest.Domain/README.md` | توضیح‌های فارسی مربوط به `Domain` و جریان‌های وضعیت اصلاح شدند. |
| مورد `src/EngineeringDigest.Application/README.md` | توضیح‌های فارسی مربوط به `Contract` ها، `Command` ها و `Interface` ها اصلاح شدند. |
| مورد `src/EngineeringDigest.Infrastructure/README.md` | توضیح‌های فارسی مربوط به پیاده‌سازی، `Provider` ها، `Handler` ها و عیب‌یابی اصلاح شدند. |
| مورد `src/EngineeringDigest.Worker/README.md` | توضیح‌های فارسی مربوط به زمان‌بندی، `Configuration` و جریان `Worker` اصلاح شدند. |
| مورد `src/EngineeringDigest.Admin/README.md` | توضیح‌های فارسی مربوط به `UI`، `Authorization` و انتشار دستی اصلاح شدند. |

## مشکل‌های رایج اصلاح‌شده

- پسوندهای فارسی از واژه‌های انگلیسی جدا شدند.
- الگوهایی که در آن‌ها اصطلاح انگلیسی مستقیم به پسوند فارسی چسبیده بود، به شکل‌های امن‌تر مثل `` `Contract` ها ``، `` `Handler` ها `` و `` `Entity` ها `` تبدیل شدند.
- اصطلاحات انگلیسی در متن فارسی داخل `Markdown code span` قرار گرفتند.
- هنگام اصلاح خودکار، `code span` های موجود، لینک‌های `Markdown` و بلوک‌های `Mermaid` محافظت شدند.
- مورد `code span` های نادرست برای عبارت‌های چندکلمه‌ای مثل `Cloudflare Workers AI`، `Azure DevOps`، `EF Core`، `Health Check` و `Vector Literal` اصلاح شدند.
- همه بخش‌های فارسی داخل عبارت `div dir rtl` معتبر باقی ماندند.
- معنی معماری و پیاده‌سازی حفظ شد.

## اعتبارسنجی

- تعداد فایل‌های دارای مستندات فارسی بررسی‌شده: ۷.
- تعداد الگوهای باقی‌مانده از چسبیدن پسوند فارسی به واژه انگلیسی در متن فارسی: ۰.
- تعداد واژه‌های انگلیسی بدون `code span` در متن فارسی، به‌جز لینک‌ها و نمودارهای `fenced`: ۰.
- همه فایل‌های دوزبانه همچنان `RTL` `container` معتبر دارند.

## محدودیت‌های باقی‌مانده

- برچسب‌های داخل نمودارهای `Mermaid` در `fenced` `code` `block` باقی ماندند، چون استفاده از `code span` داخل آن‌ها می‌تواند `Syntax` نمودار را خراب کند.
- متن لینک‌های `Markdown` برای جلوگیری از خراب شدن لینک‌ها حفظ شد، اما توضیح‌های فارسی اطراف آن‌ها اصلاح شدند.
- بعضی عبارت‌های فنی به جای ترجمه کامل، داخل `code span` باقی ماندند چون همین نام‌ها در `Source Code` و `Configuration` پروژه استفاده می‌شوند.

</div>
