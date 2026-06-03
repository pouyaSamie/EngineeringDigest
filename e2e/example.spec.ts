import { test, expect } from '@playwright/test';

const BASE_URL = 'http://localhost:8080';

test.describe('Home', () => {
  test('shows dashboard with stats', async ({ page }) => {
    await page.goto(BASE_URL);
    await expect(page.getByRole('heading', { name: 'Engineering Digest' })).toBeVisible();
    await expect(page.getByText('Total videos')).toBeVisible();
    await expect(page.getByText('Pending review')).toBeVisible();
  });

  test('has working nav links', async ({ page }) => {
    await page.goto(BASE_URL);
    for (const label of ['Videos', 'Articles', 'Knowledge', 'Intelligence', 'Jobs', 'Prompts', 'Audit']) {
      await expect(page.getByRole('link', { name: label })).toBeVisible();
    }
  });

  test('Discover videos now button is visible', async ({ page }) => {
    await page.goto(BASE_URL);
    await expect(page.getByRole('button', { name: 'Discover videos now' })).toBeVisible();
  });
});

test.describe('Videos page', () => {
  test('loads video list', async ({ page }) => {
    await page.goto(`${BASE_URL}/videos`);
    await expect(page.getByRole('heading', { name: 'Videos' })).toBeVisible();
    await expect(page.getByText(/video\(s\) loaded/)).toBeVisible();
  });

  test('shows table columns', async ({ page }) => {
    await page.goto(`${BASE_URL}/videos`);
    await expect(page.getByText('TITLE')).toBeVisible();
    await expect(page.getByText('STATUS')).toBeVisible();
    await expect(page.getByText('PUBLISHED')).toBeVisible();
  });

  test('has Extract transcript buttons', async ({ page }) => {
    await page.goto(`${BASE_URL}/videos`);
    const buttons = page.getByRole('button', { name: 'Extract transcript' });
    await expect(buttons.first()).toBeVisible();
  });

  test('status badges are visible', async ({ page }) => {
    await page.goto(`${BASE_URL}/videos`);
    // At least one status badge should exist
    const published = page.getByText('PUBLISHED').first();
    await expect(published).toBeVisible();
  });
});

test.describe('Articles page', () => {
  test('loads article list', async ({ page }) => {
    await page.goto(`${BASE_URL}/articles`);
    await expect(page.getByRole('heading', { name: 'Articles' })).toBeVisible();
    await expect(page.getByText(/article\(s\) loaded/)).toBeVisible();
  });

  test('shows quality score fields', async ({ page }) => {
    await page.goto(`${BASE_URL}/articles`);
    await expect(page.getByText('OVERALL').first()).toBeVisible();
    await expect(page.getByText('TECH DEPTH').first()).toBeVisible();
    await expect(page.getByText('RELEVANCE').first()).toBeVisible();
    await expect(page.getByText('READABILITY').first()).toBeVisible();
  });

  test('has Regenerate buttons', async ({ page }) => {
    await page.goto(`${BASE_URL}/articles`);
    const btn = page.getByRole('button', { name: 'Regenerate' }).first();
    await expect(btn).toBeVisible();
  });

  test('markdown and telegram preview toggles exist', async ({ page }) => {
    await page.goto(`${BASE_URL}/articles`);
    await expect(page.getByText('Markdown preview').first()).toBeVisible();
    await expect(page.getByText('Telegram preview').first()).toBeVisible();
  });
});

test.describe('Prompts page', () => {
  test('shows prompt template editor', async ({ page }) => {
    await page.goto(`${BASE_URL}/prompts`);
    await expect(page.getByRole('heading', { name: 'Prompt Templates' })).toBeVisible();
    await expect(page.getByLabel('Name')).toBeVisible();
    await expect(page.getByLabel('Kind')).toBeVisible();
    await expect(page.getByLabel('Version')).toBeVisible();
  });

  test('active checkbox is present', async ({ page }) => {
    await page.goto(`${BASE_URL}/prompts`);
    await expect(page.getByRole('checkbox')).toBeVisible();
  });

  test('template textarea is editable', async ({ page }) => {
    await page.goto(`${BASE_URL}/prompts`);
    const textarea = page.getByLabel('Template');
    await expect(textarea).toBeVisible();
    await expect(textarea).toBeEditable();
  });
});

test.describe('Navigation', () => {
  test('nav links navigate to correct pages', async ({ page }) => {
    await page.goto(BASE_URL);

    await page.getByRole('link', { name: 'Videos' }).click();
    await expect(page).toHaveURL(`${BASE_URL}/videos`);

    await page.getByRole('link', { name: 'Articles' }).click();
    await expect(page).toHaveURL(`${BASE_URL}/articles`);

    await page.getByRole('link', { name: 'Prompts' }).click();
    await expect(page).toHaveURL(`${BASE_URL}/prompts`);
  });
});
