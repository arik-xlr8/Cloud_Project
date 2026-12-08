import { defineConfig } from '@playwright/test';
import { randomBytes } from 'node:crypto';
import path from 'node:path';

process.env['PW_TEST_ROOT']??=path.resolve('..','.cache',`e2e-${Date.now()}`);
process.env['PW_DOCTOR_PASSWORD']??=`Aa!7${randomBytes(20).toString('hex')}`;
process.env['PW_ADMIN_PASSWORD']??=`Aa!7${randomBytes(20).toString('hex')}`;

export default defineConfig({
  testDir: '../tests/e2e',
  workers: 1,
  timeout: 60000,
  outputDir: '../.cache/e2e-artifacts',
  use: { baseURL: 'https://localhost:4200', headless: true, locale: 'tr-TR', timezoneId: 'Europe/Istanbul', ignoreHTTPSErrors: true, trace: 'off', screenshot: 'off' },
  webServer: [
    {
      command: 'node ../tests/e2e/start.mjs',
      url: 'https://localhost:4200',
      ignoreHTTPSErrors: true,
      reuseExistingServer: false,
      timeout: 180000,
    },
  ],
});
