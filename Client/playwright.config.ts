import { defineConfig } from '@playwright/test';
export default defineConfig({
  testDir: './e2e',
  timeout: 60000,
  workers: 1,
  use: {
    baseURL: process.env.BASE_URL || 'http://localhost:5190',
    channel: process.env.CHROME_CHANNEL || 'chrome',
    viewport: { width: 1366, height: 810 },
    trace: 'retain-on-failure',
  },
});
