import { defineConfig, devices } from '@playwright/test';

const externalTarget = process.env.QA_TARGET_URL;
const baseURL = externalTarget || 'http://127.0.0.1:3020';
const channel = process.env.PLAYWRIGHT_CHANNEL || 'chrome';

export default defineConfig({
  testDir: './e2e',
  timeout: 60_000,
  expect: { timeout: 10_000 },
  fullyParallel: false,
  workers: 1,
  retries: 0,
  reporter: [
    ['list'],
    ['html', { outputFolder: 'qa-artifacts/playwright-report', open: 'never' }],
  ],
  outputDir: 'qa-artifacts/playwright-results',
  use: {
    baseURL,
    channel,
    locale: 'es-CO',
    timezoneId: 'America/Bogota',
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
    video: 'off',
  },
  projects: [
    {
      name: 'chromium',
      use: { ...devices['Desktop Chrome'], channel },
    },
  ],
  webServer: externalTarget
    ? undefined
    : [
        {
          command: 'node scripts/qa-mock-api.mjs',
          url: 'http://127.0.0.1:5199/api/public/v1/site',
          reuseExistingServer: true,
          timeout: 30_000,
        },
        {
          command: 'npm run dev -- --hostname 127.0.0.1 --port 3020',
          url: 'http://127.0.0.1:3020/api/health',
          reuseExistingServer: false,
          timeout: 120_000,
          env: {
            PC_WEB_API_URL: 'http://127.0.0.1:5199',
            PC_WEB_PUBLIC_ORIGIN: 'http://127.0.0.1:3020',
            APP_NAME: 'Grieta Café',
          },
        },
      ],
});
