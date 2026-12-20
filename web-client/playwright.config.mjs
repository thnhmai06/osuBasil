import { defineConfig } from '@playwright/test';

export default defineConfig({
  testDir: './tests',
  fullyParallel: false,
  workers: 1,
  retries: 0,
  reporter: [['list']],
  use: {
    baseURL: 'http://127.0.0.1:4173',
    viewport: { width: 1440, height: 900 },
    deviceScaleFactor: 2,
    channel: process.env.PW_CHANNEL || 'chrome',
    headless: true
  },
  webServer: {
    command: 'node server.mjs',
    env: { BASIL_API_URL: process.env.BASIL_API_URL || 'http://127.0.0.1:5000' },
    url: 'http://127.0.0.1:4173/health',
    reuseExistingServer: !process.env.CI,
    timeout: 15000
  }
});
