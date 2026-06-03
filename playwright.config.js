const { defineConfig, devices } = require('@playwright/test');
const { loadDotEnv } = require('./tests/e2e/env');

loadDotEnv();

module.exports = defineConfig({
  testDir: './tests/e2e',
  timeout: 60_000,
  expect: {
    timeout: 15_000
  },
  use: {
    baseURL: process.env.ADMIN_BASE_URL || 'http://localhost:8080',
    launchOptions: {
      executablePath: process.env.PLAYWRIGHT_CHROMIUM_EXECUTABLE_PATH
        || 'C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe'
    },
    trace: 'on-first-retry',
    video: 'on-first-retry'
  },
  reporter: [['list']],
  projects: [
    {
      name: 'chromium',
      use: { ...devices['Desktop Chrome'] }
    }
  ]
});
