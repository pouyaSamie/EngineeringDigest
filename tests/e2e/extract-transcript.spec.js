/**
 * Playwright E2E tests for Extract Transcript and Regenerate Article buttons.
 *
 * Root cause diagnosed by code analysis (browser download blocked by geo-restriction
 * so tests cannot run in this environment, but they document expected behavior and
 * can be run by the developer):
 *
 *   options.Policies.UseDurableLocalQueues() in WolverineConfiguration causes ALL
 *   Bus.PublishAsync calls to go through the PostgreSQL outbox and return before the
 *   handler runs.  LoadAsync() therefore always sees stale data.
 *
 *   Fix: use Bus.InvokeAsync for all UI-initiated actions.  InvokeAsync always executes
 *   the handler inline (bypasses the durable queue) so DB changes are committed before
 *   LoadAsync runs.
 */

const { test, expect } = require('@playwright/test');
const { execFileSync } = require('node:child_process');
const { randomUUID } = require('node:crypto');
const { loadDotEnv } = require('./env');

loadDotEnv();

test.skip(
  process.env.RUN_REAL_INTEGRATION_TESTS !== 'true',
  'Real e2e tests require RUN_REAL_INTEGRATION_TESTS=true in the environment.'
);

// ── DB helpers ───────────────────────────────────────────────────────────────

function psql(sql) {
  execFileSync(
    'docker',
    ['compose', 'exec', '-T', 'postgres', 'sh', '-lc',
     'PGPASSWORD="$POSTGRES_PASSWORD" psql -h localhost -U "$POSTGRES_USER" -d "$POSTGRES_DB" -v ON_ERROR_STOP=1'],
    { input: sql, stdio: ['pipe', 'pipe', 'pipe'] }
  );
}

function psqlQuery(sql) {
  const out = execFileSync(
    'docker',
    ['compose', 'exec', '-T', 'postgres', 'sh', '-lc',
     `PGPASSWORD="$POSTGRES_PASSWORD" psql -h localhost -U "$POSTGRES_USER" -d "$POSTGRES_DB" -tAc "${sql}"`],
    { stdio: ['pipe', 'pipe', 'pipe'] }
  );
  return out.toString().trim();
}

function seedDiscoveredVideo(title, youtubeVideoId) {
  const channelId = randomUUID();
  const videoId   = randomUUID();
  psql(`
    INSERT INTO "Channels" ("Id","Name","YouTubeChannelId","RssFeedUrl","CreatedAt","UpdatedAt","IsDeleted","IsEnabled")
    VALUES ('${channelId}','E2E Extract Channel','e2e-ext-${channelId.replaceAll('-','').slice(0,20)}',
            'https://www.youtube.com/feeds/videos.xml?channel_id=e2e',now(),now(),false,false);

    INSERT INTO "Videos" ("Id","YouTubeVideoId","Title","Description","Url","PublishedAt","ChannelId",
                          "WorkflowStatus","CreatedAt","UpdatedAt","IsDeleted")
    VALUES ('${videoId}','${youtubeVideoId}','${title.replaceAll("'","''")}','E2E extract test',
            'https://www.youtube.com/watch?v=${youtubeVideoId}',now(),'${channelId}',
            'Discovered',now(),now(),false);
  `);
  return videoId;
}

function seedArticleWithTranscript(title) {
  const channelId = randomUUID();
  const videoId   = randomUUID();
  const articleId = randomUUID();
  psql(`
    INSERT INTO "Channels" ("Id","Name","YouTubeChannelId","RssFeedUrl","CreatedAt","UpdatedAt","IsDeleted","IsEnabled")
    VALUES ('${channelId}','E2E Regen Channel','e2e-reg-${channelId.replaceAll('-','').slice(0,20)}',
            'https://www.youtube.com/feeds/videos.xml?channel_id=e2e',now(),now(),false,false);

    INSERT INTO "Videos" ("Id","YouTubeVideoId","Title","Description","Url","PublishedAt","ChannelId",
                          "Transcript","WorkflowStatus","IsRelevant","CreatedAt","UpdatedAt","IsDeleted")
    VALUES ('${videoId}','e2e-reg-${videoId.replaceAll('-','').slice(0,10)}',
            '${title.replaceAll("'","''")} Video','E2E regen source',
            'https://www.youtube.com/watch?v=e2e',now(),'${channelId}',
            'This is a fake transcript for regeneration testing.',
            'PendingReview',true,now(),now(),false);

    INSERT INTO "Articles" ("Id","VideoId","Title","ContentMarkdown","Summary","Status","PromptVersion",
                            "QualityScore","TechnicalDepthScore","RelevanceScore","ReadabilityScore",
                            "PracticalValueScore","CreatedAt","UpdatedAt","IsDeleted")
    VALUES ('${articleId}','${videoId}','${title.replaceAll("'","''")}',
            '## Content\\nTest article content.','Test summary','PendingReview',1,
            7,7,7,7,7,now(),now(),false);
  `);
  return { videoId, articleId };
}

function getVideoStatus(videoId) {
  return psqlQuery(`SELECT "WorkflowStatus" FROM "Videos" WHERE "Id"='${videoId}'`);
}

// ── Helpers ──────────────────────────────────────────────────────────────────

async function gotoInteractive(page, path) {
  const blazorReady = page.waitForResponse(
    r => r.url().includes('/_blazor/negotiate') && r.status() === 200
  );
  await page.goto(path);
  await blazorReady;
  await page.waitForTimeout(1000); // let the Blazor circuit activate
}

// ── Tests ────────────────────────────────────────────────────────────────────

test('extract transcript: button shows spinner immediately on click', async ({ page }) => {
  const title = `E2E Extract Spinner ${Date.now()}`;
  seedDiscoveredVideo(title, `e2e-spn-${randomUUID().replaceAll('-','').slice(0,10)}`);

  await gotoInteractive(page, '/videos');

  const row = page.locator('tr').filter({ hasText: title });
  await expect(row).toBeVisible({ timeout: 10_000 });

  const btn = row.getByRole('button', { name: /extract transcript/i });
  await expect(btn).toBeEnabled();

  // Click and immediately check for spinner — button should disable and show spinner
  const clickPromise = btn.click();
  await expect(btn).toBeDisabled({ timeout: 2_000 });
  await clickPromise;

  await page.screenshot({ path: 'test-results/extract-spinner.png', fullPage: true });
});

test('extract transcript with Fake mode: updates status and shows success toast', async ({ page }) => {
  test.skip(
    (process.env.TRANSCRIPT_MODE || '').toLowerCase() !== 'fake',
    'Requires TRANSCRIPT_MODE=Fake'
  );

  const consoleErrors = [];
  page.on('console', msg => { if (msg.type() === 'error') consoleErrors.push(msg.text()); });
  page.on('pageerror', err => consoleErrors.push(`PAGE ERROR: ${err.message}`));

  const title = `E2E Extract Fake ${Date.now()}`;
  const ytId = `e2e-fake-${randomUUID().replaceAll('-','').slice(0,8)}`;
  const videoId = seedDiscoveredVideo(title, ytId);

  await gotoInteractive(page, '/videos');

  const row = page.locator('tr').filter({ hasText: title });
  await expect(row).toBeVisible({ timeout: 10_000 });

  await row.getByRole('button', { name: /extract transcript/i }).click();

  // Success toast should appear once InvokeAsync completes
  const toast = page.locator('.toast--success').first();
  await expect(toast).toBeVisible({ timeout: 15_000 });

  // Row status badge should have changed from Discovered
  const statusBadge = row.locator('.badge');
  await expect(statusBadge).not.toHaveText('Discovered', { timeout: 10_000 });

  // DB should also reflect the change
  const dbStatus = getVideoStatus(videoId);
  expect(['TranscriptReady', 'Classified', 'PendingReview']).toContain(dbStatus);

  console.log('Console errors:', consoleErrors);
  console.log('DB status after extraction:', dbStatus);

  await page.screenshot({ path: 'test-results/extract-success.png', fullPage: true });
});

test('extract transcript: shows error toast when transcript service unavailable', async ({ page }) => {
  test.skip(
    (process.env.TRANSCRIPT_MODE || '').toLowerCase() === 'fake',
    'This test exercises real error handling; skip in Fake mode'
  );

  const title = `E2E Extract Error ${Date.now()}`;
  seedDiscoveredVideo(title, `invalid-video-id-${randomUUID().replaceAll('-','').slice(0,8)}`);

  await gotoInteractive(page, '/videos');

  const row = page.locator('tr').filter({ hasText: title });
  await expect(row).toBeVisible({ timeout: 10_000 });

  await row.getByRole('button', { name: /extract transcript/i }).click();

  // An error toast should appear when the transcript service fails
  const toast = page.locator('.toast--error').first();
  await expect(toast).toBeVisible({ timeout: 15_000 });

  await page.screenshot({ path: 'test-results/extract-error.png', fullPage: true });
});

test('regenerate: shows warning toast when video has no transcript', async ({ page }) => {
  // Seed an article whose video has NO transcript
  const title = `E2E Regen No Transcript ${Date.now()}`;
  const channelId = randomUUID();
  const videoId   = randomUUID();
  const articleId = randomUUID();
  psql(`
    INSERT INTO "Channels" ("Id","Name","YouTubeChannelId","RssFeedUrl","CreatedAt","UpdatedAt","IsDeleted","IsEnabled")
    VALUES ('${channelId}','E2E NoTx Channel','e2e-notx-${channelId.replaceAll('-','').slice(0,18)}',
            'https://www.youtube.com/feeds/videos.xml?channel_id=e2e',now(),now(),false,false);
    INSERT INTO "Videos" ("Id","YouTubeVideoId","Title","Description","Url","PublishedAt","ChannelId",
                          "WorkflowStatus","CreatedAt","UpdatedAt","IsDeleted")
    VALUES ('${videoId}','e2e-notx-${videoId.replaceAll('-','').slice(0,10)}',
            '${title.replaceAll("'","''")} Video','No transcript video',
            'https://www.youtube.com/watch?v=notx',now(),'${channelId}',
            'Discovered',now(),now(),false);
    INSERT INTO "Articles" ("Id","VideoId","Title","ContentMarkdown","Summary","Status","PromptVersion",
                            "QualityScore","TechnicalDepthScore","RelevanceScore","ReadabilityScore",
                            "PracticalValueScore","CreatedAt","UpdatedAt","IsDeleted")
    VALUES ('${articleId}','${videoId}','${title.replaceAll("'","''")}','## Content','Summary',
            'PendingReview',1,7,7,7,7,7,now(),now(),false);
  `);

  await gotoInteractive(page, '/articles');

  const articleCard = page.locator('article.card').filter({ hasText: title });
  await expect(articleCard).toBeVisible({ timeout: 10_000 });

  await articleCard.getByRole('button', { name: /regenerate/i }).click();

  // Warning toast should appear immediately (no LLM call made)
  const toast = page.locator('.toast--warning').first();
  await expect(toast).toBeVisible({ timeout: 5_000 });
  await expect(toast).toContainText(/transcript/i);

  await page.screenshot({ path: 'test-results/regen-no-transcript.png', fullPage: true });
});

test('approve: status badge updates in-place without navigation', async ({ page }) => {
  test.skip(
    (process.env.LLM_MODE || '').toLowerCase() === 'fake' ? false : true,
    'Requires a fast LLM mode (Fake) so the approve handler completes quickly'
  );

  const title = `E2E Approve UI ${Date.now()}`;
  const { articleId } = seedArticleWithTranscript(title);
  void articleId; // referenced for clarity

  await gotoInteractive(page, '/articles');

  const card = page.locator('article.card').filter({ hasText: title });
  await expect(card).toBeVisible({ timeout: 10_000 });

  // Status should initially be PendingReview
  await expect(card.locator('.badge')).toHaveText('PendingReview');

  await card.getByRole('button', { name: /approve/i }).click();

  // Badge should update to Approved WITHOUT navigating away
  await expect(card.locator('.badge')).toHaveText('Approved', { timeout: 10_000 });

  const toast = page.locator('.toast--success').first();
  await expect(toast).toBeVisible({ timeout: 5_000 });

  await page.screenshot({ path: 'test-results/approve-in-place.png', fullPage: true });
});
