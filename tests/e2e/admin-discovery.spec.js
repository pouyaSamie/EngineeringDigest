const { test, expect } = require('@playwright/test');
const { execFileSync } = require('node:child_process');
const { randomUUID } = require('node:crypto');
const { loadDotEnv } = require('./env');

loadDotEnv();

test.skip(process.env.RUN_REAL_INTEGRATION_TESTS !== 'true', 'Real e2e tests require RUN_REAL_INTEGRATION_TESTS=true in the environment.');

test('home page discover button reports a completed discovery run', async ({ page }) => {
  disableSeededE2EChannels();

  await gotoInteractive(page, '/');

  const discoverButton = page.getByRole('button', { name: /discover videos now/i });
  await expect(discoverButton).toBeEnabled();

  await discoverButton.click();

  await expect(page.getByRole('status')).toContainText(/Discovery completed\./);
  await expect(page.locator('main .card').filter({ hasText: /pending review articles/ })).toBeVisible();
  await expect(discoverButton).toBeEnabled();
});

test('approved article can be published to Telegram from the admin UI', async ({ page }) => {
  test.skip((process.env.TELEGRAM_MODE || '').toLowerCase() !== 'real', 'Telegram publish e2e requires TELEGRAM_MODE=Real in .env.');

  const marker = `Engineering Digest E2E Telegram ${new Date().toISOString()}`;
  seedApprovedArticle(marker);

  await gotoInteractive(page, '/articles');

  const article = page.locator('article.card').filter({ hasText: marker }).first();
  await expect(article).toBeVisible();

  await article.getByRole('button', { name: /publish to telegram/i }).click();

  await expect(page.getByRole('status')).toContainText('Publish completed.', { timeout: 30_000 });
  await expect(page.locator('article.card').filter({ hasText: marker }).first()).toContainText('Published');
});

async function gotoInteractive(page, path) {
  const blazorReady = page.waitForResponse(response =>
    response.url().includes('/_blazor/negotiate') && response.status() === 200);
  await page.goto(path);
  await blazorReady;
}

function seedApprovedArticle(marker) {
  const channelId = randomUUID();
  const videoId = randomUUID();
  const articleId = randomUUID();
  const markerSql = sqlLiteral(marker);

  const sql = `
    INSERT INTO "Channels" ("Id", "Name", "YouTubeChannelId", "RssFeedUrl", "CreatedAt", "UpdatedAt", "IsDeleted", "IsEnabled")
    VALUES ('${channelId}', 'E2E Telegram Channel', 'e2e-${channelId.replaceAll('-', '')}', 'https://www.youtube.com/feeds/videos.xml?channel_id=e2e', now(), now(), false, false);

    INSERT INTO "Videos" ("Id", "YouTubeVideoId", "Title", "Description", "Url", "PublishedAt", "ChannelId", "Transcript", "WorkflowStatus", "IsRelevant", "RelevanceScore", "ClassificationReason", "CreatedAt", "UpdatedAt", "IsDeleted")
    VALUES ('${videoId}', 'e2e-${videoId.replaceAll('-', '')}', ${markerSql}, 'E2E approved article source video', 'https://www.youtube.com/watch?v=e2e', now(), '${channelId}', 'E2E transcript', 'Approved', true, 1.0, 'E2E setup', now(), now(), false);

    INSERT INTO "Articles" ("Id", "VideoId", "Title", "ContentMarkdown", "Summary", "Status", "PromptVersion", "QualityScore", "TechnicalDepthScore", "RelevanceScore", "ReadabilityScore", "PracticalValueScore", "ApprovedAt", "ApprovedBy", "CreatedAt", "UpdatedAt", "IsDeleted")
    VALUES ('${articleId}', '${videoId}', ${markerSql}, '## E2E Telegram publish\\nاین پیام تست واقعی انتشار Telegram از Engineering Digest است.', 'E2E Telegram publish summary', 'Approved', 1, 8, 8, 8, 8, 8, now(), 'playwright-e2e', now(), now(), false);
`;

  execFileSync(
    'docker',
    ['compose', 'exec', '-T', 'postgres', 'sh', '-lc', 'PGPASSWORD="$POSTGRES_PASSWORD" psql -h localhost -U "$POSTGRES_USER" -d "$POSTGRES_DB" -v ON_ERROR_STOP=1'],
    { input: sql, stdio: ['pipe', 'pipe', 'pipe'] }
  );
}

function disableSeededE2EChannels() {
  const sql = `
    UPDATE "Channels"
    SET "IsEnabled" = false, "UpdatedAt" = now()
    WHERE "Name" = 'E2E Telegram Channel' OR "YouTubeChannelId" LIKE 'e2e-%';
`;

  execFileSync(
    'docker',
    ['compose', 'exec', '-T', 'postgres', 'sh', '-lc', 'PGPASSWORD="$POSTGRES_PASSWORD" psql -h localhost -U "$POSTGRES_USER" -d "$POSTGRES_DB" -v ON_ERROR_STOP=1'],
    { input: sql, stdio: ['pipe', 'pipe', 'pipe'] }
  );
}

function sqlLiteral(value) {
  return `'${String(value).replaceAll("'", "''")}'`;
}
