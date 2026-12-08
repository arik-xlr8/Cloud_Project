import { test, expect } from '../../frontend/node_modules/@playwright/test';

test('Angular makes a real proxied request to the running ASP.NET API', async ({ page }) => {
  const response = page.waitForResponse('**/api/health');
  await page.goto('/foundation');
  expect((await response).status()).toBe(200);
  expect(await (await response).json()).toEqual({ status: 'healthy', service: 'cloud-project-api', version: '1' });
  await expect(page.getByRole('heading', { name: 'Tooth Fairy', exact: true })).toBeVisible();
  await expect(page.getByTestId('backend-status')).toHaveText('Bağlandı');
  await page.setViewportSize({ width: 375, height: 812 });
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true);
});

test('browser displays network failure and retries successfully', async ({ page }) => {
  await page.route('**/api/health', route => route.abort());
  await page.goto('/foundation');
  await expect(page.getByTestId('backend-status')).toContainText('Ulaşılamıyor');
  await page.unroute('**/api/health');
  await page.getByRole('button', { name: 'Tekrar dene' }).click();
  await expect(page.getByTestId('backend-status')).toHaveText('Bağlandı');
});
