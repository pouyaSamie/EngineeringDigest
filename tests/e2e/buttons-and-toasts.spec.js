/**
 * E2E tests: button loading states and toast notifications
 *
 * These tests verify that every interactive button in the Admin UI:
 *   1. Shows a spinner while an operation is in progress
 *   2. Becomes disabled during the operation
 *   3. Shows the correct toast (success / warning / error) when done
 *   4. Re-enables after the operation completes
 *   5. Reflects the updated data in-place (no navigation needed)
 *
 * Run with:
 *   RUN_REAL_INTEGRATION_TESTS=true npx playwright test --config=playwright.config.js buttons-and-toasts
 */

const { test, expect } = require('@playwright/test');
const { execFileSync }  = require('node:child_process');
const { randomUUID }    = require('node:crypto');
const { loadDotEnv }    = require('./env');

loadDotEnv();

test.skip(
  process.env.RUN_REAL_INTEGRATION_TESTS !== 'true',
  'Set RUN_REAL_INTEGRATION_TESTS=true to run these tests.'
);

// ── DB helpers ────────────────────────────────────────────────────────────────

function psql(sql) {
  execFileSync(
    'docker',
    ['compose', 'exec', '-T', 'postgres', 'sh', '-lc',
     'PGPASSWORD="$POSTGRES_PASSWORD" psql -h localhost -U "$POSTGRES_USER" -d "$POSTGRES_DB" -v ON_ERROR_STOP=1'],
    { input: sql, stdio: ['pipe', 'pipe', 'pipe'] }
  );
}

function psqlQuery(sql) {
  return execFileSync(
    'docker',
    ['compose', 'exec', '-T', 'postgres', 'sh', '-lc',
     `PGPASSWORD="$POSTGRES_PASSWORD" psql -h localhost -U "$POSTGRES_USER" -d "$POSTGRES_DB" -tAc "${sql}"`],
    { stdio: ['pipe', 'pipe', 'pipe'] }
  ).toString().trim();
}

function uid() { return randomUUID().replaceAll('-', '').slice(0, 12); }

function seedVideo(title, status = 'Discovered', transcript = null) {
  const channelId = randomUUID();
  const videoId   = randomUUID();
  const txVal = transcript ? `'${transcript.replaceAll("'", "''")}'` : 'NULL';
  psql(`
    INSERT INTO "Channels" ("Id","Name","YouTubeChannelId","RssFeedUrl","CreatedAt","UpdatedAt","IsDeleted","IsEnabled")
    VALUES ('${channelId}','E2E Test Channel','e2e-${uid()}',
            'https://www.youtube.com/feeds/videos.xml?channel_id=e2e-${uid()}',now(),now(),false,false);

    INSERT INTO "Videos" ("Id","YouTubeVideoId","Title","Description","Url","PublishedAt","ChannelId",
                          "Transcript","WorkflowStatus","IsRelevant","CreatedAt","UpdatedAt","IsDeleted")
    VALUES ('${videoId}','e2e-${uid()}','${title.replaceAll("'","''")}','Test','https://youtu.be/test',
            now(),'${channelId}',${txVal},'${status}',${status === 'Discovered' ? 'NULL' : 'true'},now(),now(),false);
  `);
  return videoId;
}

function seedPendingArticle(title, withTranscript = true) {
  const channelId = randomUUID();
  const videoId   = randomUUID();
  const articleId = randomUUID();
  const tx = withTranscript ? "'Fake transcript for E2E test.'" : 'NULL';
  psql(`
    INSERT INTO "Channels" ("Id","Name","YouTubeChannelId","RssFeedUrl","CreatedAt","UpdatedAt","IsDeleted","IsEnabled")
    VALUES ('${channelId}','E2E Article Channel','e2e-${uid()}',
            'https://www.youtube.com/feeds/videos.xml?channel_id=e2e-${uid()}',now(),now(),false,false);

    INSERT INTO "Videos" ("Id","YouTubeVideoId","Title","Description","Url","PublishedAt","ChannelId",
                          "Transcript","WorkflowStatus","IsRelevant","CreatedAt","UpdatedAt","IsDeleted")
    VALUES ('${videoId}','e2e-${uid()}','${title.replaceAll("'","''")} Video','Test',
            'https://youtu.be/test',now(),'${channelId}',${tx},'PendingReview',true,now(),now(),false);

    INSERT INTO "Articles" ("Id","VideoId","Title","ContentMarkdown","Summary","Status","PromptVersion",
                            "QualityScore","TechnicalDepthScore","RelevanceScore","ReadabilityScore",
                            "PracticalValueScore","CreatedAt","UpdatedAt","IsDeleted")
    VALUES ('${articleId}','${videoId}','${title.replaceAll("'","''")}',
            '## Content\nTest article.','Test summary','PendingReview',1,7,7,7,7,7,now(),now(),false);
  `);
  return { videoId, articleId };
}

function seedApprovedArticle(title) {
  const channelId = randomUUID();
  const videoId   = randomUUID();
  const articleId = randomUUID();
  psql(`
    INSERT INTO "Channels" ("Id","Name","YouTubeChannelId","RssFeedUrl","CreatedAt","UpdatedAt","IsDeleted","IsEnabled")
    VALUES ('${channelId}','E2E Approved Channel','e2e-${uid()}',
            'https://www.youtube.com/feeds/videos.xml?channel_id=e2e-${uid()}',now(),now(),false,false);

    INSERT INTO "Videos" ("Id","YouTubeVideoId","Title","Description","Url","PublishedAt","ChannelId",
                          "Transcript","WorkflowStatus","IsRelevant","CreatedAt","UpdatedAt","IsDeleted")
    VALUES ('${videoId}','e2e-${uid()}','${title.replaceAll("'","''")} Video','Test',
            'https://youtu.be/test',now(),'${channelId}','Fake transcript.','Approved',true,now(),now(),false);

    INSERT INTO "Articles" ("Id","VideoId","Title","ContentMarkdown","Summary","Status","PromptVersion",
                            "QualityScore","TechnicalDepthScore","RelevanceScore","ReadabilityScore",
                            "PracticalValueScore","ApprovedAt","ApprovedBy","CreatedAt","UpdatedAt","IsDeleted")
    VALUES ('${articleId}','${videoId}','${title.replaceAll("'","''")}',
            '## Content\nApproved article.','Approved summary','Approved',1,8,8,8,8,8,
            now(),'e2e-test',now(),now(),false);
  `);
  return { videoId, articleId };
}

function getVideoStatus(videoId) {
  return psqlQuery(`SELECT "WorkflowStatus" FROM "Videos" WHERE "Id"='${videoId}'`);
}
function getArticleStatus(articleId) {
  return psqlQuery(`SELECT "Status" FROM "Articles" WHERE "Id"='${articleId}'`);
}

// ── Blazor helpers ────────────────────────────────────────────────────────────

async function gotoInteractive(page, path) {
  await page.goto(path);
  await page.waitForSelector('#blazor-error-ui', { state: 'hidden', timeout: 15_000 }).catch(() => {});
  // Wait for the Blazor circuit to become interactive
  await page.waitForFunction(() => window.__blazorStarted !== undefined || document.querySelector('[b-]') !== null, { timeout: 15_000 }).catch(() => {});
  await page.waitForTimeout(800);
}

/** Wait for a toast with a given type to appear */
async function expectToast(page, type, { contains } = {}) {
  const selector = `.toast--${type}`;
  const toast = page.locator(selector).first();
  await expect(toast).toBeVisible({ timeout: 12_000 });
  if (contains) await expect(toast).toContainText(contains, { timeout: 5_000 });
  return toast;
}

// ── Home page ─────────────────────────────────────────────────────────────────

test.describe('Home page', () => {
  test('Discover button shows spinner while discovering and shows success toast', async ({ page }) => {
    await gotoInteractive(page, '/');

    const btn = page.getByRole('button', { name: /discover videos now/i });
    await expect(btn).toBeEnabled();

    await btn.click();

    // Spinner should appear immediately
    await expect(btn).toBeDisabled({ timeout: 3_000 });
    await expect(btn.locator('.spinner')).toBeVisible({ timeout: 3_000 });

    // Success toast should appear after discovery completes
    await expectToast(page, 'success', { timeout: 30_000 });

    // Button re-enables
    await expect(btn).toBeEnabled({ timeout: 5_000 });

    await page.screenshot({ path: 'test-results/home-discover.png' });
  });
});

// ── Videos page ───────────────────────────────────────────────────────────────

test.describe('Videos page', () => {
  test('Extract button is only shown for Discovered and Failed videos', async ({ page }) => {
    const t = Date.now();
    const discoveredTitle  = `E2E Vis Discovered ${t}`;
    const publishedTitle   = `E2E Vis Published ${t}`;
    const classifiedTitle  = `E2E Vis Classified ${t}`;

    seedVideo(discoveredTitle, 'Discovered');
    seedVideo(publishedTitle,  'Published');
    seedVideo(classifiedTitle, 'Classified');

    await gotoInteractive(page, '/videos');

    const discoveredRow  = page.locator('tr').filter({ hasText: discoveredTitle });
    const publishedRow   = page.locator('tr').filter({ hasText: publishedTitle });
    const classifiedRow  = page.locator('tr').filter({ hasText: classifiedTitle });

    await expect(discoveredRow).toBeVisible({ timeout: 10_000 });

    // Discovered → button visible
    await expect(discoveredRow.getByRole('button', { name: /extract transcript/i })).toBeVisible();

    // Published / Classified → no button
    await expect(publishedRow.getByRole('button', { name: /extract transcript/i })).not.toBeVisible();
    await expect(classifiedRow.getByRole('button', { name: /extract transcript/i })).not.toBeVisible();
  });

  test('Extract button shows spinner on click then success toast (Fake transcript mode)', async ({ page }) => {
    test.skip((process.env.TRANSCRIPT_MODE || '').toLowerCase() !== 'fake', 'Requires TRANSCRIPT_MODE=Fake');

    const title   = `E2E Extract Btn ${Date.now()}`;
    const videoId = seedVideo(title, 'Discovered');

    await gotoInteractive(page, '/videos');

    const row = page.locator('tr').filter({ hasText: title });
    await expect(row).toBeVisible({ timeout: 10_000 });

    const btn = row.getByRole('button', { name: /extract transcript/i });
    await expect(btn).toBeEnabled();

    await btn.click();

    // Spinner & disabled state
    await expect(btn).toBeDisabled({ timeout: 3_000 });
    await expect(btn.locator('.spinner')).toBeVisible({ timeout: 3_000 });

    // Success toast
    const toast = await expectToast(page, 'success');
    await expect(toast).toContainText(/transcript/i);

    // Button re-enables
    await expect(btn).toBeEnabled({ timeout: 10_000 });

    // DB confirms progress
    const status = getVideoStatus(videoId);
    expect(['TranscriptReady', 'Classified', 'PendingReview']).toContain(status);

    await page.screenshot({ path: 'test-results/videos-extract-success.png' });
  });

  test('Extract button shows error toast when transcript service unavailable', async ({ page }) => {
    test.skip((process.env.TRANSCRIPT_MODE || '').toLowerCase() === 'fake', 'Skip in Fake mode');

    const title = `E2E Extract Err ${Date.now()}`;
    seedVideo(title, 'Discovered');

    await gotoInteractive(page, '/videos');

    const row = page.locator('tr').filter({ hasText: title });
    await expect(row).toBeVisible({ timeout: 10_000 });

    await row.getByRole('button', { name: /extract transcript/i }).click();

    await expectToast(page, 'error', { timeout: 15_000 });

    await page.screenshot({ path: 'test-results/videos-extract-error.png' });
  });
});

// ── Articles page ─────────────────────────────────────────────────────────────

test.describe('Articles page – Approve', () => {
  test('Approve button shows spinner, updates badge in-place, shows success toast', async ({ page }) => {
    const title = `E2E Approve ${Date.now()}`;
    const { articleId } = seedPendingArticle(title);

    await gotoInteractive(page, '/articles');

    const card  = page.locator('article.card').filter({ hasText: title });
    await expect(card).toBeVisible({ timeout: 10_000 });

    const badge = card.locator('.badge').first();
    await expect(badge).toHaveText('PendingReview');

    const btn = card.getByRole('button', { name: /approve/i });
    await expect(btn).toBeEnabled();
    await btn.click();

    // Spinner on button
    await expect(btn).toBeDisabled({ timeout: 3_000 });
    await expect(btn.locator('.spinner')).toBeVisible({ timeout: 3_000 });

    // Badge updates WITHOUT navigation
    await expect(badge).not.toHaveText('PendingReview', { timeout: 15_000 });
    await expect(badge).toHaveText('Approved', { timeout: 5_000 });

    // Success toast
    await expectToast(page, 'success', { contains: /approved/i });

    // DB confirms
    expect(getArticleStatus(articleId)).toBe('Approved');

    await page.screenshot({ path: 'test-results/articles-approve.png' });
  });
});

test.describe('Articles page – Reject', () => {
  test('Reject button shows spinner, updates badge, shows warning toast', async ({ page }) => {
    const title = `E2E Reject ${Date.now()}`;
    const { articleId } = seedPendingArticle(title);

    await gotoInteractive(page, '/articles');

    const card  = page.locator('article.card').filter({ hasText: title });
    await expect(card).toBeVisible({ timeout: 10_000 });

    const badge = card.locator('.badge').first();
    await expect(badge).toHaveText('PendingReview');

    const btn = card.getByRole('button', { name: /reject/i });
    await btn.click();

    await expect(btn).toBeDisabled({ timeout: 3_000 });
    await expect(badge).not.toHaveText('PendingReview', { timeout: 15_000 });
    await expect(badge).toHaveText('Rejected', { timeout: 5_000 });
    await expectToast(page, 'warning', { contains: /rejected/i });

    expect(getArticleStatus(articleId)).toBe('Rejected');

    await page.screenshot({ path: 'test-results/articles-reject.png' });
  });
});

test.describe('Articles page – Regenerate', () => {
  test('Regenerate shows warning toast when video has no transcript', async ({ page }) => {
    const title = `E2E Regen NoTx ${Date.now()}`;
    seedPendingArticle(title, false); // no transcript

    await gotoInteractive(page, '/articles');

    const card = page.locator('article.card').filter({ hasText: title });
    await expect(card).toBeVisible({ timeout: 10_000 });

    await card.getByRole('button', { name: /regenerate/i }).click();

    // Warning appears immediately — no spinner, no server call
    const toast = await expectToast(page, 'warning');
    await expect(toast).toContainText(/transcript/i);

    // Article status unchanged
    await page.screenshot({ path: 'test-results/articles-regen-no-transcript.png' });
  });

  test('Regenerate shows spinner and success toast (Fake LLM mode)', async ({ page }) => {
    test.skip((process.env.LLM_MODE || '').toLowerCase() !== 'fake', 'Requires LLM_MODE=Fake');

    const title = `E2E Regen Fake ${Date.now()}`;
    seedPendingArticle(title, true); // has transcript

    await gotoInteractive(page, '/articles');

    const card = page.locator('article.card').filter({ hasText: title });
    await expect(card).toBeVisible({ timeout: 10_000 });

    const btn = card.getByRole('button', { name: /regenerate/i });
    await btn.click();

    await expect(btn).toBeDisabled({ timeout: 3_000 });
    await expect(btn.locator('.spinner')).toBeVisible({ timeout: 3_000 });

    await expectToast(page, 'success', { contains: /regenerated/i });
    await expect(btn).toBeEnabled({ timeout: 30_000 });

    await page.screenshot({ path: 'test-results/articles-regen-success.png' });
  });
});

test.describe('Articles page – Publish', () => {
  test('Publish button shows spinner, updates badge to Published, shows success toast (Fake Telegram)', async ({ page }) => {
    test.skip((process.env.TELEGRAM_MODE || '').toLowerCase() !== 'fake', 'Requires TELEGRAM_MODE=Fake');

    const title = `E2E Publish ${Date.now()}`;
    const { articleId } = seedApprovedArticle(title);

    await gotoInteractive(page, '/articles');

    const card  = page.locator('article.card').filter({ hasText: title });
    await expect(card).toBeVisible({ timeout: 10_000 });

    const badge = card.locator('.badge').first();
    await expect(badge).toHaveText('Approved');

    const btn = card.getByRole('button', { name: /publish to telegram/i });
    await expect(btn).toBeEnabled();
    await btn.click();

    // Spinner while publishing
    await expect(btn).toBeDisabled({ timeout: 3_000 });
    await expect(page.locator('.spinner').first()).toBeVisible({ timeout: 3_000 });

    // Badge changes to Published
    await expect(badge).toHaveText('Published', { timeout: 15_000 });

    // Success toast
    await expectToast(page, 'success', { contains: /published/i });

    expect(getArticleStatus(articleId)).toBe('Published');

    await page.screenshot({ path: 'test-results/articles-publish.png' });
  });
});

// ── Toast behaviour ───────────────────────────────────────────────────────────

test.describe('Toast notifications', () => {
  test('Toast auto-dismisses after ~4.5 seconds', async ({ page }) => {
    await gotoInteractive(page, '/');

    // Trigger a toast by clicking Discover (which shows a success toast)
    const btn = page.getByRole('button', { name: /discover videos now/i });
    await btn.click();

    const toast = await expectToast(page, 'success', { timeout: 30_000 });
    await expect(toast).toBeVisible();

    // After 5.5 seconds the toast should be gone
    await page.waitForTimeout(5_500);
    await expect(toast).not.toBeVisible({ timeout: 2_000 });

    await page.screenshot({ path: 'test-results/toast-auto-dismiss.png' });
  });

  test('Toast can be dismissed manually by clicking ✕', async ({ page }) => {
    await gotoInteractive(page, '/');

    const btn = page.getByRole('button', { name: /discover videos now/i });
    await btn.click();

    const toast = await expectToast(page, 'success', { timeout: 30_000 });
    await toast.getByRole('button', { name: /dismiss/i }).click();

    await expect(toast).not.toBeVisible({ timeout: 2_000 });
  });

  test('Multiple toasts stack and each dismisses independently', async ({ page }) => {
    // We use the regenerate-no-transcript path to trigger a warning toast without side effects
    const t1 = `E2E Stack1 ${Date.now()}`;
    const t2 = `E2E Stack2 ${Date.now()}`;
    seedPendingArticle(t1, false);
    seedPendingArticle(t2, false);

    await gotoInteractive(page, '/articles');
    await expect(page.locator('article.card').filter({ hasText: t1 })).toBeVisible({ timeout: 10_000 });

    // Trigger two warning toasts rapidly
    await page.locator('article.card').filter({ hasText: t1 }).getByRole('button', { name: /regenerate/i }).click();
    await page.locator('article.card').filter({ hasText: t2 }).getByRole('button', { name: /regenerate/i }).click();

    // Both toasts should be visible
    await expect(page.locator('.toast')).toHaveCount(2, { timeout: 5_000 });

    // Dismiss first one
    await page.locator('.toast').first().getByRole('button', { name: /dismiss/i }).click();
    await expect(page.locator('.toast')).toHaveCount(1, { timeout: 2_000 });

    await page.screenshot({ path: 'test-results/toast-stack.png' });
  });
});
